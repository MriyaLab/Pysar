using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text;
using Pysar.Export;

namespace Pysar.Viewer.Platform;

/// <summary>
///     Opens the browser's print dialog for a PDF, for hosts that run on WebAssembly without Blazor's
///     <c>IJSRuntime</c>.
/// </summary>
/// <remarks>
///     <c>[JSImport]</c> needs a browser target framework this assembly does not have, and an imported
///     module cannot be called from here either. So the PDF is left on <c>globalThis</c> and a
///     one-line module, new for every print, takes it from there.
/// </remarks>
public static class BrowserPdfPrint
{
    private const string PrintScriptResource = "Pysar.Viewer.Scripts.reportPrint.js";

    // The same URL every time, so the browser keeps one instance of the script. That instance is what
    // removes the previous print's frame.
    private static readonly Lazy<string> PrintScriptUrl = new(() => ToModuleUrl(ReadPrintScript()));

    /// <summary>Completes when the dialog has been asked for, or throws when the PDF did not load.</summary>
    [SupportedOSPlatform("browser")]
    public static async Task PrintAsync(byte[] pdfBytes, PrintPaper paper)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);

        var pdfProperty = $"pysarPrint{Guid.NewGuid():N}";
        var module = ToModuleUrl(BuildPrintCall(PrintScriptUrl.Value, pdfProperty, paper));

        JSHost.GlobalThis.SetProperty(pdfProperty, pdfBytes);
        using var _ = await JSHost.ImportAsync(pdfProperty, module).ConfigureAwait(true);
    }

    // The PDF never gets a name of its own in the module: the browser keeps every module it has loaded,
    // and would keep the PDF with it.
    internal static string BuildPrintCall(string printScriptUrl, string pdfProperty, PrintPaper paper)
        => FormattableString.Invariant(
            $$"""
              import { printPdf } from "{{printScriptUrl}}";
              function takePdf() {
                  const pdf = globalThis.{{pdfProperty}};
                  delete globalThis.{{pdfProperty}};
                  return pdf;
              }
              await printPdf(takePdf(), {{paper.WidthPt}}, {{paper.HeightPt}});
              """);

    internal static string ReadPrintScript()
    {
        using var stream = typeof(BrowserPdfPrint).Assembly.GetManifestResourceStream(PrintScriptResource)
            ?? throw new InvalidOperationException($"Embedded script '{PrintScriptResource}' is missing.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    private static string ToModuleUrl(string script)
        => "data:text/javascript;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(script));
}
