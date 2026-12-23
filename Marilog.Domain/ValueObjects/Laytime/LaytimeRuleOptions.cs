using System;

namespace Marilog.Domain.ValueObjects.Laytime
{
    /// <summary>
    /// خيارات تشغيلية مستخرجة من Charter Party تتحكم بكيفية احتساب الـ Laytime.
    /// </summary>
    public class LaytimeRuleOptions
    {
        public bool DraftSurveyCounts { get; private set; }

        public bool HolidaysIncluded { get; private set; }

        /// <summary>
        /// هل أيام نهاية الأسبوع (WeekendDay1/2) محتسبة ضمن الـ Laytime أم مستبعدة.
        /// true = محتسبة (لا يوجد استبعاد)، false = مستبعدة.
        /// </summary>
        public bool WeekendIncluded { get; private set; }

        /// <summary>اليوم الأول لعطلة نهاية الأسبوع (مثال: Friday). null = لا يوجد عطلة أسبوعية محددة.</summary>
        public DayOfWeek? WeekendDay1 { get; private set; }

        /// <summary>آخر يوم في عطلة نهاية الأسبوع (اختياري — مثال: Friday + Saturday يومان، Thursday + Saturday ثلاثة أيام).</summary>
        public DayOfWeek? WeekendDay2 { get; private set; }


        /// <summary>LT-11: time on WeekendDay1 when the weekend exclusion starts (null = 00:00)</summary>
        public TimeSpan? WeekendStartTime { get; private set; }

        /// <summary>LT-11: time on the day after the last weekend day when the exclusion ends (null = 00:00)</summary>
        public TimeSpan? WeekendEndTime { get; private set; }
        public bool TimeReversible { get; private set; }

        public bool AllowShiftingTime { get; private set; }

        private LaytimeRuleOptions()
        {

        }

        public static LaytimeRuleOptions Create(
            bool draftSurveyCounts,
            bool holidaysIncluded,
            bool weekendIncluded,
            DayOfWeek? weekendDay1,
            DayOfWeek? weekendDay2,
            bool timeReversible,
            bool allowShiftingTime,
            TimeSpan? weekendStartTime = null,
            TimeSpan? weekendEndTime = null)
        {
            if (!weekendIncluded && weekendDay1 is null)
                throw new ArgumentException(
                    "WeekendDay1 must be specified when WeekendIncluded is false (a weekend day must be defined to exclude it).",
                    nameof(weekendDay1));

            if (weekendDay1 is not null && weekendDay1 == weekendDay2)
                throw new ArgumentException(
                    "WeekendDay1 and WeekendDay2 cannot be the same day.", nameof(weekendDay2));

            if (weekendDay1 is null && weekendDay2 is not null)
                throw new ArgumentException(
                    "WeekendDay2 cannot be set without WeekendDay1.", nameof(weekendDay2));

            if (weekendStartTime is { } start && (start < TimeSpan.Zero || start >= TimeSpan.FromDays(1)))
                throw new ArgumentException("Weekend start time must be a time of day.", nameof(weekendStartTime));

            if (weekendEndTime is { } end && (end < TimeSpan.Zero || end >= TimeSpan.FromDays(1)))
                throw new ArgumentException("Weekend end time must be a time of day.", nameof(weekendEndTime));

            // Day 1 to day 2 is a range: up to 4 days, or 2 consecutive days entered in reverse order
            if (weekendDay1 is { } d1 && weekendDay2 is { } d2 && ((int)d2 - (int)d1 + 7) % 7 is 4 or 5)
                throw new ArgumentException(
                    "The weekend runs from day 1 to day 2 and can't be longer than 4 days (e.g. Thursday to Saturday).",
                    nameof(weekendDay2));

            return new LaytimeRuleOptions
            {
                DraftSurveyCounts = draftSurveyCounts,
                HolidaysIncluded = holidaysIncluded,
                WeekendIncluded = weekendIncluded,
                WeekendDay1 = weekendDay1,
                WeekendDay2 = weekendDay2,
                TimeReversible = timeReversible,
                AllowShiftingTime = allowShiftingTime,
                WeekendStartTime = weekendStartTime,
                WeekendEndTime = weekendEndTime
            };
        }

        /// <summary>
        /// Default: SHEX and weather working days exclude the weekend. SHINC and SSHINC count it whatever is set here.
        /// Draft surveys and shifting count until the contract says otherwise: no clause, no deduction.
        /// </summary>
        public static LaytimeRuleOptions CreateDefault() =>
            new()
            {
                DraftSurveyCounts = true,
                HolidaysIncluded = false,
                WeekendIncluded = false,
                WeekendDay1 = DayOfWeek.Friday,
                WeekendDay2 = null,
                TimeReversible = false,
                AllowShiftingTime = true
            };

    }
}