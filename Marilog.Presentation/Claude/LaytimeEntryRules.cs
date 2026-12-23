namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// How Claude enters a laytime calculation without a silent mistake. ApiDocs adds it when Claude looks up
    /// the laytime area, so it is read before anything is entered and costs nothing in other work.
    /// </summary>
    public static class LaytimeEntryRules
    {
        public const string Text =
            """
            RULES FOR ENTERING LAYTIME
            Marilog calculates what it is given: a wrong reading of the contract or a mistyped time gives a wrong amount without an error. Read every page of the charter party, NOR and SOF, and work out the result yourself before you enter anything. Then:
            - Take every term from the documents and note its clause. What they don't say, or say in two ways, is a question for the user, never a guess.
            - All times are the port's local time as printed in the SOF, without Z or an offset.
            - onceOnDemurrageAlwaysOnDemurrage: true unless the contract says that exceptions keep applying on demurrage. It can change the amount by tens of thousands.
            - Start and end: add a LaytimeCommenced event at the moment the contract starts the time, and a LaytimeCompleted event when the work ended. Don't rely on the NOR and notice hours alone.
            - Rain, crane breakdown, shifting and surveys that the contract excludes: enter each as an exception with its exact times, its factor (0 = not counted; six decimals, 2 cranes of 3 = 0.666667) and the clause in the notes, not as the impact of an event.
            - Set draftSurveyCounts and allowShiftingTime to true: otherwise survey and shifting events are taken out even when the contract is silent. What the contract does exclude is already an exception.
            - Weekend or holidays excluded: calendarType SHEX or WeatherWorkingDay, weekendIncluded false, and the contract's own days and hours. weekendDay1 is the first day, weekendDay2 the last (up to 4 days), and weekendEndTime falls on the day after the last: Thu 12:00 to Sun 08:00 = Thursday, Saturday, 12:00, 08:00. Enter each public holiday as a Holiday exception.
            - appliesOnDemurrage: true only on an exception the contract excludes even on demurrage. Without it, only CraneBreakdown and MechanicalFailure still stop the time after laytime expires.
            - Reversible laytime uses the quantity in the charter terms, not the one in the calculation: set it to the quantity the contract settles on before computing.
            - Before computing, read the events and exceptions back from Marilog and compare every date, time and factor with the documents.
            - Compute and read "warnings" in the result: fix each one from the documents, or tell the user why it stands. Then compare laytime expiry, time used and amount with your own result before commission: demurrage here is gross, and commission goes on the invoice as a separate line with a negative price. If they differ by more than a few dollars, stop and show the user both figures. Give the result with the readings that decide it (start, weekend, what stops the time, demurrage terms), each with its clause. Never finalize; the user does that.
            """;

        public const string Pointer = "Before entering laytime, read its rules: search \"laytime\".";

        public static bool AppliesTo(string path) =>
            path.Contains("laytime", StringComparison.OrdinalIgnoreCase)
            || path.Contains("charter", StringComparison.OrdinalIgnoreCase);
    }
}
