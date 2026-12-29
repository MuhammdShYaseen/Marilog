using Marilog.Kernel.Enums;

namespace Marilog.Kernel.Rules
{
    // The fee of a management agreement. Only the days the agreement covers count: the caller cuts the period first.
    public static class ManagementFeeRules
    {
        public static bool IsPercentage(FeeBasis basis) => basis is FeeBasis.PercentOfRevenue or FeeBasis.PercentOfCosts;

        /// <summary>The days both ranges share (both ends included), or null when they don't meet.</summary>
        public static (DateOnly From, DateOnly To)? Overlap(DateOnly from, DateOnly to, DateOnly start, DateOnly? end)
        {
            var first = start > from ? start : from;
            var last = end is { } e && e < to ? e : to;
            return first <= last ? (first, last) : null;
        }

        /// <summary>A fixed fee from one day to another, both included, in the agreement's currency.</summary>
        public static decimal FixedFee(FeeBasis basis, decimal amount, DateOnly from, DateOnly to) => basis switch
        {
            FeeBasis.PerDay => amount * Days(from, to),
            FeeBasis.PerMonth => Sum(from, to, d => new DateOnly(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month)),
                (days, d) => amount * days / DateTime.DaysInMonth(d.Year, d.Month)),
            FeeBasis.PerYear => Sum(from, to, d => new DateOnly(d.Year, 12, 31),
                (days, d) => amount * days / (DateTime.IsLeapYear(d.Year) ? 366 : 365)),
            _ => throw new ArgumentException("Not a fixed fee.")
        };

        /// <summary>A percentage fee: of the vessel's revenue or of its costs in the covered days.</summary>
        public static decimal PercentageFee(FeeBasis basis, decimal percent, decimal revenue, decimal costs) => basis switch
        {
            FeeBasis.PercentOfRevenue => revenue * percent / 100m,
            FeeBasis.PercentOfCosts => costs * percent / 100m,
            _ => throw new ArgumentException("Not a percentage fee.")
        };

        private static int Days(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1;

        // Month by month (or year by year), because each one has its own number of days.
        private static decimal Sum(DateOnly from, DateOnly to, Func<DateOnly, DateOnly> endOf, Func<int, DateOnly, decimal> fee)
        {
            var total = 0m;
            for (var start = from; start <= to;)
            {
                var end = endOf(start) < to ? endOf(start) : to;
                total += fee(Days(start, end), start);
                start = end.AddDays(1);
            }
            return total;
        }
    }
}
