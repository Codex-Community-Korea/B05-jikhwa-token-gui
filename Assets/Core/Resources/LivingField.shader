// Moves the painted maps without extra art. SeasonPalette marks leaves and water in the alpha
// channel (254 and 253), so autumn and winter colours do not confuse the wind or the stream.
Shader "Hidden/Hero/LivingField" {
 Properties { _MainTex ("Base", 2D) = "white" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always Blend Off
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float _Life, _Season, _Open, _Hearth;
   float hash(float2 p) {
      float3 a=frac(float3(p.xyx)*.1031);
      a+=dot(a,a.yzx+33.33);
      return frac((a.x+a.y)*a.z);
   }
   float noise(float2 p){
      float2 f=frac(p), a=floor(p);
      f=f*f*(3-2*f);
      return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                  lerp(hash(a+float2(0,1)),hash(a+float2(1,1)),f.x),f.y);
   }
   fixed4 frag(v2f_img i):SV_Target {
      float4 src=tex2D(_MainTex,i.uv);
      float3 c=src.rgb;
      // Ten steps a second and whole dots keep the motion in the pixel style.
      float t=floor(_Life*10)*.1;
      float2 cell=floor(i.uv*_MainTex_TexelSize.zw);
      float code=src.a*255;
      bool water=code>252.5 && code<253.5, leaf=code>253.5 && code<254.5;
      if(leaf){
         float gust=noise(cell*float2(.013,.019)-float2(t*.42,t*.09));
         float wave=sin(t*2.6+cell.x*.09+cell.y*.05+noise(cell*.06)*6.3);
         float step=gust>.36?(wave>.45?1:wave<-.45?-1:0):0;
         float4 near=tex2D(_MainTex,i.uv+float2(step*_MainTex_TexelSize.x,0));
         float code2=near.a*255;
         if(code2>253.5 && code2<254.5)c=near.rgb;
         c*=1+.13*smoothstep(.64,.8,gust);
      }else if(water){
         float flow=_Season>2.5?t*.35:t;
         float n=noise(float2(cell.x*.21+.7*sin(flow*.8+cell.y*.16),cell.y*.46+flow*2.9));
         c+=n>.74?float3(.15,.17,.15):n>.62?float3(.06,.07,.06):n<.2?-.045:0;
         float glint=hash(cell+floor(flow*2.5)*7);
         if(glint>.9965)c=float3(.93,1,1);
      }
      if(_Open>.5){
         float2 p=cell*.0105+float2(-t*.034,t*.011);
         float cloud=noise(p)*.68+noise(p*3.7+4)*.22+noise(p*11)*.1;
         c*=cloud>.6?float3(.80,.82,.89):cloud>.565?float3(.9,.91,.945):1;
      }
      if(_Hearth>.5){
         float hot=smoothstep(.72,.93,c.r)*smoothstep(.16,.42,c.r-c.b);
         float beat=noise(float2(t*5+floor(cell.x/90)*9,floor(cell.y/90)*5));
         c*=1+hot*(beat-.45)*.5;
      }
      return float4(saturate(c),1);
   }
   ENDCG
  }
 }
}
