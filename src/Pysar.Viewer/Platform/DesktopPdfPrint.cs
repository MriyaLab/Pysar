using System.Diagnostics;
using System.Runtime.InteropServices;
using Pysar.Export;

namespace Pysar.Viewer.Platform;

/// <summary>
///     Hands a rendered PDF to the desktop print UI: PDFKit on macOS, the shell print verb on
///     Windows, and the default viewer on Linux.
/// </summary>
public static class DesktopPdfPrint
{
    private const string TemporaryPdfPrefix = "pysar-print-";

    private static readonly TimeSpan TemporaryPdfLifetime = TimeSpan.FromDays(1);

    /// <summary>
    ///     Shows the macOS print panel on the calling thread (must be the UI thread). Returns
    ///     <see langword="false"/> when this is not an Apple desktop or the panel could not open.
    /// </summary>
    public static bool TryShowMacPrintPanel(byte[] pdfBytes, string? jobName, PrintPaper paper)
        => MacOsPdfPrint.TryShowPrintPanel(pdfBytes, jobName, paper);

    /// <summary>
    ///     Writes <paramref name="pdfBytes"/> to a temp file and opens the OS print UI or viewer.
    ///     Files left by prints more than a day old are deleted first.
    /// </summary>
    public static void OpenInShell(byte[] pdfBytes)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        DeleteStalePdfs(Path.GetTempPath());
        OpenPath(WriteTemporaryPdf(pdfBytes));
    }

    public static string WriteTemporaryPdf(byte[] pdfBytes)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        var path = Path.Combine(Path.GetTempPath(), $"{TemporaryPdfPrefix}{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdfBytes);
        return path;
    }

    /// <summary>
    ///     Deletes the PDFs earlier prints left in <paramref name="directory"/>. Nothing says when the
    ///     application a PDF was handed to has finished with it, so age stands in for that.
    /// </summary>
    internal static void DeleteStalePdfs(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        var oldestKept = DateTime.UtcNow - TemporaryPdfLifetime;

        foreach (var path in Directory.GetFiles(directory, $"{TemporaryPdfPrefix}*.pdf"))
        {
            try
            {
                if (File.GetLastWriteTimeUtc(path) < oldestKept)
                    File.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Still open in a viewer, or another user's in a shared temp directory. Tidying up
                // must not stop the print that was asked for; the next one tries again.
            }
        }
    }

    internal static void OpenPath(string pdfPath)
    {
        if (OperatingSystem.IsWindows())
        {
            var startInfo = new ProcessStartInfo(pdfPath) { UseShellExecute = true };

            // Edge, the default PDF handler on a clean Windows, registers no print verb; opening the
            // file still leaves the reader one click from printing instead of failing outright.
            if (startInfo.Verbs.Contains("print", StringComparer.OrdinalIgnoreCase))
                startInfo.Verb = "print";

            Process.Start(startInfo);
            return;
        }

        if (OperatingSystem.IsMacOS())
        {
            Process.Start(new ProcessStartInfo("open") { ArgumentList = { pdfPath }, UseShellExecute = false });
            return;
        }

        if (OperatingSystem.IsLinux())
        {
            Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { pdfPath }, UseShellExecute = false });
            return;
        }

        throw new PlatformNotSupportedException(
            $"Printing is not supported on {RuntimeInformation.OSDescription}.");
    }
}
