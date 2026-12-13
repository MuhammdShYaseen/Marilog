using Marilog.Domain.Common;
using Marilog.Kernel.Enums;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// A personal reminder: only its owner sees it and is notified.
    /// Date only (no time) — the notification goes out with the daily digest.
    /// A repeating reminder is one row; its dates are computed, never stored.
    /// </summary>
    public class Reminder : Entity
    {
        public const int TitleMaxLength = 200;
        public const int NotesMaxLength = 1000;
        public const int MaxRepeatEvery = 365;
        public const int MaxNotifyDaysBefore = 365;

        public Guid UserId { get; private set; }
        public string Title { get; private set; } = null!;
        public string? Notes { get; private set; }

        // The first date (the only one when it doesn't repeat).
        public DateOnly Date { get; private set; }
        public ReminderRepeat Repeat { get; private set; }
        public int RepeatEvery { get; private set; } = 1;     // e.g. every 15 days, every 1 month
        public DateOnly? RepeatUntil { get; private set; }

        // 0 = on the day itself.
        public int NotifyDaysBefore { get; private set; }

        private Reminder() { }

        public static Reminder Create(Guid userId, string title, string? notes, DateOnly date,
            ReminderRepeat repeat, int repeatEvery, DateOnly? repeatUntil, int notifyDaysBefore)
        {
            if (userId == Guid.Empty) throw new ArgumentException("Invalid user.");

            var reminder = new Reminder { UserId = userId };
            reminder.Set(title, notes, date, repeat, repeatEvery, repeatUntil, notifyDaysBefore);
            return reminder;
        }

        public void Update(string title, string? notes, DateOnly date,
            ReminderRepeat repeat, int repeatEvery, DateOnly? repeatUntil, int notifyDaysBefore)
        {
            Set(title, notes, date, repeat, repeatEvery, repeatUntil, notifyDaysBefore);
            Touch();
        }

        /// <summary>The reminder's dates from..to (both included), in order.</summary>
        public IEnumerable<DateOnly> OccurrencesBetween(DateOnly from, DateOnly to)
        {
            var last = RepeatUntil is { } until && until < to ? until : to;
            if (from > last) yield break;

            if (Repeat == ReminderRepeat.None)
            {
                if (Date >= from && Date <= last) yield return Date;
                yield break;
            }

            // Every date is counted from Date (never from the previous one), so a 31st doesn't drift to the 28th.
            var k = FirstIndexNear(from);
            while (true)
            {
                var occurrence = Nth(k++);
                if (occurrence > last) yield break;
                if (occurrence >= from) yield return occurrence;
            }
        }

        private DateOnly Nth(int k) => Repeat switch
        {
            ReminderRepeat.Days => Date.AddDays(k * RepeatEvery),
            ReminderRepeat.Weeks => Date.AddDays(k * RepeatEvery * 7),
            ReminderRepeat.Months => Date.AddMonths(k * RepeatEvery),
            ReminderRepeat.Years => Date.AddYears(k * RepeatEvery),
            _ => Date
        };

        // Jumps close to `from` instead of walking from Date one step at a time.
        private int FirstIndexNear(DateOnly from)
        {
            if (from <= Date) return 0;

            var k = Repeat switch
            {
                ReminderRepeat.Days => (from.DayNumber - Date.DayNumber) / RepeatEvery,
                ReminderRepeat.Weeks => (from.DayNumber - Date.DayNumber) / (RepeatEvery * 7),
                ReminderRepeat.Months => ((from.Year - Date.Year) * 12 + from.Month - Date.Month) / RepeatEvery,
                ReminderRepeat.Years => (from.Year - Date.Year) / RepeatEvery,
                _ => 0
            };

            return Math.Max(0, k - 1);
        }

        private void Set(string title, string? notes, DateOnly date,
            ReminderRepeat repeat, int repeatEvery, DateOnly? repeatUntil, int notifyDaysBefore)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);

            title = title.Trim();
            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            if (title.Length > TitleMaxLength)
                throw new ArgumentException($"Title can't be longer than {TitleMaxLength} characters.");

            if (notes?.Length > NotesMaxLength)
                throw new ArgumentException($"Notes can't be longer than {NotesMaxLength} characters.");

            if (!Enum.IsDefined(repeat))
                throw new ArgumentException("Invalid repeat.");

            if (notifyDaysBefore is < 0 or > MaxNotifyDaysBefore)
                throw new ArgumentException($"Notify days before must be between 0 and {MaxNotifyDaysBefore}.");

            if (repeat == ReminderRepeat.None)
            {
                repeatEvery = 1;
                repeatUntil = null;
            }
            else
            {
                if (repeatEvery is < 1 or > MaxRepeatEvery)
                    throw new ArgumentException($"Repeat every must be between 1 and {MaxRepeatEvery}.");

                if (repeatUntil is { } until && until < date)
                    throw new ArgumentException("Repeat until can't be before the first date.");
            }

            Title = title;
            Notes = notes;
            Date = date;
            Repeat = repeat;
            RepeatEvery = repeatEvery;
            RepeatUntil = repeatUntil;
            NotifyDaysBefore = notifyDaysBefore;
        }
    }
}