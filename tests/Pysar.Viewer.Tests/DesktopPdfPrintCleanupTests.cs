using Pysar.Viewer.Platform;
using Xunit;

namespace Pysar.Viewer.Tests;

public sealed class DesktopPdfPrintCleanupTests : IDisposable
{
    private const string PrintedPdfName = "pysar-print-0123456789abcdef.pdf";

    private static readonly TimeSpan JustOverADay = TimeSpan.FromHours(25);
    private static readonly TimeSpan JustUnderADay = TimeSpan.FromHours(23);

    private readonly string _directory = Directory.CreateTempSubdirectory("pysar-cleanup-").FullName;

    [Fact]
    public void DeleteStalePdfs_PrintedPdfOlderThanADay_IsDeleted()
    {
        var path = CreateFile(PrintedPdfName, JustOverADay);

        DesktopPdfPrint.DeleteStalePdfs(_directory);

        Assert.False(File.Exists(path));
    }

    [Fact]
    public void DeleteStalePdfs_PrintedPdfYoungerThanADay_IsKept()
    {
        var path = CreateFile(PrintedPdfName, JustUnderADay);

        DesktopPdfPrint.DeleteStalePdfs(_directory);

        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData("invoice.pdf")]
    [InlineData("pysar-print-notes.txt")]
    [InlineData("my-pysar-print-0123.pdf")]
    public void DeleteStalePdfs_OldFileOfAnotherName_IsKept(string fileName)
    {
        var path = CreateFile(fileName, JustOverADay);

        DesktopPdfPrint.DeleteStalePdfs(_directory);

        Assert.True(File.Exists(path));
    }

    // Only Windows refuses to delete a file that is open elsewhere.
    [WindowsFact]
    public void DeleteStalePdfs_OldPdfStillOpen_DeletesTheOthers()
    {
        var openPath = CreateFile("pysar-print-0-open.pdf", JustOverADay);
        CreateFile("pysar-print-1-closed.pdf", JustOverADay);
        using var reader = new FileStream(openPath, FileMode.Open, FileAccess.Read, FileShare.Read);

        DesktopPdfPrint.DeleteStalePdfs(_directory);

        Assert.Equal([openPath], Directory.GetFiles(_directory));
    }

    [Fact]
    public void DeleteStalePdfs_MissingDirectory_DoesNotThrow()
    {
        var missingDirectory = Path.Combine(_directory, "missing");

        var exception = Record.Exception(() => DesktopPdfPrint.DeleteStalePdfs(missingDirectory));

        Assert.Null(exception);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string CreateFile(string fileName, TimeSpan age)
    {
        var path = Path.Combine(_directory, fileName);
        File.WriteAllText(path, "content");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow - age);

        return path;
    }
}
