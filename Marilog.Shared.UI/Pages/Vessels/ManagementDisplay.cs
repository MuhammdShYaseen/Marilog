using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;

namespace Marilog.Shared.UI.Pages.Vessels
{
    /// <summary>Texts for a management fee, the same in the dialog and the vessel drawer.</summary>
    public static class ManagementDisplay
    {
        public static string Label(FeeBasis basis) => basis switch
        {
            FeeBasis.PerDay => "Per day",
            FeeBasis.PerMonth => "Per month",
            FeeBasis.PerYear => "Per year",
            FeeBasis.PercentOfRevenue => "% of revenue",
            FeeBasis.PercentOfCosts => "% of costs",
            _ => basis.ToString()
        };

        // "500.00 USD per day", "3% of revenue"
        public static string Fee(ManagementAgreementResponse x) => x.FeeBasis switch
        {
            FeeBasis.PercentOfRevenue => $"{x.Amount:0.####}% of revenue",
            FeeBasis.PercentOfCosts => $"{x.Amount:0.####}% of costs",
            _ => $"{x.Amount:N2} {x.CurrencyCode} {Label(x.FeeBasis).ToLowerInvariant()}"
        };
    }
}
