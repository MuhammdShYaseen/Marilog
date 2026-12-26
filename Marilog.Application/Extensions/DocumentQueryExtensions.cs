using Marilog.Domain.Entities.SystemEntities;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;

namespace Marilog.Application.Extensions
{
    internal static class DocumentQueryExtensions
    {
        // Same rule as DocumentResponse.PaymentStatus:
        // Paid = net <= paid, PartiallyPaid = 0 < paid < net, Unpaid = paid <= 0 and paid < net.
        // null = all documents.
        internal static IQueryable<Document> WherePaymentStatus(
            this IQueryable<Document> query, DocumentPaymentStatus? status)
        {
            return status switch
            {
                DocumentPaymentStatus.Paid => query.Where(x =>
                    x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                    <= (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)),

                DocumentPaymentStatus.PartiallyPaid => query.Where(x =>
                    (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m) > 0m &&
                    (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                    < x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)),

                DocumentPaymentStatus.Unpaid => query.Where(x =>
                    (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m) <= 0m &&
                    (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                    < x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)),

                _ => query
            };
        }

        // Due filter: only documents that still owe money.
        // Same rule as DocumentDueRules.EffectiveDue, written out because EF can't translate it.
        internal static IQueryable<Document> WhereDue(
            this IQueryable<Document> query, DueStatus? status, int dueSoonDays)
        {
            if (status is null) return query;

            var today = DateOnly.FromDateTime(DateTime.Today);
            var soon = today.AddDays(dueSoonDays);

            // The same limits for documents with no due date, compared with DocDate
            var undatedToday = today.AddDays(-DocumentDueRules.DefaultDueDays);
            var undatedSoon = soon.AddDays(-DocumentDueRules.DefaultDueDays);

            query = query.Where(x =>
                (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                < x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m));

            return status switch
            {
                DueStatus.Overdue => query.Where(x =>
                    x.DocDue < today || (x.DocDue == null && x.DocDate < undatedToday)),

                DueStatus.DueToday => query.Where(x =>
                    x.DocDue == today || (x.DocDue == null && x.DocDate == undatedToday)),

                DueStatus.DueSoon => query.Where(x =>
                    (x.DocDue >= today && x.DocDue <= soon) ||
                    (x.DocDue == null && x.DocDate >= undatedToday && x.DocDate <= undatedSoon)),

                _ => query   // Open: owing money is enough
            };
        }

        // Multi-select filters: an empty list means "no filter".
        internal static IQueryable<Document> WhereSupplierIn(this IQueryable<Document> query, List<int> ids) =>
            ids.Count == 0 ? query : query.Where(x => x.SupplierId != null && ids.Contains(x.SupplierId.Value));

        internal static IQueryable<Document> WhereBuyerIn(this IQueryable<Document> query, List<int> ids) =>
            ids.Count == 0 ? query : query.Where(x => x.BuyerId != null && ids.Contains(x.BuyerId.Value));

        internal static IQueryable<Document> WhereDocTypeIn(this IQueryable<Document> query, List<int> ids) =>
            ids.Count == 0 ? query : query.Where(x => ids.Contains(x.DocTypeId));


        internal static IQueryable<Document> WhereVesselIn(this IQueryable<Document> query, List<int> ids) =>
            ids.Count == 0 ? query : query.Where(x => x.VesselId != null && ids.Contains(x.VesselId.Value));

        internal static IQueryable<Document> WhereVoyageIn(this IQueryable<Document> query, List<int> ids) =>
            ids.Count == 0 ? query : query.Where(x => x.VoyageId != null && ids.Contains(x.VoyageId.Value));
    }
}