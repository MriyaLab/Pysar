using System.Runtime.Versioning;
using Microsoft.Win32;
using Pysar.Viewer.Platform;
using Xunit;

namespace Pysar.Viewer.Tests;

/// <summary>
///     Which shell verb a PDF is handed over with, depending on what its handler registers.
/// </summary>
/// <remarks>
///     Run against a file type registered for the current user and only for the test, so the outcome
///     does not depend on the machine's own PDF handler and nothing is really opened or printed.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class DesktopPdfPrintWindowsTests : IDisposable
{
    private const string UserClasses = @"Software\Classes";

    private readonly string _extension = $".pysar{Guid.NewGuid():N}";
    private readonly string _documentPath;
    private readonly string _invokedVerbPath;

    public DesktopPdfPrintWindowsTests()
    {
        _documentPath = Path.Combine(Path.GetTempPath(), $"document{_extension}");
        _invokedVerbPath = $"{_documentPath}.verb.txt";
    }

    private string HandlerName => $"Pysar.Tests{_extension}";

    [WindowsFact]
    public void OpenPath_HandlerWithoutAPrintVerb_OpensTheFile()
    {
        RegisterHandler("open");

        DesktopPdfPrint.OpenPath(_documentPath);

        Assert.Equal("open", WaitForInvokedVerb());
    }

    [WindowsFact]
    public void OpenPath_HandlerWithAPrintVerb_PrintsTheFile()
    {
        RegisterHandler("open", "print");

        DesktopPdfPrint.OpenPath(_documentPath);

        Assert.Equal("print", WaitForInvokedVerb());
    }

    public void Dispose()
    {
        // The fixture is built on every platform, also for the tests that are skipped there.
        if (!OperatingSystem.IsWindows())
            return;

        Registry.CurrentUser.DeleteSubKeyTree($@"{UserClasses}\{_extension}", throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree($@"{UserClasses}\{HandlerName}", throwOnMissingSubKey: false);
        File.Delete(_documentPath);
        File.Delete(_invokedVerbPath);
    }

    /// <summary>Registers a handler whose every verb only writes its own name to a file.</summary>
    private void RegisterHandler(params string[] verbs)
    {
        File.WriteAllText(_documentPath, "document");

        using var extensionKey = Registry.CurrentUser.CreateSubKey($@"{UserClasses}\{_extension}");
        extensionKey.SetValue(null, HandlerName);

        foreach (var verb in verbs)
        {
            using var commandKey = Registry.CurrentUser.CreateSubKey(
                $@"{UserClasses}\{HandlerName}\shell\{verb}\command");
            commandKey.SetValue(null, $"cmd.exe /d /c echo {verb}> \"{_invokedVerbPath}\"");
        }
    }

    private string WaitForInvokedVerb()
    {
        var invokedVerb = string.Empty;

        SpinWait.SpinUntil(() => TryReadInvokedVerb(out invokedVerb), TimeSpan.FromSeconds(15));

        return invokedVerb;
    }

    private bool TryReadInvokedVerb(out string invokedVerb)
    {
        invokedVerb = string.Empty;

        try
        {
            invokedVerb = File.ReadAllText(_invokedVerbPath).Trim();
        }
        catch (IOException)
        {
            // Not written yet, or still held by the command that is writing it.
        }

        return invokedVerb.Length > 0;
    }
}
