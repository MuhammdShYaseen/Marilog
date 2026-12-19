using Marilog.Application.Interfaces.OCR;
using Marilog.Contracts.DTOs.OCR;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Infrastructure.Interfaces.OCR;
using Marilog.Infrastructure.Models.OCR;
using Marilog.Infrastructure.Services.OCR;
using Marilog.Ship.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Marilog.Ship.Services.Files
{
    /// <summary>
    /// The ship's IOcrStarter: the same steps as Marilog's OcrWorker.
    ///   • Word/Excel/PowerPoint/txt → text + "{file}.html" for the preview panel.
    ///   • PDF → OCR (scanned pages get text) → its text layer + thumbnail → compressed.
    ///   • Image → "{file}.pdf" copy → the same as a PDF.
    /// The services are Marilog.Infrastructure's own classes, linked into this project (see the csproj).
    /// Without the tools in C:\Marilog\Tools, OCR and compression are skipped and the rest still runs.
    /// </summary>
    public sealed class ShipFileProcessor : IOcrStarter
    {
        // One file at a time: the ship PC is not a server.
        private static readonly SemaphoreSlim Gate = new(1, 1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IPdfConversionService _pdfConverter;
        private readonly IPdfDirectTextExtractor _pdfText;
        private readonly IThumbnailGenerator _thumbnails;
        private readonly ISearchablePdfService _ocr;
        private readonly IPdfCompressionService _compression;
        private readonly ILogger<ShipFileProcessor> _logger;

        public ShipFileProcessor(
            IServiceScopeFactory scopeFactory,
            IPdfConversionService pdfConverter,
            IPdfDirectTextExtractor pdfText,
            IThumbnailGenerator thumbnails,
            ISearchablePdfService ocr,
            IPdfCompressionService compression,
            ILogger<ShipFileProcessor> logger)
        {
            _scopeFactory = scopeFactory;
            _pdfConverter = pdfConverter;
            _pdfText = pdfText;
            _thumbnails = thumbnails;
            _ocr = ocr;
            _compression = compression;
            _logger = logger;
        }

        public async Task<bool> StartOcr(OcrRequest request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.FilePath))
                return false;

            var fullPath = Path.Combine(ShipDatabase.FilesFolder, request.FilePath);
            if (!File.Exists(fullPath))
            {
                _logger.LogWarning("File processing rejected: file not found | DocumentId: {Id} | File: {File}",
                    request.DocumentId, fullPath);
                return false;
            }

            await Gate.WaitAsync(ct);
            try
            {
                await ProcessAsync(request.DocumentId, fullPath, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "File processing failed | DocumentId: {Id}", request.DocumentId);
            }
            finally
            {
                Gate.Release();
            }

            return true;
        }

        private async Task ProcessAsync(Guid fileGuid, string filePath, CancellationToken ct)
        {
            string? text;
            string? thumbnailPath = null;

            if (OfficeContentExtractor.CanRead(filePath))
            {
                var (officeText, html) = OfficeContentExtractor.Read(filePath);
                await File.WriteAllTextAsync(filePath + ".html", html, ct);
                text = officeText;
            }
            else
            {
                var pdfPath = await _pdfConverter.EnsurePdfAsync(filePath, ct);
                if (pdfPath is null)
                    return;   // no text or preview for this file type

                try
                {
                    await _ocr.ProcessAsync(pdfPath, pdfPath, new OcrOptions(), ct: ct);
                }
                catch (Exception ex)
                {
                    // No tools on this PC, or OCRmyPDF failed on this file: the text the PDF already has is still read.
                    _logger.LogWarning(ex, "OCR skipped | File: {File}", Path.GetFileName(pdfPath));
                }

                text = _pdfText.ExtractText(pdfPath, ct);
                thumbnailPath = await _thumbnails.GenerateAsync(pdfPath, ct);

                try
                {
                    await _compression.CompressAsync(pdfPath, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Compression skipped | File: {File}", Path.GetFileName(pdfPath));
                }
            }

            if (string.IsNullOrWhiteSpace(text) && thumbnailPath is null)
                return;

            // Own scope: StoredFileService needs IOcrStarter, so it can't be injected here.
            await using var scope = _scopeFactory.CreateAsyncScope();
            var files = scope.ServiceProvider.GetRequiredService<IStoredFileService>();
            await files.UpdateContentFromOCRAsync(fileGuid, text ?? string.Empty, thumbnailPath, ct);
        }
    }
}