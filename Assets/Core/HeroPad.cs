#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// The touch buttons belong to the web page, so the game asks the page whether they cover the corner.
public static class HeroPad {
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern float HeroPadInset();
    // Unusable part of the right edge as a share of the width, or -1 without touch buttons.
    public static float RightInset=>HeroPadInset();
#else
    public static float RightInset=>-1;
#endif
    public static bool Shown=>RightInset>=0;
}
