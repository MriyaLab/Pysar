using System.Reflection;
using Pysar.Core.Enums;
using SkiaSharp;

namespace Pysar.Uno;

/// <summary>
///     Finds a font the application already uses in XAML, by the string XAML uses
///     (<c>ms-appx:///Assets/Fonts/Cookie-Regular.ttf#Cookie</c>) or by the family name inside the file.
///     A miss returns null so <c>FontCache</c> can keep its Skia fallback.
/// </summary>
internal sealed class UnoTypefaceFallback(Assembly assetAssembly, UnoAssetFileSystem assets)
{
    private const string PackageScheme = "ms-appx:///";
    private const char FamilySeparator = '#';

    public SKTypeface? TryResolve(string family, FontStyle style)
    {
        if (string.IsNullOrWhiteSpace(family))
            return null;

        return family.StartsWith(PackageScheme, StringComparison.OrdinalIgnoreCase)
            ? ResolvePackageFont(family, style)
            : UnoFontCatalog.TryResolve(assetAssembly, family, style);
    }

    /// <summary>
    ///     The URI names one file, so <see cref="FontStyle.Normal"/> is that file even when its own weight
    ///     is not regular - an icon font often is not. Any other style is that file only if it is the real
    ///     face for it, and otherwise another file of the same family.
    /// </summary>
    private SKTypeface? ResolvePackageFont(string fontUri, FontStyle style)
    {
        if (assets.ReadFile(ToAssetPath(fontUri)) is not { Length: > 0 } fontFile)
            return null;

        // SKTypeface takes ownership of the stream and disposes it with the typeface.
        var typeface = SKTypeface.FromStream(new MemoryStream(fontFile));
        if (typeface is null || style == FontStyle.Normal || UnoFontCatalog.StyleOf(typeface) == style)
            return typeface;

        using (typeface)
            return UnoFontCatalog.TryResolve(assetAssembly, typeface.FamilyName, style);
    }

    /// <summary>
    ///     The family after <c>#</c> is dropped: the file alone decides the font, as it does in Uno. A
    ///     library's URI starts with the library's name, which its own embedded assets do not have.
    /// </summary>
    private string ToAssetPath(string fontUri)
    {
        var path = Uri.UnescapeDataString(fontUri[PackageScheme.Length..].Split(FamilySeparator, 2)[0]);
        var libraryPrefix = assetAssembly.GetName().Name + "/";

        return path.StartsWith(libraryPrefix, StringComparison.OrdinalIgnoreCase)
            ? path[libraryPrefix.Length..]
            : path;
    }
}
