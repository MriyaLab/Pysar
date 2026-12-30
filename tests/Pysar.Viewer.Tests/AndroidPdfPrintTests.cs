using System.Diagnostics.CodeAnalysis;
using Pysar.Export;
using Pysar.Viewer.Platform;
using Xunit;

namespace Pysar.Viewer.Tests;

[SuppressMessage("Interoperability", "CA1416", Justification = "What it does off Android is what is tested.")]
public class AndroidPdfPrintTests
{
    private static readonly byte[] PdfBytes = [1];
    private static readonly PrintPaper Paper = new(595.5f, 842.25f, false, "iso-a4");

    [Fact]
    public async Task PrintAsync_WithoutPdfBytes_Throws()
        => await Assert.ThrowsAsync<ArgumentNullException>(() => AndroidPdfPrint.PrintAsync(null!, "Report", Paper));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task PrintAsync_WithABlankJobName_Throws(string jobName)
        => await Assert.ThrowsAsync<ArgumentException>(() => AndroidPdfPrint.PrintAsync(PdfBytes, jobName, Paper));

    [Fact]
    public async Task PrintAsync_InTheBuildWithoutAndroidPrinting_SaysSo()
        => await Assert.ThrowsAsync<PlatformNotSupportedException>(
            () => AndroidPdfPrint.PrintAsync(PdfBytes, "Report", Paper));
}
