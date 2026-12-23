using Marilog.Contracts.DTOs.Reports.InboxEntryReport;
using Marilog.Contracts.DTOs.Requests.ContractDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentAdjustmentDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Requests.InboxEntryDTOs;
using Marilog.Contracts.DTOs.Requests.SwiftTransferDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Kernel.Enums;
using Marilog.Shared.UI.Pages.Contracts;
using Marilog.Shared.UI.Pages.Documents;
using Marilog.Shared.UI.Pages.Inbox;
using Marilog.Shared.UI.Pages.SwiftTransfer;
using Marilog.Web.UI.Services.Interfaces;
using MudBlazor;

namespace Marilog.Web.UI.Services.Implementation
{
    public class RecordCreator(
    IDialogService dialogService,
    ISnackbar snackbar,
    IDocumentService documentService,
    IVoyageService voyageService,
    IVesselService vesselService,
    ICompanyService companyService,
    IDocumentTypeService docTypeService,
    ICurrencyService currencyService,
    IPortService portService,
    ISwiftTransferService swiftTransferService,
    IBankService bankService,
    IPaymentService paymentService,
    IContractService contractService,
    IContractTypeService contractTypeService,
    IInboxService inboxService) : IRecordCreator
    {
        public async Task<int?> CreateAdjustmentAsync(int documentId, CancellationToken ct = default)
        {
            try
            {
                var doc = await documentService.GetByIdAsync(documentId, ct: ct);
                if (doc is null)
                {
                    snackbar.Add($"Document {documentId} not found.", Severity.Error);
                    return null;
                }

                var parameters = new DialogParameters { ["Document"] = doc };
                var dialog = await dialogService.ShowAsync<AdjustmentDialog>("Add Price Adjustment", parameters);
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var (amount, date, reason) = ((decimal, DateOnly, string?))result.Data;
                var adjustment = await documentService.AddAdjustmentAsync(new CreateAdjustmentRequest
                {
                    DocumentId = doc.Id,
                    Amount = amount,
                    AdjustmentDate = date,
                    Reason = reason
                }, ct);

                return adjustment.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateDocumentAsync(CreateDocumentRequest? prefill = null, bool askInbox = false, CancellationToken ct = default)
        {
            try
            {
                var vessels = vesselService.GetAllAsLookUpAsync();
                var companies = companyService.GetActiveAsync();
                var docTypes = docTypeService.GetActiveAsync();
                var currencies = currencyService.GetActiveAsync();
                var ports = portService.GetActiveAsync();

                await Task.WhenAll(vessels, companies, docTypes, currencies, ports);

                var parameters = new DialogParameters
                {
                    ["DocTypes"] = docTypes.Result,
                    ["Companies"] = companies.Result,
                    ["Currencies"] = currencies.Result,
                    ["Vessels"] = vessels.Result,
                    ["Ports"] = ports.Result,
                    ["GetDocsByVessel"] = async (int vesselId) => await documentService.GetByVesselAsync(vesselId),
                    ["GetVoyagesByVessel"] = async (int vesselId) => await voyageService.GetByVesselAsync(vesselId),
                    ["GetDocByNumber"] = async (string docNumber) => await documentService.GetByNumberAsync(docNumber)
                };

                if (prefill is not null)
                    parameters["Prefill"] = prefill;

                var dialog = await dialogService.ShowAsync<DocumentCreateWizard>("New Document", parameters, new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var r = (CreateDocumentRequest)result.Data;
                var created = await documentService.CreateAsync(r, ct);

                if (askInbox)
                {
                    var type = docTypes.Result.FirstOrDefault(x => x.Id == r.DocTypeId)?.Name ?? "Document";
                    var partyId = r.Side is FinancialSide.Revenue or FinancialSide.AssetSale ? r.BuyerId : r.SupplierId;
                    var party = companies.Result.FirstOrDefault(x => x.Id == partyId)?.Name;
                    var currency = currencies.Result.FirstOrDefault(x => x.Id == r.CurrencyId)?.Code;

                    await AskInboxAsync(EntityType.Document, created.Id, r.VesselId,
                        $"{type} {r.DocNumber}{(party is null ? "" : $" · {party}")} · {r.TotalAmount:N2} {currency}", ct);
                }

                return created.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreatePaymentAsync(int documentId, CancellationToken ct = default)
        {
            try
            {
                var doc = await documentService.GetByIdAsync(documentId, ct: ct);
                if (doc is null)
                {
                    snackbar.Add($"Document {documentId} not found.", Severity.Error);
                    return null;
                }

                if (doc.Side == FinancialSide.None || doc.IsFullyPaid)
                {
                    snackbar.Add($"{doc.DocNumber} can't take a payment — it has no financial side or is already paid.", Severity.Warning);
                    return null;
                }

                // Same SWIFT list as the Documents page: transfers from the buyer to the supplier.
                IReadOnlyList<SwiftTransferResponse> swifts = [];
                if (doc.BuyerId is int buyerId && doc.SupplierId is int supplierId)
                    swifts = await swiftTransferService.GetBySenderAndReceverAsync(buyerId, supplierId, ct);

                var currencies = await currencyService.GetAllAsync(ct);

                var parameters = new DialogParameters
                {
                    ["Document"] = doc,
                    ["SwiftTransfers"] = swifts,
                    ["Currencies"] = currencies
                };
                var dialog = await dialogService.ShowAsync<PaymentDialog>("Add Payment", parameters);
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var (swiftId, amount, date, method, discreption, swiftAmount) = ((int?, decimal, DateOnly, PaymentMethod, string?, decimal?))result.Data;
                var payment = await paymentService.AddPaymentAsync(doc.Id, new AddPaymentRequest
                {
                    SwiftTransferId = swiftId,
                    PaidAmount = amount,
                    SwiftAmount = swiftAmount,
                    PaymentDate = date,
                    Method = method,
                    Discreption = discreption
                }, ct);

                return payment.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateSwiftTransferAsync(CreateSwiftTransferRequest? prefill = null, bool askInbox = false, CancellationToken ct = default)
        {
            try
            {
                var companies = companyService.GetActiveAsync();
                var banks = bankService.GetAllActiveAsync();
                var currencies = currencyService.GetActiveAsync();

                await Task.WhenAll(companies, banks, currencies);

                var parameters = new DialogParameters
                {
                    ["Companies"] = companies.Result,
                    ["Banks"] = banks.Result,
                    ["Currencies"] = currencies.Result,
                    ["GetByReference"] = async (string reference) => await swiftTransferService.GetByReferenceAsync(reference)
                };

                if (prefill is not null)
                    parameters["Prefill"] = prefill;

                var dialog = await dialogService.ShowAsync<SwiftCreateWizard>("New SWIFT Transfer", parameters,
                    new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return null;

                var r = (CreateSwiftTransferRequest)result.Data;
                var created = await swiftTransferService.CreateAsync(
                    r.SwiftReference, r.TransactionDate, r.CurrencyId, r.Amount,
                    r.SenderCompanyId, r.ReceiverCompanyId, r.SenderBankId, r.ReceiverBankId,
                    r.PaymentReference, r.RawMessage, ct);

                snackbar.Add($"SWIFT transfer {created.SwiftReference} created.", Severity.Success);

                if (askInbox)
                    await AskInboxAsync(EntityType.SwiftTransfer, created.Id, null,
                        $"SWIFT {created.SwiftReference} · {created.SenderCompanyName ?? "?"} → {created.ReceiverCompanyName ?? "?"} · {created.Amount:N2} {created.CurrencyCode}", ct);

                return created.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        public async Task<int?> CreateContractAsync(bool askInbox = false, CancellationToken ct = default)
        {
            try
            {
                var types = await contractTypeService.GetAllAsync(ct);

                var parameters = new DialogParameters<ContractFormDialog> { { x => x.ContractTypes, types } };
                var dialog = await dialogService.ShowAsync<ContractFormDialog>("New contract", parameters,
                    new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, CloseButton = true });
                var result = await dialog.Result;
                if (result is not { Canceled: false, Data: CreateContractRequest r }) return null;

                var created = await contractService.CreateAsync(r.ContractNumber, r.ContractTypeId, r.EffectiveDate, r.ExpiryDate, r.Notes, ct);
                if (!created.IsSuccess)
                {
                    snackbar.Add(created.Error ?? "The contract could not be created.", Severity.Error);
                    return null;
                }

                // CreateAsync returns no id; the contract number is unique, so read the contract back by it.
                var contract = await contractService.GetByNumberAsync(r.ContractNumber.Trim(), ct);
                if (contract is null) return null;

                if (askInbox)
                    await AskInboxAsync(EntityType.AContract, contract.Id, null,
                        $"{contract.Type} {contract.ContractNumber}", ct);

                return contract.Id;
            }
            catch (Exception ex)
            {
                snackbar.Add(ex.Message, Severity.Error);
                return null;
            }
        }

        // The record is already saved when this runs, so a failure here is only a warning.
        private async Task AskInboxAsync(EntityType type, int entityId, int? vesselId, string description, CancellationToken ct)
        {
            string? number = null;
            try
            {
                Func<string?, Task<List<InboxEntryResponse>>> search = term => SearchInboxAsync(term, vesselId, ct);

                var parameters = new DialogParameters
                {
                    ["Description"] = description,
                    ["VesselId"] = vesselId,
                    ["VesselNames"] = await GetVesselNamesAsync(ct),
                    ["Search"] = search
                };
                var dialog = await dialogService.ShowAsync<InboxLinkPromptDialog>($"{InboxTypeNames.Of(type)} saved — add it to the inbox?", parameters,
                    new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true });
                var result = await dialog.Result;
                if (result is null || result.Canceled || result.Data is null) return;

                int entryId;
                if (result.Data is CreateInboxEntryRequest r)
                {
                    number = await inboxService.CreateAsync(r.Direction, r.ReceivedDate, r.Source, r.VesselIds ?? [], r.Description, ct: ct);

                    // CreateAsync returns the number only; it is unique, so read the entry back by it.
                    var found = await inboxService.GetFilteredAsync(new InboxEntryFilter { SearchTerm = number, Direction = r.Direction }, ct);
                    entryId = found.Items.First(x => x.Number == number).Id;
                }
                else
                {
                    var entry = (InboxEntryResponse)result.Data;
                    number = entry.Number;
                    entryId = entry.Id;
                }

                await inboxService.LinkAsync(entryId, type, entityId, ct);
                snackbar.Add($"{InboxTypeNames.Of(type)} linked to {number}.", Severity.Success);
            }
            catch (Exception ex)
            {
                snackbar.Add(number is null
                    ? $"{InboxTypeNames.Of(type)} saved, but not added to the inbox: {ex.Message}"
                    : $"{InboxTypeNames.Of(type)} saved, but linking it to {number} failed: {ex.Message}", Severity.Warning);
            }
        }

        // Pending entries of the record's vessel first (of any vessel when it has none), then all the others.
        private async Task<List<InboxEntryResponse>> SearchInboxAsync(string? term, int? vesselId, CancellationToken ct)
        {
            var pending = await inboxService.GetFilteredAsync(new InboxEntryFilter
            {
                SearchTerm = term,
                VesselId = vesselId,
                IsProcessed = false,
                IsCancelled = false
            }, ct);
            var all = await inboxService.GetFilteredAsync(new InboxEntryFilter { SearchTerm = term, IsCancelled = false }, ct);

            return pending.Items.Concat(all.Items).DistinctBy(x => x.Id).ToList();
        }

        // Without permission on vessels the dialog still works, only without the vessel field.
        private async Task<Dictionary<int, string>> GetVesselNamesAsync(CancellationToken ct)
        {
            try
            {
                return (await vesselService.GetAllAsLookUpAsync(ct)).ToDictionary(v => v.Id, v => v.Name);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                return new Dictionary<int, string>();
            }
        }
    }
}