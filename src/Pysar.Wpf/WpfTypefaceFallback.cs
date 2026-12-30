using System.IO;
using System.Windows;
using System.Windows.Media;
using SkiaSharp;
using FontStyle = Pysar.Core.Enums.FontStyle;
using WpfFontStyle = System.Windows.FontStyle;

namespace Pysar.Wpf;

/// <summary>
///     Turns a WPF font reference (<c>./Fonts/#Ubuntu</c>) into an <see cref="SKTypeface"/>. A miss
///     returns null so <c>FontCache</c> can keep its Skia fallback.
/// </summary>
/// <param name="assemblyName">The assembly a relative reference starts from.</param>
internal sealed class WpfTypefaceFallback(string assemblyName)
{
    private const char FamilySeparator = '#';

    private readonly Uri _assetRoot = new($"pack://application:,,,/{assemblyName};component/", UriKind.Absolute);

    internal SKTypeface? TryResolve(string family, FontStyle style)
    {
        // A bare name is an installed font, which Skia already finds on its own.
        if (string.IsNullOrWhiteSpace(family) || !family.Contains(FamilySeparator))
            return null;

        var (wpfStyle, weight) = Map(style);
        var typeface = new Typeface(new FontFamily(_assetRoot, family), wpfStyle, weight, FontStretches.Normal);

        // WPF draws a missing bold or italic by distorting another face. The file behind it is still
        // that other face, so using it would silently lose the style.
        if (!typeface.TryGetGlyphTypeface(out var glyphTypeface)
            || glyphTypeface.StyleSimulations != StyleSimulations.None)
            return null;

        using var stream = glyphTypeface.GetFontStream();

        // SKTypeface takes ownership of the copy and disposes it with the typeface.
        var fontFile = new MemoryStream();
        stream.CopyTo(fontFile);
        fontFile.Position = 0;

        return SKTypeface.FromStream(fontFile, FaceIndex(glyphTypeface.FontUri));
    }

    /// <summary>WPF names a face inside a font collection (.ttc) by its index in the URI fragment.</summary>
    private static int FaceIndex(Uri fontUri)
        => int.TryParse(fontUri.Fragment.TrimStart(FamilySeparator), out var index) ? index : 0;

    private static (WpfFontStyle Style, FontWeight Weight) Map(FontStyle style) => style switch
    {
        FontStyle.Bold => (FontStyles.Normal, FontWeights.Bold),
        FontStyle.Italic => (FontStyles.Italic, FontWeights.Normal),
        FontStyle.BoldItalic => (FontStyles.Italic, FontWeights.Bold),
        _ => (FontStyles.Normal, FontWeights.Normal)
    };
}
