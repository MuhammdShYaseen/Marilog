using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;

namespace Marilog.Shared.UI.Pages.Voyages
{
    public enum VoyageState { NoStops, Sailing, Waiting, Operating, Ready, Departed, Completed }

    /// <summary>
    /// Where a voyage stands at one moment, worked out from its stops and cargo lines only.
    /// Used by the ship lanes and the ship scene, so both always say the same thing.
    /// Not for CANCELLED voyages: they have no lane and no scene.
    /// </summary>
    public sealed record VoyageProgress
    {
        // The ship waits here on the leg until an ArrivalDate is entered, however late the ETA is.
        private const double NotArrivedLimit = 0.95;

        public VoyageStopResponse? Stop { get; private init; }
        public VoyageState State { get; private init; }

        /// <summary>"Loading"</summary>
        public string Activity { get; private init; } = string.Empty;

        /// <summary>"at Jebel Ali"</summary>
        public string Place { get; private init; } = string.Empty;

        /// <summary>"Loading at Jebel Ali"</summary>
        public string Text => $"{Activity} {Place}".Trim();

        /// <summary>What is missing or late, e.g. "ETA not entered". Null when nothing is.</summary>
        public string? Note { get; private init; }

        /// <summary>0-100 along the whole route.</summary>
        public double Position { get; private init; }

        public decimal OnBoardMt { get; private init; }

        /// <summary>Some cargo (units, heads, ...) has no weight, so OnBoardMt is not the full figure.</summary>
        public bool WeightMissing { get; private init; }

        /// <summary>0-1 of the highest weight on board during the voyage.</summary>
        public double Fill { get; private init; }

        /// <summary>Time in the current state; null when its start is not known.</summary>
        public TimeSpan? Duration { get; private init; }

        /// <summary>The moment is in the future, so this is an estimate.</summary>
        public bool IsEstimate { get; private init; }

        public static VoyageProgress At(VoyageResponse voyage, DateTime at)
        {
            var stops = Ordered(voyage);
            var isEstimate = at > DateTime.Now;

            if (stops.Count == 0)
                return new VoyageProgress
                {
                    State = VoyageState.NoStops,
                    Activity = "No port stops entered",
                    IsEstimate = isEstimate
                };

            // The last stop the ship has reached. Earlier stops are behind it, even with dates missing.
            var index = stops.FindLastIndex(s => s.ArrivalDate <= at || s.DepartureDate <= at);
            var departed = index >= 0 && stops[index].DepartureDate <= at;
            var completed = voyage.Status == VoyageStatus.COMPLETED && !(at < LastDate(stops));

            var onBoard = OnBoard(stops, index, departed || completed, at);
            var highest = Highest(stops);
            var common = new VoyageProgress
            {
                OnBoardMt = onBoard,
                WeightMissing = stops.Any(s => s.Cargo.Any(c => c.WeightMt is null)),
                Fill = highest > 0 ? (double)Math.Clamp(onBoard / highest, 0, 1) : 0,
                IsEstimate = isEstimate
            };

            if (completed)
            {
                var last = stops[^1];
                return common with
                {
                    Stop = last,
                    State = VoyageState.Completed,
                    Activity = "Completed",
                    Place = $"at {last.PortName}",
                    Position = 100,
                    Duration = Since(last.DepartureDate ?? last.ArrivalDate, at)
                };
            }

            if (index >= 0 && !departed)
                return InPort(common, stops[index], at) with { Position = PortPosition(voyage, index) };

            if (index == stops.Count - 1)
                return common with
                {
                    Stop = stops[index],
                    State = VoyageState.Departed,
                    Activity = "Departed",
                    Place = $"from {stops[index].PortName}",
                    Position = 100,
                    Duration = Since(stops[index].DepartureDate, at)
                };

            return Sailing(common, voyage, stops, index, at);
        }

        /// <summary>
        /// Where port <paramref name="index"/> (in StopOrder) sits on the route, 0-100. Ports are evenly spaced.
        /// The route begins one leg before the first port when the voyage starts by sailing to it.
        /// </summary>
        public static double PortPosition(VoyageResponse voyage, int index)
        {
            var stops = Ordered(voyage);
            if (stops.Count == 0) return 0;

            var first = stops[0].ArrivalDate;
            var lead = first is null || voyage.StartDate < first ? 1 : 0;
            var legs = stops.Count - 1 + lead;

            return legs == 0 ? 50 : 100.0 * (index + lead) / legs;
        }

        /// <summary>"17 d 20 h", or "5 h 10 min" under one day.</summary>
        public static string Format(TimeSpan span) =>
            span.TotalDays >= 1
                ? $"{(int)span.TotalDays} d {span.Hours} h"
                : $"{span.Hours} h {span.Minutes} min";

        // ── States ───────────────────────────────────────────────────────────────

