using UnityEngine;
public sealed partial class GameClock {
    static Texture2D courtyard;
    static Texture2D PlazaStone(){
        const int w=268,h=172;
        var art=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var colors=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float a=x-133.5f,b=(y-85.5f)*1.56f;
            float radius=Mathf.Sqrt(a*a+b*b);
            if(radius>133)continue;
            float turn=Mathf.Atan2(b,a)/(2*Mathf.PI)+.5f;
            int ring=(int)(radius/9);
            float step=Mathf.Repeat(turn*Mathf.Max(10,ring*5)+(ring%2)*.5f,1);
            float t=radius%9;
            int c=radius>131?0x694842:radius>128?0xab7559:radius>126?0xf7da9e:
                radius>117?(Mathf.Repeat(turn*48,1)<.1f?0x624a43:radius>124 || radius<119?0x97654a:0x567577):
                radius>114?0xf7db9e:radius>111?0x9f6e54:
                t<1 || step<.045f?0xbf987a:t<2?0xf9e1b2:((x*17+y*23)%23<2?0xe2bf95:0xeacc9f);
            float n=Mathf.Repeat(turn*8+.5f,1)-.5f;
            float tip=98-102*Mathf.Abs(n);
            if(radius<tip && radius>37)c=radius>tip-3?0xa37354:n>0?0xc39169:0xf6d69d;
            if(radius<40)c=radius>37?0x715252:radius>33?0xf4d38f:0x966d5c;
            colors[y*w+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        }
        art.SetPixels32(colors);art.Apply(false,true);return art;
    }
    // Use the existing Kingdom ground, leaving the east road open.
    void RoadEnds(float left,float top,float sx,float sy){
        var sheet=MapImage("Kingdom");
        void Tile(int x,int y,int w,int h,int u,int v,int tw=0,int th=0){
            var bounds=Rect.MinMaxRect(Mathf.Round(left+x*sx),Mathf.Round(top+y*sy),
                Mathf.Round(left+(x+w)*sx),Mathf.Round(top+(y+h)*sy));
            GUI.DrawTextureWithTexCoords(bounds,sheet,new Rect(u/2840f,1-(v+(th>0?th:h))/2048f,
                (tw>0?tw:w)/2840f,(th>0?th:h)/2048f));
        }
        // Replace obsolete garden obstacles with neighbouring turf or paving.
        void Ground(int x,int y,int w,int h,bool road=false){
            Tile(Mathf.RoundToInt(x*2840/900f),Mathf.RoundToInt(y*2048/649f),
                Mathf.CeilToInt(w*2840/900f),Mathf.CeilToInt(h*2048/649f),
                road?989:1234,road?1000:629);
        }
        foreach(var bed in new[]{
            (322,348,36,10),(459,344,34,12),(46,407,22,11),(82,407,24,11),
            (126,276,26,12),(163,276,28,12),(46,217,25,13),(240,284,24,11),
            (195,115,27,13),(512,254,26,11),(558,254,22,11),(578,125,24,10),
            (724,115,28,12),(697,277,30,12),(701,350,25,10),(688,408,23,12),
            (725,408,25,12),(238,422,28,11),(324,431,27,13),(372,431,26,12),
            (142,534,28,11),(297,581,26,15),(536,575,26,13),(788,574,26,13),
            (239,354,38,24),(56,452,37,25),(560,444,36,23),(805,444,34,22),
            (614,122,30,14),(798,125,33,14),(836,125,31,14),(784,381,30,15),
            (822,381,30,15),(826,574,30,15),(177,531,34,17),(218,178,30,14),
            (254,178,31,14),(462,562,31,16),(501,562,31,16),(260,584,28,14)
        })Ground(bed.Item1,bed.Item2,bed.Item3,bed.Item4);
        Ground(125,433,33,13,true);Ground(163,433,31,13,true);
        Ground(518,102,28,14,true);Ground(558,102,26,14,true);
        Ground(474,343,19,10);
        // Cover the nine painted direction posts with local road, turf and curb tiles.
        void Post(int x,int y,int u,int v){
            Tile(x,y,46,21,u,v);
            Tile(x+16,y+21,12,17,u+16,v+21);
        }
        Post(129,902,1018,1176);
        Post(631,934,629,889);
        // Preserve the rounded edge of the plaza and the grass around the south bend.
        Tile(1350,1101,47,10,1292,1080);
        Tile(1350,1111,47,12,1300,1122);
        Tile(1367,1123,14,16,1334,1128);
        Post(1830,523,1010,1150);
        Tile(2293,536,47,21,2311,571);
        Tile(2309,557,14,17,2334,565);
        Post(183,1313,185,1351);
        Post(1673,1337,1718,1347);
        Tile(783,1761,47,21,772,1736);
        Tile(799,1782,13,17,814,1777);
        Post(1134,1899,1182,1898);
        // West gate. Leave the flag and both watchtowers intact.
        Tile(0,934,55,143,1000,1138);
        Tile(0,1077,28,6,1000,1281);
        Tile(55,934,61,32,1055,1138);
        Tile(116,948,33,20,1116,1152);
        Tile(149,954,25,14,1149,1158);
        Tile(55,966,68,7,1055,1170);
        Tile(55,973,58,8,1055,1177);
        Tile(55,981,51,9,1055,1185);
        Tile(55,990,46,10,1055,1194);
        Tile(55,1000,42,12,1055,1204);
        Tile(55,1012,40,14,1055,1216);
        Tile(55,1026,6,25,1055,1230);
        Tile(55,1051,5,8,1055,1255);
        Tile(67,1038,26,14,1067,1242);
        Tile(72,1052,23,11,1072,1256);
        Tile(81,1063,18,9,1081,1267);
        Tile(92,1072,12,6,1092,1276);
        // Southeast fork. Keep the bend leading to the last house.
        Tile(2734,1556,106,16,1010,1128);
        Tile(2700,1548,34,40,1120,1132);
        Tile(2656,1542,44,53,1076,1126);
        Tile(2637,1544,19,45,1057,1128);
        Tile(2623,1549,14,37,1043,1133);
        Tile(2613,1557,10,27,1033,1141);
        Tile(2604,1566,9,10,1024,1150);
        Tile(2734,1572,106,115,1010,1144);
        Tile(2714,1574,20,106,990,1146);
        Tile(2697,1588,17,88,1022,1158);
        Tile(2680,1592,17,80,1005,1162);
        Tile(2668,1590,12,68,993,1160);
        Tile(2656,1588,12,55,1040,1160);
        Tile(2645,1584,11,45,1029,1156);
        Tile(2634,1578,11,34,1018,1150);
        Tile(2623,1576,11,20,1007,1148);
        // The south arch shares the keep's timber doors.
        Tile(1295,2024,144,24,1002,1160);
        Tile(1315,2013,90,11,1022,1149);
        Tile(1335,1946,59,67,1280,227,62,70);
        if(!courtyard)courtyard=PlazaStone();
        GUI.DrawTexture(new Rect(left+1043*sx,top+832*sy,536*sx,344*sy),courtyard);
    }
}
