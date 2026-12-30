using System.Reflection;
using Pysar.Core.Enums;
using Xunit;

namespace Pysar.Uno.Tests;

public class UnoTypefaceFallbackTests
{
    private const string RegularFont = "ms-appx:///Assets/Fonts/Ubuntu-Regular.ttf#Ubuntu";
    private const string BoldFont = "ms-appx:///Assets/Fonts/Ubuntu-Bold.ttf#Ubuntu";

    private static readonly Assembly AssetAssembly = typeof(UnoTypefaceFallbackTests).Assembly;

    private readonly UnoAssetFileSystem _assets = new(AssetAssembly);
    private readonly UnoTypefaceFallback _fallback;

    public UnoTypefaceFallbackTests() => _fallback = new UnoTypefaceFallback(AssetAssembly, _assets);

    [Theory]
    [InlineData(RegularFont)]
    [InlineData("ms-appx:///Assets/Fonts/Ubuntu-Regular.ttf")]
    [InlineData("MS-APPX:///Assets/Fonts/Ubuntu%2DRegular.ttf#Ubuntu")]
    [InlineData("ms-appx:///Pysar.Uno.Tests/Assets/Fonts/Ubuntu-Regular.ttf#Ubuntu")]
    public void TryResolve_PackageUri_ReturnsThatFont(string family)
        => Assert.Equal("Ubuntu", _fallback.TryResolve(family, FontStyle.Normal)?.FamilyName);

    [Fact]
    public void TryResolve_PackageUriOfABoldFile_ReturnsItForNormal()
        => Assert.True(_fallback.TryResolve(BoldFont, FontStyle.Normal)?.IsBold);

    [Theory]
    [InlineData(RegularFont)]
    [InlineData(BoldFont)]
    public void TryResolve_Bold_ReturnsTheBoldFileOfTheFamily(string family)
        => Assert.True(_fallback.TryResolve(family, FontStyle.Bold)?.IsBold);

    [Fact]
    public void TryResolve_StyleNoFileHas_ReturnsNull()
        => Assert.Null(_fallback.TryResolve(RegularFont, FontStyle.Italic));

    [Fact]
    public void TryResolve_PackageUriOfAMissingFile_ReturnsNull()
        => Assert.Null(_fallback.TryResolve("ms-appx:///Assets/Fonts/Missing.ttf#Ubuntu", FontStyle.Normal));

    [Fact]
    public void TryResolve_PackageUriOfAFileThatIsNotAFont_ReturnsNull()
    {
        _assets.Preload([new("Fonts/Broken.ttf", [1, 2, 3])]);

        Assert.Null(_fallback.TryResolve("ms-appx:///Assets/Fonts/Broken.ttf#Broken", FontStyle.Normal));
    }

    [Fact]
    public void TryResolve_PackageUriOfAPreloadedFile_ReturnsThatFont()
    {
        _assets.Preload([new("Fonts/Preloaded.ttf", _assets.ReadFile("Fonts/Ubuntu-Regular.ttf")!)]);

        Assert.Equal(
            "Ubuntu",
            _fallback.TryResolve("ms-appx:///Assets/Fonts/Preloaded.ttf#Ubuntu", FontStyle.Normal)?.FamilyName);
    }

    [Fact]
    public void TryResolve_FamilyName_StillReturnsTheEmbeddedFont()
        => Assert.Equal("Ubuntu", _fallback.TryResolve("Ubuntu", FontStyle.Normal)?.FamilyName);
}
