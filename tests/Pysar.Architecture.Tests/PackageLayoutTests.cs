using System.Text.RegularExpressions;
using Xunit;

namespace Pysar.Architecture.Tests;

[Collection(PackCollection.Name)]
public sealed class PackageLayoutTests
{
    private readonly PackFixture _pack;

    public PackageLayoutTests(PackFixture pack) => _pack = pack;

    [Fact]
    public void Pysar_ShipsOneMergedAssembly()
    {
        var entries = _pack.EntriesOf("Pysar");

        Assert.Contains("lib/net10.0/Pysar.dll", entries);

        foreach (var merged in new[] { "Core", "Binding", "Elements", "Export", "Skia" })
            Assert.DoesNotContain($"lib/net10.0/Pysar.{merged}.dll", entries);
    }

    [Fact]
    public void Pysar_ShipsTheWebAssemblyCheckWhereTransitiveConsumersSeeIt()
    {
        // buildTransitive/<PackageId>.targets is auto-imported by consumers that reach Pysar
        // through Pysar.Uno or Pysar.Blazor; build/ would only reach the ones naming it directly,
        // and those are the least likely to be building a browser head.
        Assert.Contains("buildTransitive/Pysar.targets", _pack.EntriesOf("Pysar"));
    }

    [Fact]
    public void Pysar_ShipsTheAssetTranslationWhereTransitiveConsumersSeeIt()
    {
        // Chained from Pysar.targets, which is the only file NuGet auto-imports; shipping one
        // without the other is a package that silently ignores every ReportAsset.
        var entries = _pack.EntriesOf("Pysar");

        Assert.Contains("buildTransitive/Pysar.targets", entries);
        Assert.Contains("buildTransitive/Pysar.Assets.targets", entries);
    }

    [Fact]
    public void Xaml_ShipsLoaderAndGenerator()
    {
        var entries = _pack.EntriesOf("Pysar.Xaml");

        Assert.Contains("lib/net10.0/Pysar.Xaml.dll", entries);
        Assert.Contains("analyzers/dotnet/cs/Pysar.Xaml.SourceGen.dll", entries);
    }

    [Fact]
    public void Xaml_ShipsTheAutoImportedProps()
    {
        // MSBuild auto-imports build/<PackageId>.props. Any other name is silently ignored,
        // and reports would stop reaching the generator with no diagnostic at all.
        Assert.Contains("build/Pysar.Xaml.props", _pack.EntriesOf("Pysar.Xaml"));
    }

    [Fact]
    public void Xaml_ShipsTheAutoImportedTargets()
    {
        // Same naming rule as the props, and the same silence when it is broken: the trimmer roots
        // would simply never be generated, and only a trimmed publish would show it.
        Assert.Contains("build/Pysar.Xaml.targets", _pack.EntriesOf("Pysar.Xaml"));
    }

    [Fact]
    public void Xaml_DoesNotShipTheModelAsAnAssembly()
    {
        Assert.DoesNotContain(
            "lib/net10.0/Pysar.Xaml.Model.dll",
            _pack.EntriesOf("Pysar.Xaml"));
    }

    [Fact]
    public void Xaml_DependsOnPysarAlone()
    {
        var nuspec = _pack.NuspecOf("Pysar.Xaml");

        Assert.Contains("id=\"Pysar\"", nuspec);

        foreach (var gone in new[] { "Core", "Binding", "Elements", "Export", "Skia", "Xaml.Model", "Xaml.SourceGen" })
            Assert.DoesNotContain($"id=\"Pysar.{gone}\"", nuspec);
    }

    [Theory]
    [InlineData("net10.0")]
    // Without this one an Android application falls back to net10.0, whose printing only throws.
    [InlineData("net10.0-android")]
    public void Viewer_ShipsABuildFor(string targetFramework)
    {
        // NuGet appends the platform version to the folder name, as in net10.0-android36.0.
        var folder = new Regex($@"^lib/{Regex.Escape(targetFramework)}[\d.]*/Pysar\.Viewer\.dll$");

        Assert.Contains(_pack.EntriesOf("Pysar.Viewer"), entry => folder.IsMatch(entry));
    }

    [Fact]
    public void EveryPackage_ShipsAReadme()
    {
        foreach (var packageId in new[] { "Pysar", "Pysar.Xaml" })
            Assert.Contains("README.md", _pack.EntriesOf(packageId));
    }

    [Fact]
    public void EveryPackage_ShipsItsOwnReadme()
    {
        // Directory.Build.targets packs the project-local README.md over the repository-root one;
        // the first heading names the package the README actually belongs to.
        Assert.Equal("# Pysar", FirstLine(_pack.ReadTextOf("Pysar", "README.md")));
        Assert.Equal("# Pysar.Xaml", FirstLine(_pack.ReadTextOf("Pysar.Xaml", "README.md")));
    }

    private static string FirstLine(string text) => text.Split('\n', 2)[0].TrimEnd('\r');
}
