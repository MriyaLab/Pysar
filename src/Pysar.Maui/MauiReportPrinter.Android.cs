using Pysar.Export;
using Pysar.Viewer.Platform;

namespace Pysar.Maui;

public sealed partial class MauiReportPrinter
{
    private partial Task PrintPdfAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
        => AndroidPdfPrint.PrintAsync(pdfBytes, jobName, paper);
}
