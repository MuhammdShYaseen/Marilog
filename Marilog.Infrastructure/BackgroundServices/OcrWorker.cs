using Marilog.Contracts.DTOs.OCR;
using Marilog.Infrastructure.Services.OCR;
using Marilog.Infrastructure.Interfaces.OCR;
using Marilog.Infrastructure.Models.OCR;
using Marilog.Infrastructure.Queues.OCR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Marilog.Infrastructure.BackgroundServices
{
    public sealed class OcrWorker : BackgroundService
    {
        private readonly ILogger<OcrWorker> _logger;
        private readonly OcrQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly SemaphoreSlim _gate = new(2);
        public OcrWorker(
            ILogger<OcrWorker> logger,
            OcrQueue queue,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _queue = queue;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation("Marilog OCR Worker ready");

            await foreach (var request in _queue.Reader.ReadAllAsync(ct))
            {
                // At most 2 files at once, so a big batch (e.g. reprocessing old files) can't overload the server.
                await _gate.WaitAsync(ct);
                _ = Task.Run(async () =>
                {
                    try { await ProcessAsync(request, CancellationToken.None); }
                    finally { _gate.Release(); }
                });
            }
        }

        private async Task ProcessAsync(OcrRequest request, CancellationToken ct)
        {
            _logger.LogInformation("OCR started | DocumentId: {Id} | File: {File}", request.DocumentId, Path.GetFileName(request.FilePath));
            using var scope = _scopeFactory.CreateScope();
            var _pdfService = scope.ServiceProvider.GetRequiredService<ISearchablePdfService>();
            var _callbackService = scope.ServiceProvider.GetRequiredService<ICallBackService>();
            var _compressionService = scope.ServiceProvider.GetRequiredService<IPdfCompressionService>();
            var _pdfDirectText = scope.ServiceProvider.GetRequiredService<IPdfDirectTextExtractor>();
            var _pdfThumbnail = scope.ServiceProvider.GetRequiredService<IThumbnailGenerator>();
            var _pdfConverter = scope.ServiceProvider.GetRequiredService<IPdfConversionService>();

            var ocrOptions = new OcrOptions
            {
                Languages = "eng+ara",
                RenderDpi = 300,
                MinConfidence = 35f,
                KeepOriginalBackup = true
            };

            // Word/Excel/PowerPoint/txt: read the text directly and keep an HTML copy for the preview panel ("{file}.html").
            if (OfficeContentExtractor.CanRead(request.FilePath))
            {
                try
                {
                    var (text, html) = OfficeContentExtractor.Read(request.FilePath);
                    await File.WriteAllTextAsync(request.FilePath + ".html", html, ct);

                    if (!string.IsNullOrWhiteSpace(text))
                        await _callbackService.NotifyOcrCompletedAsync(request.DocumentId, text, null, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Reading office file failed | DocumentId: {Id}", request.DocumentId);
                }
                return;
            }

            // PDFs as they are; images get a PDF copy next to them ("{file}.pdf") for OCRmyPDF.
            string? pdfPath;
            try
            {
                pdfPath = await _pdfConverter.EnsurePdfAsync(request.FilePath, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Image to PDF failed | DocumentId: {Id}", request.DocumentId);
                return;
            }

            if (pdfPath is null)
            {
                _logger.LogWarning("No text extraction for this file type | DocumentId: {Id} | File: {File}",
                    request.DocumentId, Path.GetFileName(request.FilePath));
                return;
            }

            try
            {
                await _pdfService.ProcessAsync(inputPdfPath: pdfPath, outputPdfPath: pdfPath, ocrOptions, ct: ct);
            }
            catch (Exception ex)
            {
                // No OCR (OCRmyPDF not installed, e.g. Marilog Personal, or it failed on this file):
                // still read the text the PDF already has and make the thumbnail. Scanned pages just get no text.
                _logger.LogWarning(ex, "OCR skipped | DocumentId: {Id}", request.DocumentId);
            }

            var extractedContent = _pdfDirectText.ExtractText(pdfPath, ct);
            var thumbnailPath = await _pdfThumbnail.GenerateAsync(pdfPath);
            if (!string.IsNullOrWhiteSpace(extractedContent))
            {
                await _callbackService.NotifyOcrCompletedAsync(request.DocumentId, extractedContent, thumbnailPath, ct);
            }
            else
            {
                _logger.LogError("extracted content failed | DocumentId: {Id}", request.DocumentId);
            }

            await CleanupAsync(pdfPath, request.DocumentId, _compressionService);
        }

        private async Task CleanupAsync(string filePath, Guid documentId, IPdfCompressionService _compressionService)
        {
            // كمبريس — best-effort، ما لازم يفشل الـ job لو صار خطأ هنا
            try
            {
                await _compressionService.CompressAsync(filePath, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Compression step failed, continuing | DocumentId: {Id}", documentId);
            }

            // حذف نسخة الـ backup
            var backupPath = filePath + ".original.bak";
            try
            {
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                    _logger.LogInformation(
                        "Backup deleted | DocumentId: {Id} | File: {File}",
                        documentId, Path.GetFileName(backupPath));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to delete backup | DocumentId: {Id} | File: {File}",
                    documentId, Path.GetFileName(backupPath));
            }
        }
    }
}
