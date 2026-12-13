using Marilog.Domain.Entities.NotifiEntities;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Services.ApplicationServices.NotifiServices
{
    /// <summary>
    /// Once a day: each reminder whose date falls from today to today + its "notify days before"
    /// becomes a notification for its owner — once per date (the same date is never sent twice).
    /// A missed day is caught up the next day as long as the date hasn't passed.
    /// </summary>
    public class ReminderNotificationService
    {
        private readonly INotificationRepository _notifications;
        private readonly IRepository<Reminder> _reminders;

        public ReminderNotificationService(INotificationRepository notifications, IRepository<Reminder> reminders)
        {
            _notifications = notifications;
            _reminders = reminders;
        }

        /// <summary>Creates the reminder notifications due today and returns how many were added.</summary>
        public async Task<int> CreateAsync(DateOnly today, CancellationToken ct = default)
        {
            var lastDay = today.AddDays(Reminder.MaxNotifyDaysBefore);

            var reminders = await _reminders.Query()
                .AsNoTracking()
                .Where(r => r.Date <= lastDay && (r.RepeatUntil == null || r.RepeatUntil >= today))
                .ToListAsync(ct);

            var created = new List<Notification>();
            foreach (var r in reminders)
            {
                foreach (var date in r.OccurrencesBetween(today, today.AddDays(r.NotifyDaysBefore)))
                {
                    var days = date.DayNumber - today.DayNumber;
                    var when = days == 0 ? "today" : $"on {date:dd MMM yyyy} (in {(days == 1 ? "1 day" : $"{days} days")})";

                    created.Add(Notification.Create(
                        r.UserId,
                        $"Reminder: {r.Title} — {when}",
                        EntityType.Reminder,
                        r.Id,
                        $"reminder:{r.Id}:{date:yyyyMMdd}"));
                }
            }

            if (created.Count == 0) return 0;

            // Skip dates already sent
            var keys = created.Select(n => n.DedupKey).Distinct().ToList();
            var userIds = created.Select(n => n.UserId).Distinct().ToList();
            var existing = await _notifications.Notifications()
                .Where(n => userIds.Contains(n.UserId) && keys.Contains(n.DedupKey))
                .Select(n => new { n.UserId, n.DedupKey })
                .ToListAsync(ct);
            var sent = existing.Select(e => (e.UserId, e.DedupKey)).ToHashSet();

            var added = 0;
            foreach (var n in created)
            {
                if (!sent.Add((n.UserId, n.DedupKey))) continue;
                _notifications.Add(n);
                added++;
            }

            if (added > 0) await _notifications.SaveChangesAsync(ct);
            return added;
        }
    }
}