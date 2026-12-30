using Xunit;

namespace Pysar.Viewer.Tests;

/// <summary>A test of the Windows shell, reported as skipped everywhere else.</summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "Needs the Windows shell.";
    }
}
