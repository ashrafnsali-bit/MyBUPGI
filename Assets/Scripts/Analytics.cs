using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Thin bridge to the first-party analytics layer on the WebGL page.
/// All calls are no-ops in the editor or on non-WebGL targets.
/// </summary>
public static class Analytics
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void MyBUPGI_Track(string name, string props);
    [DllImport("__Internal")] private static extern void MyBUPGI_CloseOverlays();
#endif

    public static void Track(string eventName, string propsJson = "")
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { MyBUPGI_Track(eventName, propsJson ?? ""); } catch (System.Exception) { }
#endif
    }

    /// <summary>Closes the browser group/chat drawers when a run starts.</summary>
    public static void CloseBrowserOverlays()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { MyBUPGI_CloseOverlays(); } catch (System.Exception) { }
#endif
    }
}
