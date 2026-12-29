using Marilog.Kernel.Enums;

namespace Marilog.Shared.UI.Pages.Companies
{
    /// <summary>Texts for a company's kind and legal form, the same in the dialog and the drawer.</summary>
    public static class CompanyDisplay
    {
        public static string Label(PartyKind kind) => kind.ToString();

        public static string Label(LegalForm form) => form switch
        {
            LegalForm.LimitedLiability => "Limited liability",
            LegalForm.Partnership => "Partnership",
            _ => "Unknown"
        };

        public static string Percent(decimal value) => $"{value:0.######}%";

        public static string DateLabel(PartyKind kind) =>
            kind == PartyKind.Individual ? "Born on" : "Founded on";
    }
}
