using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Responses
{
    // One entry on the calendar. EntityType + EntityId open the record (/open/{type}/{id});
    // for a reminder they are EntityType.Reminder + the reminder's id.
    public class CalendarItemResponse
    {
        public DateOnly Date { get; set; }
        public CalendarItemKind Kind { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public EntityType EntityType { get; set; }
        public int EntityId { get; set; }
    }
}