using System.Runtime.Versioning;
using Pysar.Export;

namespace Pysar.Viewer.Platform;

/// <summary>Opens the Android print dialog for a PDF.</summary>
[SupportedOSPlatform("android")]
public static partial class AndroidPdfPrint
{
    /// <summary>
    ///     Completes once the dialog has been asked for. May be called from any thread.
    /// </summary>
    /// <exception cref="InvalidOperationException">No activity is open to show the dialog from.</exception>
    public static Task PrintAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        return ShowPrintDialogAsync(pdfBytes, jobName, paper);
    }

    private static partial Task ShowPrintDialogAsync(byte[] pdfBytes, string jobName, PrintPaper paper);

#if !ANDROID
    private static partial Task ShowPrintDialogAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
        => throw new PlatformNotSupportedException(
            "This build of Pysar.Viewer has no Android printing. An application that targets Android gets the "
            + "build that has it.");
#endif
}
