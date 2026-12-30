using Pysar.Core.Enums;
using Pysar.Maui;
using SkiaSharp;
using Xunit;

namespace Pysar.Maui.Tests;

public class MauiFontCatalogTests
{
    private const string FontFile = "Fonts/Ubuntu-Regular.ttf";
    private const string BoldFontFile = "Fonts/Ubuntu-Bold.ttf";

    [Fact]
    public void TryResolve_AliasAndNormal_ReturnsThePackagedFace()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register(FontFile, "OpenSansRegular", assembly: null);

        var typeface = catalog.TryResolve("OpenSansRegular", FontStyle.Normal, new AppPackageFileSystem());

        Assert.NotNull(typeface);
        Assert.Equal("Ubuntu", typeface.FamilyName);
    }

    [Fact]
    public void TryResolve_BoldAgainstASingleAlias_ReturnsNull()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register(FontFile, "OpenSansRegular", assembly: null);

        Assert.Null(catalog.TryResolve("OpenSansRegular", FontStyle.Bold, new AppPackageFileSystem()));
    }

    [Theory]
    [InlineData("UbuntuRegular", FontStyle.Bold, SKFontStyleWeight.Bold)]
    [InlineData("UbuntuBold", FontStyle.Bold, SKFontStyleWeight.Bold)]
    [InlineData("UbuntuBold", FontStyle.Normal, SKFontStyleWeight.Bold)]
    [InlineData("Ubuntu", FontStyle.Normal, SKFontStyleWeight.Normal)]
    [InlineData("Ubuntu", FontStyle.Bold, SKFontStyleWeight.Bold)]
    public void TryResolve_AliasOrFamilyName_ReturnsTheRegisteredFace(
        string family, FontStyle style, SKFontStyleWeight expectedWeight)
    {
        var catalog = CreateUbuntuCatalog();

        var typeface = catalog.TryResolve(family, style, new AppPackageFileSystem());

        Assert.Equal(("Ubuntu", (int)expectedWeight), (typeface?.FamilyName, typeface?.FontWeight));
    }

    [Theory]
    [InlineData("UbuntuRegular")]
    [InlineData("Ubuntu")]
    public void TryResolve_StyleNoFileIsRegisteredFor_ReturnsNull(string family)
    {
        var catalog = CreateUbuntuCatalog();

        Assert.Null(catalog.TryResolve(family, FontStyle.Italic, new AppPackageFileSystem()));
    }

    [Fact]
    public void TryResolve_FileRegisteredAfterAMiss_IsFound()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register(FontFile, "UbuntuRegular", assembly: null);
        catalog.TryResolve("UbuntuRegular", FontStyle.Bold, new AppPackageFileSystem());

        catalog.Register(BoldFontFile, "UbuntuBold", assembly: null);

        Assert.NotNull(catalog.TryResolve("UbuntuRegular", FontStyle.Bold, new AppPackageFileSystem()));
    }

    [Fact]
    public void TryResolve_UnknownAlias_ReturnsNull()
    {
        var catalog = new MauiFontCatalog();

        Assert.Null(catalog.TryResolve("NoSuchAlias", FontStyle.Normal, new AppPackageFileSystem()));
    }

    [Fact]
    public void TryResolve_MissingPackageFile_ReturnsNull()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register("Fonts/NoSuchFont.ttf", "Missing", assembly: null);

        Assert.Null(catalog.TryResolve("Missing", FontStyle.Normal, new AppPackageFileSystem()));
    }

    [Fact]
    public void TryResolve_EmbeddedRegistration_ReadsTheAssemblyResource()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register("Ubuntu-Regular.ttf", "EmbeddedUbuntu", typeof(MauiFontCatalogTests).Assembly);

        var typeface = catalog.TryResolve("EmbeddedUbuntu", FontStyle.Normal, new AppPackageFileSystem());

        Assert.NotNull(typeface);
        Assert.Equal("Ubuntu", typeface.FamilyName);
    }

    private static MauiFontCatalog CreateUbuntuCatalog()
    {
        var catalog = new MauiFontCatalog();
        catalog.Register(BoldFontFile, "UbuntuBold", assembly: null);
        catalog.Register(FontFile, "UbuntuRegular", assembly: null);

        return catalog;
    }
}
