using System;
using System.Collections.Generic;
using System.Text;

namespace Marilog.Domain.Entities.SystemEntities
{
    public class VoyageStop
    {
        public int StopID { get; private set; }
        public int VoyageID { get; private set; }
        public int PortID { get; private set; }
        public Port Port { get; private set; } = null!;
        public int StopOrder { get; private set; }
        public DateTime? ArrivalDate { get; private set; }
        public DateTime? DepartureDate { get; private set; }
        public string? PurposeOfCall { get; private set; }
        public string? Notes { get; private set; }

        // Port local time, like the dates above. The ETA is used until ArrivalDate is entered.
        public DateTime? EstimatedArrival { get; private set; }
        public DateTime? OperationStart { get; private set; }   // loading / discharging / bunkering, actual or expected
        public DateTime? OperationEnd { get; private set; }
        private readonly List<VoyageCargo> _cargo = new();
        public IReadOnlyCollection<VoyageCargo> Cargo => _cargo.AsReadOnly();
        private VoyageStop() { }
        internal static VoyageStop Create(int voyageId, int portId, int stopOrder,
            DateTime? arrivalDate = null, DateTime? departureDate = null,
            string? purposeOfCall = null, string? notes = null,
            DateTime? estimatedArrival = null, DateTime? operationStart = null, DateTime? operationEnd = null)
        {
            if (arrivalDate.HasValue && departureDate.HasValue && departureDate < arrivalDate)
                throw new InvalidOperationException("Stop DepartureDate cannot be before ArrivalDate.");
            EnsureValidOperation(operationStart, operationEnd);
            if (portId <= 0) throw new ArgumentException("Invalid PortID.");
            if (stopOrder <= 0) throw new ArgumentException("StopOrder must be positive.");

            return new VoyageStop
            {
                VoyageID = voyageId,
                PortID = portId,
                StopOrder = stopOrder,
                ArrivalDate = arrivalDate,
                DepartureDate = departureDate,
                PurposeOfCall = purposeOfCall,
                Notes = notes,
                EstimatedArrival = estimatedArrival,
                OperationStart = operationStart,
                OperationEnd = operationEnd
            };
        }

        internal void Update(DateTime? arrivalDate, DateTime? departureDate,
            string? purposeOfCall, string? notes,
            DateTime? estimatedArrival, DateTime? operationStart, DateTime? operationEnd)
        {
            EnsureValidOperation(operationStart, operationEnd);

            ArrivalDate = arrivalDate;
            DepartureDate = departureDate;
            PurposeOfCall = purposeOfCall;
            Notes = notes;
            EstimatedArrival = estimatedArrival;
            OperationStart = operationStart;
            OperationEnd = operationEnd;
        }

        private static void EnsureValidOperation(DateTime? operationStart, DateTime? operationEnd)
        {
            if (operationStart.HasValue && operationEnd.HasValue && operationEnd < operationStart)
                throw new InvalidOperationException("Stop OperationEnd cannot be before OperationStart.");
        }

        internal void AddCargo(VoyageCargo line) => _cargo.Add(line);

        internal void RemoveCargo(VoyageCargo line) => _cargo.Remove(line);
    }
}
