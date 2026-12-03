namespace Marilog.Contracts.DTOs.Requests.CrewDTOs
{
    public class UpdateCrewContractRequest
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public int VesselId { get; set; }
        public int RankId { get; set; }
        public decimal MonthlyWage { get; set; }
        public DateOnly SignOnDate { get; set; }
        public int? SignOnPort { get; set; }
        public string? Notes { get; set; }

        public int DurationInMonth { get; set; }

        // Applied with SetWagesPaidByAsync after create/update (the create/update endpoints don't take it).
        public Marilog.Kernel.Enums.WagesPaidBy WagesPaidBy { get; set; } = Marilog.Kernel.Enums.WagesPaidBy.Office;
    }
}
