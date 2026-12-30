using System.Globalization;
using Pysar.Export;
using Pysar.Viewer.Platform;
using Xunit;

namespace Pysar.Viewer.Tests;

public class BrowserPdfPrintTests
{
    private const string ScriptUrl = "data:text/javascript;base64,AAAA";

    private static readonly PrintPaper Paper = new(595.5f, 842.25f, false, "iso-a4");

    [Fact]
    public void ReadPrintScript_ExportsTheFunctionThePrintCallImports()
        => Assert.Contains("export function printPdf(", BrowserPdfPrint.ReadPrintScript());

    [Fact]
    public void BuildPrintCall_ImportsTheScriptItIsGiven()
        => Assert.Contains(
            $"import {{ printPdf }} from \"{ScriptUrl}\";",
            BrowserPdfPrint.BuildPrintCall(ScriptUrl, "pysarPrint1", Paper));

    [Fact]
    public void BuildPrintCall_RemovesThePdfFromTheGlobalScope()
        => Assert.Contains(
            "delete globalThis.pysarPrint1;",
            BrowserPdfPrint.BuildPrintCall(ScriptUrl, "pysarPrint1", Paper));

    [Fact]
    public void BuildPrintCall_WritesThePaperSizeWithADotInEveryCulture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
        try
        {
            Assert.Contains(
                "await printPdf(takePdf(), 595.5, 842.25);",
                BrowserPdfPrint.BuildPrintCall(ScriptUrl, "pysarPrint1", Paper));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}
