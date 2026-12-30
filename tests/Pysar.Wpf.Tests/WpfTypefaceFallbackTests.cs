using System.IO;
using Pysar.Core.Enums;
using Pysar.Skia;
using SkiaSharp;
using Xunit;

namespace Pysar.Wpf.Tests;

/// <summary>
///     Fonts packaged as WPF resources, asked for by the string XAML uses. The Fonts folder holds a
///     regular and a bold Ubuntu - see the csproj.
/// </summary>
[Collection(WpfCollection.Name)]
public class WpfTypefaceFallbackTests(WpfSession session)
{
    private const string PackagedFamily = "./Fonts/#Ubuntu";

    private static WpfTypefaceFallback CreateFallback() => new(WpfSession.AssetAssemblyName);

    [Theory]
    [InlineData(FontStyle.Normal, SKFontStyleWeight.Normal)]
    [InlineData(FontStyle.Bold, SKFontStyleWeight.Bold)]
    public void TryResolve_PackagedFamily_ReturnsTheFaceOfThatStyle(FontStyle style, SKFontStyleWeight expectedWeight)
        => session.Run(() =>
        {
            var typeface = CreateFallback().TryResolve(PackagedFamily, style);

            Assert.Equal(("Ubuntu", (int)expectedWeight), (typeface?.FamilyName, typeface?.FontWeight));
        });

    [Fact]
    public void TryResolve_AbsolutePackUri_ReturnsTheFace()
        => session.Run(() =>
        {
            var family = $"pack://application:,,,/{WpfSession.AssetAssemblyName};component/Fonts/#Ubuntu";

            Assert.Equal("Ubuntu", CreateFallback().TryResolve(family, FontStyle.Normal)?.FamilyName);
        });

    [Fact]
    public void TryResolve_StyleWithoutItsOwnFile_ReturnsNull()
        => session.Run(() => Assert.Null(CreateFallback().TryResolve(PackagedFamily, FontStyle.Italic)));

    [Theory]
    [InlineData("./Fonts/#NoSuchFamily")]
    [InlineData("./NoSuchFolder/#Ubuntu")]
    [InlineData("#")]
    [InlineData("Segoe UI")]
    [InlineData("")]
    public void TryResolve_NotAPackagedFamily_ReturnsNull(string family)
        => session.Run(() => Assert.Null(CreateFallback().TryResolve(family, FontStyle.Normal)));

    [Fact]
    public void TryResolve_FaceInsideACollection_ReturnsThatFace()
        => session.Run(() =>
        {
            var fontsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            var family = $"{new Uri(Path.Combine(fontsFolder, "cambria.ttc"))}#Cambria Math";

            Assert.Equal("Cambria Math", CreateFallback().TryResolve(family, FontStyle.Normal)?.FamilyName);
        });

    // Reports render on worker threads, not on the thread that owns the application.
    [Fact]
    public async Task TryResolve_OffTheUiThread_ReturnsTheFace()
    {
        var typeface = await Task.Run(() => CreateFallback().TryResolve(PackagedFamily, FontStyle.Normal));

        Assert.Equal("Ubuntu", typeface?.FamilyName);
    }

    [Fact]
    public void UsePysar_InstallsTheFallbackOnTheAmbientCollection()
        => session.Run(() =>
        {
            var fonts = Assert.IsType<SkiaFontCollection>(Pysar.Core.ReportPlatformHandler.FontCollection);

            Assert.True(fonts.TryResolveFallback(PackagedFamily, FontStyle.Normal, out _));
        });
}
