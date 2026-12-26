namespace Marilog.Kernel.Rules
{
    public static class DocumentDueRules
    {
        // A document with no due date is due this many days after its document date.
        public const int DefaultDueDays = 30;

        public static DateOnly EffectiveDue(DateOnly docDate, DateOnly? docDue)
            => docDue ?? docDate.AddDays(DefaultDueDays);
    }
}