using Microsoft.Extensions.DependencyInjection;
using Pysar.Core.Abstractions;
using Pysar.Export;
using Pysar.Skia;

namespace Pysar.Maui;

public static class MauiAppBuilderExtensions
{
    /// <summary>
    ///     Registers Pysar with the application: reports resolve their assets from the application
    ///     package, and <see cref="SkiaReportRenderer"/>, <see cref="IReportExportService"/>,
    ///     <see cref="IReportSharer"/>, and <see cref="IReportPrinter"/> become injectable.
    ///     A font registered with <c>ConfigureFonts</c> is available to a report by that alias or by
    ///     the family name inside the file. Bold and Italic use the registered file of that style.
    ///     <c>AddFont</c> still wins when both name the same family.
    /// </summary>
    /// <example>
    ///     <code>
    ///     builder
    ///         .UseMauiApp&lt;App&gt;()
    ///         .UsePysar(pysar => pysar
    ///             .AddFont("Fonts/Ubuntu-Regular.ttf", "Ubuntu")
    ///             .AddFont("Fonts/Ubuntu-Bold.ttf", "Ubuntu", FontStyle.Bold));
    ///     </code>
    /// </example>
    public static MauiAppBuilder UsePysar(this MauiAppBuilder builder, Action<PysarBuilder>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // The application package's own assets first, then those embedded by referenced report
        // libraries - a packaged asset must win over one a library shipped.
        var package = new FallbackFileSystem(new AppPackageFileSystem(), new EmbeddedAssetFileSystem());
        var platformHandler = new DefaultReportPlatformHandler(package);

        // Rendering reads the handler from this ambient state rather than from DI, so it is installed
        // here - before any report can be built - and not when the renderer is first resolved.
        var installation = PysarInstallation.Create(platformHandler);
        installation.Configure(configure);

        // ConfigureFonts registrations resolve on a miss. AddFont above still wins: the collection is
        // consulted before this fallback.
        MauiFontBridge.Install(
            builder.Services,
            (SkiaFontCollection)installation.PlatformHandler.FontCollection,
            package);

        // The control measures reports with the same renderer, so custom drawers reach the viewer.
        ReportViewRenderer.Instance = installation.Renderer;

        builder.Services.AddSingleton<IReportPlatformHandler>(installation.PlatformHandler);
        builder.Services.AddSingleton(installation.Renderer);
        builder.Services.AddSkiaReportExporters();
        builder.Services.AddReportExportService();
        builder.Services.AddSingleton<IReportSharer, MauiReportSharer>();
        builder.Services.AddSingleton<IReportPrinter, MauiReportPrinter>();

        return builder;
    }
}
