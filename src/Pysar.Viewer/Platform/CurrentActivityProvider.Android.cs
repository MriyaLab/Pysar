using Android.App;
using Android.Content;
using Android.Database;
using Android.OS;

namespace Pysar.Viewer.Platform;

/// <summary>Knows the activity the user is looking at, without the application having to pass it in.</summary>
/// <remarks>
///     It provides no content. Android creates every content provider before the first activity, which
///     makes this the only place a library can start listening early enough to see that activity open.
/// </remarks>
[ContentProvider(["${applicationId}.pysar.viewer.activity"], Name = "pysar.viewer.CurrentActivityProvider", Exported = false)]
internal sealed class CurrentActivityProvider : ContentProvider, Application.IActivityLifecycleCallbacks
{
    internal static Activity? CurrentActivity { get; private set; }

    public override bool OnCreate()
    {
        (Context?.ApplicationContext as Application)?.RegisterActivityLifecycleCallbacks(this);
        return true;
    }

    public void OnActivityCreated(Activity activity, Bundle? savedInstanceState) => CurrentActivity = activity;

    public void OnActivityStarted(Activity activity) => CurrentActivity = activity;

    public void OnActivityResumed(Activity activity) => CurrentActivity = activity;

    public void OnActivityPaused(Activity activity)
    {
    }

    public void OnActivityStopped(Activity activity)
    {
    }

    public void OnActivitySaveInstanceState(Activity activity, Bundle outState)
    {
    }

    public void OnActivityDestroyed(Activity activity)
    {
        if (ReferenceEquals(CurrentActivity, activity))
            CurrentActivity = null;
    }

    public override int Delete(global::Android.Net.Uri uri, string? selection, string[]? selectionArgs) => 0;

    public override string? GetType(global::Android.Net.Uri uri) => null;

    public override global::Android.Net.Uri? Insert(global::Android.Net.Uri uri, ContentValues? values) => null;

    public override ICursor? Query(
        global::Android.Net.Uri uri, string[]? projection, string? selection, string[]? selectionArgs, string? sortOrder)
        => null;

    public override int Update(
        global::Android.Net.Uri uri, ContentValues? values, string? selection, string[]? selectionArgs)
        => 0;
}
