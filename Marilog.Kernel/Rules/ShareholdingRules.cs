namespace Marilog.Kernel.Rules
{
    // Shared by the domain, the service and the edit dialog, so all three refuse the same thing.
    public static class ShareholdingRules
    {
        public const int PercentageDecimals = 6;

        public readonly record struct Holding(int HolderId, decimal Percentage, DateOnly From, DateOnly? To)
        {
            public bool Covers(DateOnly date) => From <= date && (To is null || To >= date);
        }

        /// <summary>What is wrong with one row on its own, or null.</summary>
        public static string? FindRowProblem(decimal percentage, DateOnly from, DateOnly? to)
        {
            if (percentage <= 0 || percentage > 100)
                return "A share must be more than 0% and at most 100%.";
            if (decimal.Round(percentage, PercentageDecimals) != percentage)
                return $"A share can have {PercentageDecimals} decimals at most.";
            if (to < from)
                return "The end date can't be before the start date.";

            return null;
        }

        /// <summary>
        /// What is wrong with all the rows of one company together, or null: a holder with two rows
        /// on the same day, or a day whose total is neither 100% nor 0%. The total can only change
        /// on a start date or on the day after an end date, so only those days are checked.
        /// </summary>
        public static string? FindProblem(IReadOnlyCollection<Holding> holdings, Func<int, string?> nameOf)
        {
            foreach (var holder in holdings.GroupBy(h => h.HolderId))
            {
                var rows = holder.OrderBy(h => h.From).ToList();
                for (var i = 1; i < rows.Count; i++)
                    if (rows[i - 1].Covers(rows[i].From))
                        return $"{nameOf(holder.Key) ?? "The same shareholder"} is entered twice on {Text(rows[i].From)}.";
            }

            var days = holdings.Select(h => h.From)
                .Concat(holdings.Where(h => h.To is { } to && to < DateOnly.MaxValue).Select(h => h.To!.Value.AddDays(1)))
                .Distinct()
                .Order();

            foreach (var day in days)
            {
                var total = holdings.Where(h => h.Covers(day)).Sum(h => h.Percentage);
                if (total is not (0m or 100m))
                    return $"The shares total {total:0.######}% on {Text(day)}. They must total exactly 100%.";
            }

            return null;
        }

        private static string Text(DateOnly date) => date.ToString("dd MMM yyyy");
    }
}
