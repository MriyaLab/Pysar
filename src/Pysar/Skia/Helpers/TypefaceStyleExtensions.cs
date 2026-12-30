using Pysar.Core.Enums;
using SkiaSharp;

namespace Pysar.Skia.Helpers;

internal static class TypefaceStyleExtensions
{
    /// <summary>
    ///     The report style a font file is the real face for. A weight below bold, SemiBold included,
    ///     counts as <see cref="FontStyle.Normal"/> or <see cref="FontStyle.Italic"/>.
    /// </summary>
    internal static FontStyle ToReportFontStyle(this SKTypeface typeface)
    {
        var isBold = typeface.FontWeight >= (int)SKFontStyleWeight.Bold;
        var isItalic = typeface.FontSlant is SKFontStyleSlant.Italic or SKFontStyleSlant.Oblique;

        return (isBold, isItalic) switch
        {
            (true, true) => FontStyle.BoldItalic,
            (true, false) => FontStyle.Bold,
            (false, true) => FontStyle.Italic,
            _ => FontStyle.Normal
        };
    }
}
