using System.Reflection;
using Pysar.Core.Abstractions;
using Pysar.Core.Enums;
using Pysar.Skia.Helpers;
using SkiaSharp;

namespace Pysar.Maui;

/// <summary>
///     Font files captured from MAUI's <c>ConfigureFonts</c> registrations.
///     MAUI registers one file per alias, so an alias at <see cref="FontStyle.Normal"/> is that file,
///     and any other style is looked up among the registered files of the same family. A style no file
///     was registered for is a miss rather than a fake bold.
/// </summary>
internal sealed class MauiFontCatalog
{
    private readonly Dictionary<string, MauiFontRegistration> _fonts = new(StringComparer.Ordinal);
    private readonly Dictionary<MauiFontRegistration, MauiFontFace?> _faces = [];
    private readonly object _gate = new();

    public void Register(string filename, string? alias, Assembly? assembly)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filename);

        var registration = new MauiFontRegistration(filename, assembly);
        lock (_gate)
        {
            _fonts[filename] = registration;
            if (!string.IsNullOrWhiteSpace(alias))
                _fonts[alias] = registration;
        }
    }

    public SKTypeface? TryResolve(string family, FontStyle style, ISyncFileSystem package)
    {
        ArgumentNullException.ThrowIfNull(package);

        if (string.IsNullOrWhiteSpace(family))
            return null;

        MauiFontRegistration? registration;
        lock (_gate)
        {
            if (!_fonts.TryGetValue(family, out registration))
                registration = FindInFamily(family, style, package);
            else if (style != FontStyle.Normal)
                registration = FindInFamily(FaceOf(registration, package)?.FamilyName, style, package);
        }

        return registration is null ? null : Load(registration, package);
    }

    /// <summary>
    ///     Some platforms report SemiBold and Light under the plain family name, so of several files
    ///     that fit the style, the one nearest to its usual weight is the one meant.
    /// </summary>
    private MauiFontRegistration? FindInFamily(string? familyName, FontStyle style, ISyncFileSystem package)
    {
        var usualWeight = style is FontStyle.Bold or FontStyle.BoldItalic
            ? (int)SKFontStyleWeight.Bold
            : (int)SKFontStyleWeight.Normal;

        return _fonts.Values
            .Distinct()
            .Select(registration => (Registration: registration, Face: FaceOf(registration, package)))
            .Where(candidate => candidate.Face is not null
                && candidate.Face.Style == style
                && string.Equals(candidate.Face.FamilyName, familyName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(candidate => Math.Abs(candidate.Face!.Weight - usualWeight))
            .Select(candidate => candidate.Registration)
            .FirstOrDefault();
    }

    /// <summary>Remembered because every family a report misses is compared with every file.</summary>
    private MauiFontFace? FaceOf(MauiFontRegistration registration, ISyncFileSystem package)
    {
        if (_faces.TryGetValue(registration, out var known))
            return known;

        using var typeface = Load(registration, package);
        var face = typeface is null
            ? null
            : new MauiFontFace(typeface.FamilyName, typeface.ToReportFontStyle(), typeface.FontWeight);

        _faces[registration] = face;
        return face;
    }

    private static SKTypeface? Load(MauiFontRegistration registration, ISyncFileSystem package)
        => Read(registration, package) is { Length: > 0 } bytes
            ? SKTypeface.FromStream(new MemoryStream(bytes))
            : null;

    private static byte[]? Read(MauiFontRegistration registration, ISyncFileSystem package)
    {
        if (registration.Assembly is null)
            return package.ReadFile(registration.Filename);

        return ReadEmbedded(registration.Assembly, registration.Filename);
    }

    private static byte[]? ReadEmbedded(Assembly assembly, string filename)
    {
        var suffix = "." + filename;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
            return null;

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return null;

        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private sealed record MauiFontRegistration(string Filename, Assembly? Assembly);

    private sealed record MauiFontFace(string FamilyName, FontStyle Style, int Weight);
}
