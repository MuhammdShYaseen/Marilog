using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    public class ReminderResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateOnly Date { get; set; }
        public ReminderRepeat Repeat { get; set; }
        public int RepeatEvery { get; set; }
        public DateOnly? RepeatUntil { get; set; }
        public int NotifyDaysBefore { get; set; }
    }
}