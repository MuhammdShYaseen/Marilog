using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;
using MudBlazor;

namespace Marilog.Shared.UI.Pages.Distributions
{
    /// <summary>Texts and colors for distributions, the same in the list, the drawer and the dialogs.</summary>
    public static class DistributionDisplay
    {
        public static string Label(DistributionKind kind) => kind switch
        {
            DistributionKind.LossAllocation => "Loss allocation",
            DistributionKind.CashCall => "Cash call",
            _ => "Profit"
        };

        public static Color StatusColor(DistributionStatus status) => status switch
        {
            DistributionStatus.Approved => Color.Success,
            DistributionStatus.Cancelled => Color.Default,
            _ => Color.Warning
        };

        // Who owes whom, in one sentence.
        public static string Explain(DistributionKind kind, decimal proposed) => kind switch
        {
            DistributionKind.CashCall => "Each shareholder owes the company a part.",
            DistributionKind.LossAllocation => "The loss is carried by the shareholders: each owes the company a part.",
            _ when proposed > 0 => "The company owes each shareholder a part.",
            _ => "Nothing to distribute: the balance stays in the company."
        };

        public static string Period(DistributionResponse x) => x is { PeriodFrom: { } from, PeriodTo: { } to }
            ? $"{Date(from)} – {Date(to)}"
            : "—";

        public static string Date(DateOnly date) => date.ToString("dd MMM yyyy");
        public static Color SignColor(decimal amount) => amount < 0 ? Color.Error : Color.Default;
    }
}
