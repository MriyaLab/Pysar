using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Pysar.Export;

namespace Pysar.Viewer.Platform;

/// <summary>
///     Shows the iOS print sheet for a PDF through <c>UIPrintInteractionController</c>. Reached through
///     the Objective-C runtime, so no iOS target framework is required.
/// </summary>
public static class IosPdfPrint
{
    private const string ObjCLib = "/usr/lib/libobjc.dylib";

    /// <summary>UIPrintInfoOrientationLandscape; portrait is the default.</summary>
    private const nint LandscapeOrientation = 1;

    /// <summary>
    ///     Shows the print sheet. Must be called on the UI thread. Returns once the sheet is up, not
    ///     when the reader closes it, and <see langword="false"/> when this device cannot print.
    /// </summary>
    [SupportedOSPlatform("ios")]
    public static bool TryShowPrintSheet(byte[] pdfBytes, string jobName, PrintPaper paper)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);
        ArgumentException.ThrowIfNullOrEmpty(jobName);

        var controllerClass = objc_getClass("UIPrintInteractionController");
        if (controllerClass == IntPtr.Zero || SendForBool(controllerClass, Selector("isPrintingAvailable")) == 0)
            return false;

        var controller = Send(controllerClass, Selector("sharedPrintController"));
        if (controller == IntPtr.Zero)
            return false;

        var printInfo = Send(objc_getClass("UIPrintInfo"), Selector("printInfo"));
        SendVoid(printInfo, Selector("setJobName:"), CreateString(jobName));
        if (paper.IsLandscape)
            SendVoid(printInfo, Selector("setOrientation:"), LandscapeOrientation);

        SendVoid(controller, Selector("setPrintInfo:"), printInfo);
        SendVoid(controller, Selector("setPrintingItem:"), CreateData(pdfBytes));

        return SendForBool(
            controller, Selector("presentAnimated:completionHandler:"), animated: 1, completionHandler: IntPtr.Zero) != 0;
    }

    private static IntPtr CreateString(string text)
    {
        var utf8 = Marshal.StringToCoTaskMemUTF8(text);
        try
        {
            return Send(objc_getClass("NSString"), Selector("stringWithUTF8String:"), utf8);
        }
        finally
        {
            Marshal.FreeCoTaskMem(utf8);
        }
    }

    private static IntPtr CreateData(byte[] bytes)
        => Send(objc_getClass("NSData"), Selector("dataWithBytes:length:"), bytes, (nuint)bytes.Length);

    private static IntPtr Selector(string name) => sel_registerName(name);

    [DllImport(ObjCLib)]
    private static extern IntPtr objc_getClass(string name);

    [DllImport(ObjCLib)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern IntPtr Send(IntPtr receiver, IntPtr selector);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern IntPtr Send(IntPtr receiver, IntPtr selector, byte[] bytes, nuint length);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern void SendVoid(IntPtr receiver, IntPtr selector, IntPtr argument);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern byte SendForBool(IntPtr receiver, IntPtr selector);

    [DllImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static extern byte SendForBool(
        IntPtr receiver, IntPtr selector, byte animated, IntPtr completionHandler);
}
