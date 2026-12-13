using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Requests.ReminderDTOs
{
    // Used for both create and update.
    public class ReminderRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateOnly Date { get; set; }
        public ReminderRepeat Repeat { get; set; }
        public int RepeatEvery { get; set; } = 1;
        public DateOnly? RepeatUntil { get; set; }
        public int NotifyDaysBefore { get; set; }
    }
}