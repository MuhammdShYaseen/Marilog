using Marilog.Application.Extensions;
using Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    /// <summary>
    /// Document groups: a name + description holding top-level documents; their children follow them.
    /// The balance (owed to us / we owe) is computed from the documents every time, never stored.
    /// </summary>
    public class DocumentGroupService : IDocumentGroupService
    {
        private readonly IRepository<DocumentGroup> _repo;
        private readonly IRepository<Document> _documents;
        private readonly IRepository<Currency> _currencies;

        public DocumentGroupService(IRepository<DocumentGroup> repo, IRepository<Document> documents,
            IRepository<Currency> currencies)
        {
            _repo = repo;
            _documents = documents;
            _currencies = currencies;
        }

        // ══ Queries ═══════════════════════════════════════════════════════════════

        public async Task<IReadOnlyList<DocumentGroupResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var groups = await _repo.Query()
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name, x.Description })
                .ToListAsync(ct);

            var baseCurrency = await GetBaseCurrencyAsync(ct);
            var members = (await LoadMembersAsync(groups.Select(g => g.Id).ToList(), ct))
                .ToLookup(m => m.GroupId);

            return groups
                .Select(g => new DocumentGroupResponse
                {
                    Id = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    DocumentCount = members[g.Id].Count(),
                    Net = BalanceOf(members[g.Id], m => m.ExchangeRate / baseCurrency.Rate).Net,
                    BaseCurrencyCode = baseCurrency.Code
                })
                .ToList();
        }

        public async Task<DocumentGroupDetailResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var group = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new { x.Id, x.Name, x.Description })
                .FirstOrDefaultAsync(ct);

            if (group is null) return null;

            var baseCurrency = await GetBaseCurrencyAsync(ct);
            var members = await LoadMembersAsync([id], ct);
            var docNumbers = members.ToDictionary(m => m.Id, m => m.DocNumber);
            decimal ToBase(MemberRow m) => m.ExchangeRate / baseCurrency.Rate;

            var total = BalanceOf(members, ToBase);

            return new DocumentGroupDetailResponse
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                DocumentCount = members.Count,
                Net = total.Net,
                BaseCurrencyCode = baseCurrency.Code,
                Total = total,

                ByCurrency = members
                    .Where(IsCounted)
                    .GroupBy(m => m.CurrencyCode)
                    .OrderBy(g => g.Key)
                    .Select(g => new DocumentGroupCurrencyBalance
                    {
                        CurrencyCode = g.Key,
                        Balance = BalanceOf(g, _ => 1m)
                    })
                    .ToList(),

                ByCounterparty = members
                    .Where(IsCounted)
                    .GroupBy(m => IsOwedToUs(m.Side) ? m.BuyerId : m.SupplierId)
                    .Select(g => new DocumentGroupCounterpartyBalance
                    {
                        CompanyId = g.Key,
                        CompanyName = g.Select(m => IsOwedToUs(m.Side) ? m.BuyerName : m.SupplierName)
                                       .FirstOrDefault(n => n is not null) ?? "(no company)",
                        Balance = BalanceOf(g, ToBase)
                    })
                    .OrderBy(c => c.CompanyName)
                    .ToList(),

                Documents = members
                    .OrderBy(m => m.DocDate).ThenBy(m => m.DocNumber)
                    .Select(m => new DocumentGroupItemResponse
                    {
                        DocumentId = m.Id,
                        DocNumber = m.DocNumber,
                        DocTypeName = m.DocTypeName,
                        DocDate = m.DocDate,
                        Side = m.Side,
                        IsActive = m.IsActive,
                        CurrencyCode = m.CurrencyCode,
                        NetAmount = m.NetAmount,
                        Paid = m.Paid,
                        Remaining = m.NetAmount - m.Paid,
                        CounterpartyName = m.Side == FinancialSide.None ? null
                                         : IsOwedToUs(m.Side) ? m.BuyerName : m.SupplierName,
                        ParentDocumentId = m.ParentDocumentId,
                        ParentDocNumber = m.ParentDocumentId is int p && docNumbers.TryGetValue(p, out var n) ? n : null,
                        IsCounted = IsCounted(m)
                    })
                    .ToList()
            };
        }

        public async Task<DocumentGroupMembershipResponse> GetByDocumentAsync(int documentId, CancellationToken ct = default)
        {
            var (rootId, groupId) = await _documents.Query().FindRootAsync(documentId, ct);

            if (groupId is not int id)
                return new DocumentGroupMembershipResponse();

            return new DocumentGroupMembershipResponse
            {
                GroupId = id,
                GroupName = await _repo.Query().Where(x => x.Id == id).Select(x => x.Name).FirstOrDefaultAsync(ct),
                ViaDocumentId = rootId == documentId ? null : rootId,
                ViaDocNumber = rootId == documentId ? null
                    : await _documents.Query().Where(x => x.Id == rootId).Select(x => x.DocNumber).FirstOrDefaultAsync(ct)
            };
        }

        // ══ Commands ══════════════════════════════════════════════════════════════

        public async Task<DocumentGroupResponse> CreateAsync(CreateDocumentGroupRequest request, CancellationToken ct = default)
        {
            var group = DocumentGroup.Create(request.Name, request.Description);
            await EnsureNameIsFreeAsync(group.Name, null, ct);

            await _repo.AddAsync(group, ct);
            await _repo.SaveChangesAsync(ct);

            return new DocumentGroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                BaseCurrencyCode = (await GetBaseCurrencyAsync(ct)).Code
            };
        }

        public async Task UpdateAsync(int id, UpdateDocumentGroupRequest request, CancellationToken ct = default)
        {
            var group = await GetOrThrowAsync(id, ct);

            group.Update(request.Name, request.Description);
            await EnsureNameIsFreeAsync(group.Name, id, ct);

            _repo.Update(group);
            await _repo.SaveChangesAsync(ct);
        }

        // The documents stay — they just leave the group (children follow their top-level document).
        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var group = await GetOrThrowAsync(id, ct);

            var documents = await _documents.Query()
                .Where(x => x.DocumentGroupId == id)
                .ToListAsync(ct);

            foreach (var document in documents)
            {
                document.RemoveFromGroup();
                _documents.Update(document);
            }

            _repo.HardDelete(group);
            await _repo.SaveChangesAsync(ct);
        }

        // All or nothing: every document is checked before any is added.
        public async Task AddDocumentsAsync(int id, AddDocumentsToGroupRequest request, CancellationToken ct = default)
        {
            var group = await GetOrThrowAsync(id, ct);

            var ids = request.DocumentIds.Distinct().ToList();
            if (ids.Count == 0)
                throw new ArgumentException("Select at least one document.");

            var documents = await _documents.Query()
                .Include(x => x.DocumentGroup)
                .Where(x => ids.Contains(x.Id))
                .ToListAsync(ct);

            var missing = ids.Except(documents.Select(d => d.Id)).ToList();
            if (missing.Count > 0)
                throw new KeyNotFoundException($"Document(s) not found: {string.Join(", ", missing)}.");

            foreach (var document in documents)
            {
                if (document.ParentDocumentId is not null)
                    throw new InvalidOperationException(
                        $"{document.DocNumber} has a parent document — add its top-level document instead; its children come with it.");

                if (document.DocumentGroupId is not null && document.DocumentGroupId != id)
                    throw new InvalidOperationException(
                        $"{document.DocNumber} is already in group '{document.DocumentGroup?.Name}'. Remove it from that group first.");
            }

            foreach (var document in documents.Where(d => d.DocumentGroupId != id))
            {
                document.AddToGroup(group.Id);
                _documents.Update(document);
            }

            await _repo.SaveChangesAsync(ct);
        }

        public async Task RemoveDocumentAsync(int id, int documentId, CancellationToken ct = default)
        {
            await GetOrThrowAsync(id, ct);

            var document = await _documents.GetByIdAsync(documentId, ct)
                ?? throw new KeyNotFoundException($"Document {documentId} not found.");

            if (document.DocumentGroupId != id)
                throw new InvalidOperationException(document.ParentDocumentId is not null
                    ? $"{document.DocNumber} is in the group through its parent document — remove the top-level document instead; its children leave with it."
                    : $"{document.DocNumber} is not in this group.");

            document.RemoveFromGroup();
            _documents.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        // ══ Private ═══════════════════════════════════════════════════════════════

        private async Task<DocumentGroup> GetOrThrowAsync(int id, CancellationToken ct)
            => await _repo.GetByIdAsync(id, ct)
               ?? throw new KeyNotFoundException($"Document group {id} not found.");

        // The unique index is the last line of defence; this gives the user a clear message first.
        private async Task EnsureNameIsFreeAsync(string name, int? exceptId, CancellationToken ct)
        {
            if (await _repo.Query().AnyAsync(x => x.Name == name && (exceptId == null || x.Id != exceptId.Value), ct))
                throw new InvalidOperationException($"A group named '{name}' already exists.");
        }

        private async Task<(string Code, decimal Rate)> GetBaseCurrencyAsync(CancellationToken ct)
        {
            var baseCurrency = await _currencies.Query()
                .AsNoTracking()
                .Where(c => c.IsBaseCurrency)
                .Select(c => new { c.CurrencyCode, c.ExchangeRate })
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("there is not Base Currency was set");

            return (baseCurrency.CurrencyCode, baseCurrency.ExchangeRate);
        }

        // ── Members: the top-level documents of the groups, then their children level by level ──
        // A child belongs to its parent's group whatever it holds itself. Each document is taken once,
        // so a loop in the parent links can't repeat or hang.
        private async Task<List<MemberRow>> LoadMembersAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct)
        {
            var result = new List<MemberRow>();
            if (groupIds.Count == 0) return result;

            var seen = new HashSet<int>();

            var level = await _documents.Query()
                .AsNoTracking()
                .Where(x => x.DocumentGroupId != null && groupIds.Contains(x.DocumentGroupId.Value) && x.ParentDocumentId == null)
                .Select(ToMemberRow)
                .ToListAsync(ct);

            while (level.Count > 0)
            {
                level = level.Where(m => seen.Add(m.Id)).ToList();
                result.AddRange(level);

                var groupOfParent = level.ToDictionary(m => m.Id, m => m.GroupId);
                var parentIds = groupOfParent.Keys.ToList();
                if (parentIds.Count == 0) break;

                level = await _documents.Query()
                    .AsNoTracking()
                    .Where(x => x.ParentDocumentId != null && parentIds.Contains(x.ParentDocumentId.Value))
                    .Select(ToMemberRow)
                    .ToListAsync(ct);

                foreach (var child in level)
                    child.GroupId = groupOfParent[child.ParentDocumentId!.Value];
            }

            return result;
        }

        private static readonly Expression<Func<Document, MemberRow>> ToMemberRow = x => new MemberRow
        {
            Id = x.Id,
            GroupId = x.DocumentGroupId ?? 0,
            ParentDocumentId = x.ParentDocumentId,
            DocNumber = x.DocNumber,
            DocTypeName = x.DocType != null ? x.DocType.Name : null,
            DocDate = x.DocDate,
            Side = x.Side,
            IsActive = x.IsActive,
            CurrencyCode = x.Currency.CurrencyCode,
            ExchangeRate = x.Currency.ExchangeRate,
            NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
            Paid = x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m,
            SupplierId = x.SupplierId,
            SupplierName = x.Supplier != null ? x.Supplier.CompanyName : null,
            BuyerId = x.BuyerId,
            BuyerName = x.Buyer != null ? x.Buyer.CompanyName : null
        };

        // ── Balance ──────────────────────────────────────────────────────────────
        private static bool IsCounted(MemberRow m) => m.IsActive && FinancialSideRules.IsOwn(m.Side);

        private static bool IsOwedToUs(FinancialSide side) => side is FinancialSide.Revenue or FinancialSide.AssetSale;

        // factor converts a document's amounts (1 = keep its own currency).
        private static DocumentGroupBalance BalanceOf(IEnumerable<MemberRow> members, Func<MemberRow, decimal> factor)
        {
            decimal owedToUs = 0, received = 0, weOwe = 0, paid = 0;

            foreach (var m in members.Where(IsCounted))
            {
                var f = factor(m);
                if (IsOwedToUs(m.Side))
                {
                    owedToUs += m.NetAmount * f;
                    received += m.Paid * f;
                }
                else
                {
                    weOwe += m.NetAmount * f;
                    paid += m.Paid * f;
                }
            }

            return new DocumentGroupBalance
            {
                OwedToUs = Math.Round(owedToUs, 2),
                Received = Math.Round(received, 2),
                WeOwe = Math.Round(weOwe, 2),
                Paid = Math.Round(paid, 2)
            };
        }

        private sealed class MemberRow
        {
            public int Id { get; set; }
            public int GroupId { get; set; }
            public int? ParentDocumentId { get; set; }
            public string DocNumber { get; set; } = string.Empty;
            public string? DocTypeName { get; set; }
            public DateOnly DocDate { get; set; }
            public FinancialSide Side { get; set; }
            public bool IsActive { get; set; }
            public string CurrencyCode { get; set; } = string.Empty;
            public decimal ExchangeRate { get; set; }
            public decimal NetAmount { get; set; }
            public decimal Paid { get; set; }
            public int? SupplierId { get; set; }
            public string? SupplierName { get; set; }
            public int? BuyerId { get; set; }
            public string? BuyerName { get; set; }
        }
    }
}