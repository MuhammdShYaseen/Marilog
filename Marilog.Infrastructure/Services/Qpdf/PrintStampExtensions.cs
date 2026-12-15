using Marilog.Application.Services.ApplicationServices.Licensing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace Marilog.Infrastructure.Services.Qpdf
{
    /// <summary>The edition and license line at the foot of every page Marilog prints (PrintStamp).
    /// In the page foreground, below the margin: it never moves the page's own content.</summary>
    public static class PrintStampExtensions
    {
        public static void AddPrintStamp(this PageDescriptor page) =>
            page.Foreground()
                .AlignBottom()
                .AlignCenter()
                .PaddingBottom(6)
                .Text(PrintStamp.Text)
                .FontSize(6.5f)
                .FontColor(Colors.Grey.Medium);
    }
}