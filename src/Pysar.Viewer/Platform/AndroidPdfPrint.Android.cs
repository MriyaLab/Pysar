using Android.Content;
using Android.OS;
using Android.Print;
using Java.IO;
using Pysar.Export;

namespace Pysar.Viewer.Platform;

public static partial class AndroidPdfPrint
{
    private static partial Task ShowPrintDialogAsync(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        // Android refuses to print from any other context than an activity.
        var activity = CurrentActivityProvider.CurrentActivity
            ?? throw new InvalidOperationException("No current Android activity for printing.");

        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        activity.RunOnUiThread(() =>
        {
            try
            {
                var printManager = (PrintManager?)activity.GetSystemService(Context.PrintService)
                    ?? throw new InvalidOperationException("Print service is unavailable.");

                printManager.Print(
                    jobName, new PdfPrintDocumentAdapter(jobName, pdfBytes), CreatePrintAttributes(paper, jobName));
                shown.SetResult();
            }
            catch (Exception exception)
            {
                shown.SetException(exception);
            }
        });

        return shown.Task;
    }

    private static PrintAttributes CreatePrintAttributes(PrintPaper paper, string jobName)
    {
        var mediaSize = paper.PaperName == "iso-a4"
            ? PrintAttributes.MediaSize.IsoA4!
            : new PrintAttributes.MediaSize(
                "pysar:report",
                jobName,
                paper.PortraitWidthMils,
                paper.PortraitHeightMils);

        if (paper.IsLandscape)
            mediaSize = mediaSize.AsLandscape();

        return new PrintAttributes.Builder()
            .SetMediaSize(mediaSize)
            .SetMinMargins(PrintAttributes.Margins.NoMargins!)
            .Build();
    }

    private sealed class PdfPrintDocumentAdapter(string jobName, byte[] pdfBytes) : PrintDocumentAdapter
    {
        public override void OnLayout(
            PrintAttributes? oldAttributes,
            PrintAttributes? newAttributes,
            CancellationSignal? cancellationSignal,
            LayoutResultCallback? callback,
            Bundle? extras)
        {
            if (cancellationSignal?.IsCanceled == true)
            {
                callback?.OnLayoutCancelled();
                return;
            }

            var info = new PrintDocumentInfo.Builder(jobName)
                .SetContentType(PrintContentType.Document)
                .SetPageCount(PrintDocumentInfo.PageCountUnknown)
                .Build();

            callback?.OnLayoutFinished(info, true);
        }

        public override void OnWrite(
            PageRange[]? pages,
            ParcelFileDescriptor? destination,
            CancellationSignal? cancellationSignal,
            WriteResultCallback? callback)
        {
            try
            {
                if (destination is null)
                {
                    callback?.OnWriteFailed("Print destination is unavailable.");
                    return;
                }

                using var output = new FileOutputStream(destination.FileDescriptor);
                output.Write(pdfBytes);
                callback?.OnWriteFinished([PageRange.AllPages!]);
            }
            catch (Exception exception)
            {
                callback?.OnWriteFailed(exception.Message);
            }
        }
    }
}