        private static VoyageProgress Sailing(VoyageProgress common, VoyageResponse voyage,
            List<VoyageStopResponse> stops, int previous, DateTime at)
        {
            var next = stops[previous + 1];
            var from = previous >= 0 ? stops[previous].DepartureDate : voyage.StartDate;
            var to = next.ArrivalDate ?? next.EstimatedArrival;

            var (part, note) = (from, to) switch
            {
                (_, null) => (0.5, "ETA not entered"),
                _ when next.ArrivalDate is null && to <= at => (NotArrivedLimit, "ETA passed, arrival not recorded"),
                (null, _) => (0.5, "Voyage start not entered"),
                _ => (Part(from.Value, to.Value, at), (string?)null)
            };

            if (next.ArrivalDate is null) part = Math.Min(part, NotArrivedLimit);

            var start = previous >= 0 ? PortPosition(voyage, previous) : 0;
            var end = PortPosition(voyage, previous + 1);

            return common with
            {
                Stop = next,
                State = VoyageState.Sailing,
                Activity = "Sailing",
                Place = $"to {next.PortName}",
                Note = note,
                Position = start + (end - start) * part,
                Duration = Since(from, at)
            };
        }

        private static VoyageProgress InPort(VoyageProgress common, VoyageStopResponse stop, DateTime at)
        {
            if (stop.OperationEnd <= at)
                return common with
                {
                    Stop = stop,
                    State = VoyageState.Ready,
                    Activity = "Ready to leave",
                    Place = stop.PortName,
                    Duration = Since(Later(stop.OperationEnd, stop.ArrivalDate), at)
                };

            if (stop.OperationStart <= at)
                return common with
                {
                    Stop = stop,
                    State = VoyageState.Operating,
                    Activity = OperationName(stop),
                    Place = $"at {stop.PortName}",
                    Duration = Since(Later(stop.OperationStart, stop.ArrivalDate), at)
                };

            return common with
            {
                Stop = stop,
                State = VoyageState.Waiting,
                Activity = "Waiting",
                Place = $"at {stop.PortName}",
                Duration = Since(stop.ArrivalDate, at)
            };
        }

        // From the cargo lines; the purpose of call only when there are none (e.g. "Bunkering").
        private static string OperationName(VoyageStopResponse stop)
        {
            var loads = stop.Cargo.Any(c => c.Operation == CargoOperation.Load);
            var discharges = stop.Cargo.Any(c => c.Operation == CargoOperation.Discharge);

            return (loads, discharges) switch
            {
                (true, true) => "Discharging and loading",
                (true, false) => "Loading",
                (false, true) => "Discharging",
                _ => string.IsNullOrWhiteSpace(stop.PurposeOfCall) ? "In operation" : stop.PurposeOfCall
            };
        }

        // ── Cargo ────────────────────────────────────────────────────────────────

        private static decimal OnBoard(List<VoyageStopResponse> stops, int index, bool departed, DateTime at)
        {
            var total = 0m;
            for (var i = 0; i <= index; i++)
                total += Change(stops[i]) * (i < index || departed ? 1 : DonePart(stops[i], at));

            return Math.Max(total, 0);
        }

        // How much of the stop's cargo work is done while the ship is still in port.
        // Without both operation times the weight changes only at departure.
        private static decimal DonePart(VoyageStopResponse stop, DateTime at) =>
            stop.OperationStart is DateTime start && stop.OperationEnd is DateTime end
                ? (decimal)Part(start, end, at)
                : 0;

        private static decimal Highest(List<VoyageStopResponse> stops)
        {
            decimal total = 0, highest = 0;
            foreach (var stop in stops)
            {
                total += Change(stop);
                highest = Math.Max(highest, total);
            }

            return highest;
        }

        private static decimal Change(VoyageStopResponse stop) =>
            stop.Cargo.Sum(c => c.Operation == CargoOperation.Load ? c.WeightMt ?? 0 : -(c.WeightMt ?? 0));

        // ── Helpers ──────────────────────────────────────────────────────────────

        private static List<VoyageStopResponse> Ordered(VoyageResponse voyage) =>
            voyage.Stops.OrderBy(s => s.StopOrder).ToList();

        private static DateTime? LastDate(List<VoyageStopResponse> stops) =>
            stops.Max(s => Later(s.ArrivalDate, s.DepartureDate));

        // 0-1 between two moments.
        private static double Part(DateTime from, DateTime to, DateTime at)
        {
            if (at >= to) return 1;
            return at <= from ? 0 : (at - from) / (to - from);
        }

        private static DateTime? Later(DateTime? a, DateTime? b) =>
            a is null || b > a ? b : a;

        private static TimeSpan? Since(DateTime? from, DateTime at) =>
            from <= at ? at - from : null;
    }
}
