using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Phones open the system share sheet. Everything else copies the text.
public static class HeroShare {
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void HeroShareText(string text);
    public static void Send(string text)=>HeroShareText(text);
#else
    public static void Send(string text)=>GUIUtility.systemCopyBuffer=text;
#endif
}
