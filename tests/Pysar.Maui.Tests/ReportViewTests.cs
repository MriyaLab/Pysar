using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Pysar.Elements;
using Pysar.Skia;
using Pysar.Viewer.Zoom;
using Xunit;

namespace Pysar.Maui.Tests;

public class ReportViewTests
{
    public ReportViewTests() => ReportViewRenderer.Instance = new SkiaReportRenderer();

    [Theory]
    [InlineData(ReportZoomMode.Custom, 1200)]
    [InlineData(ReportZoomMode.Custom, 500)]
    [InlineData(ReportZoomMode.FitWidth, 1200)]
    [InlineData(ReportZoomMode.FitWidth, 500)]
    [InlineData(ReportZoomMode.FitPage, 1200)]
    [InlineData(ReportZoomMode.FitPage, 500)]
    public void ResizingTheView_KeepsThePageCentred(ReportZoomMode zoomMode, double newWidth)
    {
        var view = new ReportView { Zoom = 0.4, ZoomMode = zoomMode };
        Arrange(view, width: 800);
        ShowReport(view);

        Arrange(view, newWidth);

        Assert.Equal(newWidth / 2, PageCentre(view), tolerance: 1);
    }

    private static void ShowReport(ReportView view)
    {
        MainThread.BeginInvokeOnMainThread(() => view.Report = ReportBuilder.Create("Resize")
            .WithDetail(detail => detail.AddElement(new Text { Content = "Hello" }))
            .Build());

        MainThread.RunUntil(() => Pages(view).Any(), "the report to load");
    }

    /// <summary>
    ///     Lays the view out the way a platform does: the control gets its size first and its content
    ///     only afterwards, so the control's own <c>SizeChanged</c> still sees the previous viewport.
    /// </summary>
    private static void Arrange(ReportView view, double width)
    {
        var bounds = new Rect(0, 0, width, 600);

        ((IView)view).Measure(bounds.Width, bounds.Height);
        ((IView)view).Arrange(bounds);
        ((ICrossPlatformLayout)view).CrossPlatformArrange(bounds);
    }

    private static double PageCentre(ReportView view)
        => AbsoluteLayout.GetLayoutBounds(Pages(view).First()).Center.X;

    private static IEnumerable<Border> Pages(ReportView view)
    {
        var scroll = (ScrollView)view.Content;

        return ((AbsoluteLayout)scroll.Content).Children.OfType<Border>();
    }
}
