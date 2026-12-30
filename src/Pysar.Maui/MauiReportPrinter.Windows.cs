using Pysar.Export;
using Pysar.Viewer.Platform;

namespace Pysar.Maui;

public sealed partial class MauiReportPrinter
{
    private partial Task PrintPdfAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        // Not the temp directory: Windows redirects what a packaged application writes there, and the
        // application that opens the PDF would not find it.
        DesktopPdfPrint.OpenInShell(pdfBytes, FileSystem.CacheDirectory);

        return Task.CompletedTask;
    }
}
