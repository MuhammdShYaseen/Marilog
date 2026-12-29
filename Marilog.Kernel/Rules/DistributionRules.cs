using Marilog.Kernel.Enums;

namespace Marilog.Kernel.Rules
{
    // The arithmetic of a distribution. Shared by the service and the dialog, so the preview is what gets saved.
    public static class DistributionRules
    {
        /// <summary>
        /// What a period leads to. Null = it can't be decided until the company's legal form is set.
        ///   something left after earlier losses → a profit of it, less the revenue customers have not paid yet
        ///   a loss of a partnership             → its shareholders carry what earlier profits don't cover
        ///   anything else                       → a run of 0: the balance stays in the company
        /// </summary>
        /// <remarks>
        /// Expenses are in the result in full, paid or not. Uncollected revenue is only held back: it stays in
        /// the retained balance, so it is proposed by itself in the first run after it is collected.
        /// </remarks>
        public static (DistributionKind Kind, decimal Amount)? Propose(LegalForm legalForm, decimal retainedBefore,
            decimal periodResult, decimal uncollectedRevenue)
        {
            var available = retainedBefore + periodResult;
            if (available > 0) return (DistributionKind.Profit, Math.Max(available - uncollectedRevenue, 0m));
            if (periodResult >= 0) return (DistributionKind.Profit, 0m);   // a profit that doesn't cover the earlier loss

            if (legalForm == LegalForm.Unknown) return null;

            var uncovered = -periodResult - Math.Max(retainedBefore, 0m);
            return legalForm == LegalForm.Partnership && uncovered > 0
                ? (DistributionKind.LossAllocation, uncovered)
                : (DistributionKind.Profit, 0m);
        }

        /// <summary>The company's retained balance after a run. A cash call is new money, not a result: it changes nothing.</summary>
        public static decimal RetainedAfter(DistributionKind kind, decimal retainedBefore, decimal periodResult, decimal amount) => kind switch
        {
            DistributionKind.Profit => retainedBefore + periodResult - amount,
            DistributionKind.LossAllocation => retainedBefore + periodResult + amount,
            _ => retainedBefore
        };

        /// <summary>Each holder's part in cents. The rounding difference goes to the largest holder.</summary>
        public static IReadOnlyList<(int HolderId, decimal Percentage, decimal Amount)> Split(
            decimal amount, IEnumerable<(int HolderId, decimal Percentage)> holders)
        {
            var parts = holders
                .OrderByDescending(h => h.Percentage).ThenBy(h => h.HolderId)
                .Select(h => (h.HolderId, h.Percentage, Amount: Round(amount * h.Percentage / 100m)))
                .ToList();

            if (parts.Count > 0)
                parts[0] = parts[0] with { Amount = parts[0].Amount + amount - parts.Sum(p => p.Amount) };

            return parts;
        }

        public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
