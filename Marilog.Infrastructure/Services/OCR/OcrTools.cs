using Marilog.Kernel;
using System.Diagnostics;

namespace Marilog.Infrastructure.Services.OCR
{
    /// <summary>
    /// Where the OCR tools are: C:\Marilog\Tools, installed with every Marilog program (office and ship),
    /// else PATH (the developer's computer).
    ///   Tools\python\python.exe        OCRmyPDF (python -m ocrmypdf)
    ///   Tools\tesseract\tesseract.exe  Tesseract + tessdata (eng, ara)
    ///   Tools\gs\bin\gswin64c.exe      Ghostscript
    /// Linked into Marilog.Ship too (see its csproj).
    /// </summary>
    public static class OcrTools
    {
        private static string Python => Path.Combine(MarilogPaths.Tools, "python", "python.exe");
        private static string TesseractFolder => Path.Combine(MarilogPaths.Tools, "tesseract");
        private static string GhostscriptBin => Path.Combine(MarilogPaths.Tools, "gs", "bin");

        /// <summary>OCRmyPDF: the bundled one when present, else "ocrmypdf" from PATH. Add its arguments after this.</summary>
        public static ProcessStartInfo OcrMyPdf()
        {
            if (!File.Exists(Python))
                return NewProcess("ocrmypdf");

            var psi = NewProcess(Python);
            psi.ArgumentList.Add("-m");
            psi.ArgumentList.Add("ocrmypdf");
            // OCRmyPDF finds Tesseract and Ghostscript on PATH: the bundled ones first.
            psi.Environment["PATH"] = $"{TesseractFolder};{GhostscriptBin};{psi.Environment["PATH"]}";
            psi.Environment["TESSDATA_PREFIX"] = Path.Combine(TesseractFolder, "tessdata");
            return psi;
        }

        /// <summary>Ghostscript: the bundled one when present, else "gswin64c" from PATH.</summary>
        public static ProcessStartInfo Ghostscript()
        {
            var bundled = Path.Combine(GhostscriptBin, "gswin64c.exe");
            return NewProcess(File.Exists(bundled) ? bundled : "gswin64c");
        }

        private static ProcessStartInfo NewProcess(string fileName) => new()
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
    }
}