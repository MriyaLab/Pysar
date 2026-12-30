using System.Collections.Concurrent;
using Microsoft.Maui.Devices;

namespace Pysar.Maui;

/// <summary>
///     The display the linked <see cref="ReportView"/> reads its density from. MAUI's own
///     <c>DeviceDisplay</c> throws outside a platform; this one is found first because it shares the
///     control's namespace.
/// </summary>
internal static class DeviceDisplay
{
    public static IDeviceDisplay Current { get; } = new FixedDisplay();

    private sealed class FixedDisplay : IDeviceDisplay
    {
        public bool KeepScreenOn { get; set; }

        public DisplayInfo MainDisplayInfo { get; } =
            new(1920, 1080, density: 1, DisplayOrientation.Landscape, DisplayRotation.Rotation0);

        public event EventHandler<DisplayInfoChangedEventArgs> MainDisplayInfoChanged
        {
            add { }
            remove { }
        }
    }
}

/// <summary>
///     The user-interface thread the linked <see cref="ReportView"/> posts to: a queue the test's own
///     thread runs, so the view is only ever touched from one thread, as it is on a device.
/// </summary>
internal static class MainThread
{
    private static readonly BlockingCollection<Action> PostedActions = [];

    public static void BeginInvokeOnMainThread(Action action) => PostedActions.Add(action);

    /// <summary>Runs posted work on the calling thread until <paramref name="condition"/> holds.</summary>
    public static void RunUntil(Func<bool> condition, string expectation)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new PostingContext());

        try
        {
            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                    throw new TimeoutException($"Timed out waiting for {expectation}.");

                if (PostedActions.TryTake(out var action, TimeSpan.FromMilliseconds(50)))
                    action();
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    /// <summary>Brings the continuations of awaited work back to the same queue.</summary>
    private sealed class PostingContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback callback, object? state)
            => BeginInvokeOnMainThread(() => callback(state));
    }
}
