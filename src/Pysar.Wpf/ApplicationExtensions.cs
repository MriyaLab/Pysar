using System.Reflection;
using System.Windows;
using Pysar.Skia;

namespace Pysar.Wpf;

/// <summary>
///     Registers Pysar with the application: reports resolve their assets from the application's
///     resources, and the report view renders through a shared <see cref="SkiaReportRenderer"/>.
/// </summary>
/// <example>
///     <code>
///     public partial class App : Application
///     {
///         protected override void OnStartup(StartupEventArgs e)
///         {
///             base.OnStartup(e);
///             this.UsePysar(pysar => pysar
///                 .AddFont("Fonts/Ubuntu-Regular.ttf", "Ubuntu")
///                 .AddFont("Fonts/Ubuntu-Bold.ttf", "Ubuntu", FontStyle.Bold));
///         }
///     }
///     </code>
/// </example>
public static class ApplicationExtensions
{
    /// <summary>
    ///     Registers Pysar with the application.
    /// </summary>
    /// <remarks>
    ///     A font packaged as a WPF <c>Resource</c> needs no <c>AddFont</c>: a report names it the way
    ///     XAML does, <c>./Fonts/#Ubuntu</c>, with the path starting at the assembly's root. Bold and
    ///     Italic need a file of their own. <c>AddFont</c> still wins when both name the same family.
    /// </remarks>
    /// <param name="assemblyName">
    ///     The assembly report assets are packaged under, used to resolve pack URIs and manifest
    ///     resources. Defaults to the entry assembly's name, which is correct for the common case of
    ///     a single application project holding its own assets; pass an explicit name when assets
    ///     live in a different assembly (a shared resources project, for instance).
    /// </param>
    public static Application UsePysar(
        this Application application,
        Action<PysarBuilder>? configure = null,
        string? assemblyName = null)
    {
        ArgumentNullException.ThrowIfNull(application);

        assemblyName ??= Assembly.GetEntryAssembly()?.GetName().Name
            ?? throw new InvalidOperationException(
                "Could not determine the entry assembly's name; pass assemblyName explicitly.");

        var platformHandler = new DefaultReportPlatformHandler(
            new FallbackFileSystem(new WpfAssetFileSystem(assemblyName), new EmbeddedAssetFileSystem()));

        var installation = PysarInstallation.Create(platformHandler);

        // Fonts packaged for WPF resolve on a miss. AddFont in configure still wins: the collection
        // is consulted before this fallback.
        ((SkiaFontCollection)installation.PlatformHandler.FontCollection)
            .SetTypefaceFallback(new WpfTypefaceFallback(assemblyName).TryResolve);

        // The control measures reports with the same renderer, so custom drawers reach the viewer.
        ReportViewRenderer.Instance = installation.Renderer;

        // Pack/manifest asset access does not need a deferred platform-service hook; configure runs
        // synchronously so fonts are registered before the first report is built.
        installation.Configure(configure);

        return application;
    }
}
