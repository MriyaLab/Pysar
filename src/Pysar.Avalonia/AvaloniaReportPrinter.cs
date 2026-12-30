using System.Runtime.Versioning;
using Avalonia.Threading;
using Pysar.Elements;
using Pysar.Export;
using Pysar.Skia;
using Pysar.Viewer.Platform;

namespace Pysar.Avalonia;

/// <summary>
///     Renders a vector PDF and opens the host's print UI: the system Print panel on macOS, the print
///     sheet on iOS, the print dialog on Android and the browser's print dialog on WebAssembly. Windows
///     prints through the default PDF application, or opens the PDF there when it registers no print
///     verb. Linux opens the PDF in the default viewer.
/// </summary>
public sealed class AvaloniaReportPrinter : IReportPrinter
{
    private readonly SkiaReportRenderer _renderer;

    public AvaloniaReportPrinter(SkiaReportRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        _renderer = renderer;
    }

    public async Task PrintAsync(Report report, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);

        var pdfBytes = await _renderer.RenderToPdfBytesAsync(report, cancellationToken)
            .ConfigureAwait(false);

        var jobName = string.IsNullOrWhiteSpace(report.Metadata.Title)
            ? "Report"
            : report.Metadata.Title;
        var paper = PrintPaper.From(report.PageFormat);

        if (OperatingSystem.IsMacOS())
        {
            // PDFKit runOperation must run on the AppKit UI thread.
            if (Dispatcher.UIThread.CheckAccess())
                ShowMacOrThrow(pdfBytes, jobName, paper);
            else
                await Dispatcher.UIThread.InvokeAsync(() => ShowMacOrThrow(pdfBytes, jobName, paper));

            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (OperatingSystem.IsBrowser())
        {
            await BrowserPdfPrint.PrintAsync(pdfBytes, paper).ConfigureAwait(false);
            return;
        }

        if (OperatingSystem.IsAndroid())
        {
            await AndroidPdfPrint.PrintAsync(pdfBytes, jobName, paper).ConfigureAwait(false);
            return;
        }

        if (OperatingSystem.IsIOS())
        {
            await ShowPrintSheetAsync(pdfBytes, jobName, paper).ConfigureAwait(false);
            return;
        }

        DesktopPdfPrint.OpenInShell(pdfBytes);
    }

    private static void ShowMacOrThrow(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        if (!DesktopPdfPrint.TryShowMacPrintPanel(pdfBytes, jobName, paper))
            throw new InvalidOperationException("macOS print panel could not be shown for this PDF.");
    }

    [SupportedOSPlatform("ios")]
    private static async Task ShowPrintSheetAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        // UIKit may only be used on the UI thread.
        var isShown = await Dispatcher.UIThread.InvokeAsync(
            () => IosPdfPrint.TryShowPrintSheet(pdfBytes, jobName, paper));

        if (!isShown)
            throw new NotSupportedException("Printing is not available on this device.");
    }
}
