#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// The touch buttons belong to the web page, so the game asks the page whether they cover the corner.
public static class HeroPad {
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern float HeroPadInset();
    // Unusable part of the right edge as a share of the width, or -1 without touch buttons.
    public static float RightInset=>HeroPadInset();
    [DllImport("__Internal")] static extern float HeroPadTextEnd();
    [DllImport("__Internal")] static extern void HeroPadTalk(int on);
#else
    public static float RightInset=>-1;
    static float HeroPadTextEnd()=>-1;
    static void HeroPadTalk(int on){}
#endif
    public static bool Shown=>RightInset>=0;
    static bool talking;
    // While someone speaks only the two buttons that answer stay on the screen.
    public static void Talk(bool on){
        if(on==talking)return;
        talking=on;HeroPadTalk(on?1:0);
    }
    // Rightmost place for text beside those buttons, in the 960 x 600 frame.
    public static float TextEnd {
        get {
            float share=HeroPadTextEnd();
            var v=GameClock.ScreenRect;
            return share<0?float.MaxValue:v.x+share*v.width-14;
        }
    }
}
