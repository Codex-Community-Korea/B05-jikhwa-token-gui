using UnityEngine;
using System.Collections.Generic;

// Immediate-mode drawing runs hundreds of times a frame. Parse each colour and build each
// text style once; allocating them per call caused steady garbage collection in browsers.
public sealed partial class GameClock {
    static readonly Dictionary<string,Color> inks=new Dictionary<string,Color>();
    static readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
    static Font korean;
    internal static Color Ink(string hex){
        if(inks.TryGetValue(hex,out var color))return color;
        ColorUtility.TryParseHtmlString("#"+hex,out color);
        inks.Add(hex,color);
        return color;
    }
    // Shipped with the game: browsers offer no system fonts, and every platform now matches.
    static void LoadFont(){
        styles.Clear();
        korean=Resources.Load<Font>("Fonts/HeroSansKR");
    }
    internal static GUIStyle TextStyle(int size,TextAnchor anchor=TextAnchor.UpperLeft,bool wrap=false,bool padded=true){
        int key=size*64+(int)anchor*4+(wrap?2:0)+(padded?1:0);
        if(styles.TryGetValue(key,out var style))return style;
        // The bundled face is already bold. Synthetic bold is only for the editor fallback.
        style=new GUIStyle(GUI.skin.label){fontSize=size,alignment=anchor,wordWrap=wrap,
            fontStyle=korean?FontStyle.Normal:FontStyle.Bold};
        if(korean)style.font=korean;
        if(!padded)style.padding=new RectOffset();
        styles.Add(key,style);
        return style;
    }
}
