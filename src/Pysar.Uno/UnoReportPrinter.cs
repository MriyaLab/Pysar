using Microsoft.UI.Dispatching;
using Pysar.Elements;
using Pysar.Export;
using Pysar.Skia;
using Pysar.Viewer.Platform;

namespace Pysar.Uno;

/// <summary>
///     Renders a vector PDF and hands it to whatever the host can print with: the system Print panel on
///     macOS, the print sheet on iOS, the print dialog on Android and the browser's print dialog on
///     WebAssembly. Windows prints through the default PDF application, or opens the PDF there when it
///     registers no print verb. Linux opens the PDF in the default viewer.
/// </summary>
/// <remarks>
///     These are runtime checks, not compile-time ones: this is a single <c>net10.0</c> assembly
///     that every Uno head loads, so the host is only known once it runs.
/// </remarks>
public sealed class UnoReportPrinter : IReportPrinter
{
    private readonly SkiaReportRenderer _renderer;

    public UnoReportPrinter(SkiaReportRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        _renderer = renderer;
    }

    public async Task PrintAsync(Report report, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);

        // Prefer the queue registration captured on OnLaunched: PrintAsync is often awaited off the
        // UI thread after PDF rendering, and GetForCurrentThread() is then null. Fall back to the
        // caller's queue when registration ran without one (tests). Uno has no static UI dispatcher.
        var dispatcher = OperatingSystem.IsMacOS() || OperatingSystem.IsIOS()
            ? UnoRegistration.UiDispatcher ?? UnoRegistration.TryGetCurrentDispatcher()
            : null;

        var pdfBytes = await _renderer.RenderToPdfBytesAsync(report, cancellationToken)
            .ConfigureAwait(false);

        // Between rendering and the panel is the last point a cancellation can still be honoured:
        // once the system owns the print panel it is the user's, not the caller's, to dismiss.
        cancellationToken.ThrowIfCancellationRequested();

        if (OperatingSystem.IsBrowser())
        {
            await BrowserPdfPrint.PrintAsync(pdfBytes, PrintPaper.From(report.PageFormat)).ConfigureAwait(false);
            return;
        }

        if (OperatingSystem.IsAndroid())
        {
            await AndroidPdfPrint.PrintAsync(pdfBytes, GetJobName(report), PrintPaper.From(report.PageFormat))
                .ConfigureAwait(false);
            return;
        }

        if (dispatcher is not null
            && await TryShowPrintPanelAsync(dispatcher, report, pdfBytes, cancellationToken)
                .ConfigureAwait(false))
        {
            return;
        }

        if (OperatingSystem.IsIOS())
            throw new NotSupportedException("Printing is not available on this device.");

        DesktopPdfPrint.OpenInShell(pdfBytes);
    }

    /// <summary>
    ///     Shows the macOS Print panel or the iOS print sheet, returning <c>false</c> when it could not
    ///     be shown. The caller then opens the PDF in the default viewer, where there is one.
    /// </summary>
    private static async Task<bool> TryShowPrintPanelAsync(
        DispatcherQueue dispatcher, Report report, byte[] pdfBytes, CancellationToken cancellationToken)
    {
        var jobName = GetJobName(report);
        var paper = PrintPaper.From(report.PageFormat);

        if (dispatcher.HasThreadAccess)
            return ShowPrintPanel(pdfBytes, jobName, paper);

        var shown = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!dispatcher.TryEnqueue(() =>
            {
                // Checked again here rather than only before the enqueue: the panel is modal, so a
                // cancellation that arrives while this sits in the queue is the last chance to avoid
                // opening a dialog for an operation the caller has already abandoned.
                if (cancellationToken.IsCancellationRequested)
                {
                    shown.TrySetCanceled(cancellationToken);
                    return;
                }

                try
                {
                    shown.TrySetResult(ShowPrintPanel(pdfBytes, jobName, paper));
                }
                catch (Exception ex)
                {
                    shown.TrySetException(ex);
                }
            }))
        {
            return false;
        }

        return await shown.Task.ConfigureAwait(false);
    }

    private static string GetJobName(Report report)
        => string.IsNullOrWhiteSpace(report.Metadata.Title) ? "Report" : report.Metadata.Title;

    private static bool ShowPrintPanel(byte[] pdfBytes, string jobName, PrintPaper paper)
        => OperatingSystem.IsIOS()
            ? IosPdfPrint.TryShowPrintSheet(pdfBytes, jobName, paper)
            : DesktopPdfPrint.TryShowMacPrintPanel(pdfBytes, jobName, paper);
}
