using Marilog.Kernel.Enums;

namespace Marilog.Kernel.Rules
{
    // One place that says which documents a list, a total or an alert looks at.
    // The lists are for database queries (Contains), the methods for code.
    public static class FinancialSideRules
    {
        /// <summary>Between a company and its shareholders. Made only by a distribution, kept out of every operating view.</summary>
        public static readonly IReadOnlyList<FinancialSide> Distribution =
            [FinancialSide.DistributionPayable, FinancialSide.DistributionReceivable];

        /// <summary>Money the own company owes or is owed, assets included.</summary>
        public static readonly IReadOnlyList<FinancialSide> Own =
            [FinancialSide.Revenue, FinancialSide.Expense, FinancialSide.AssetPurchase, FinancialSide.AssetSale];

        public static bool IsDistribution(FinancialSide side) => Distribution.Contains(side);
        public static bool IsOwn(FinancialSide side) => Own.Contains(side);
    }
}
