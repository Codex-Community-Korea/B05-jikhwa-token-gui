Shader "Hidden/Hero/SeasonPalette" {
 Properties { _MainTex ("Base", 2D) = "white" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float _Season, _Grid, _House, _Tree, _WinterArt, _Marks;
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
      // Marks read by LivingField. One or two steps below opaque cannot be seen.
      float alpha=src.a;
      if(_Marks>.5){
        bool water=c.g-c.r>.13 && c.b-c.r>.19 && c.b>c.g-.02;
        bool green=c.g-c.b>.06 && c.g-c.r>-.05;
        alpha=(water?253.0:green?254.0:255.0)/255.0;
      }
      if(_WinterArt>.5)return float4(c,alpha);
      float lum=dot(c,float3(.27,.58,.15));
      float grass=smoothstep(.04,.17,c.g-c.b)*smoothstep(-.075,.02,c.g-c.r);
      float canopy=saturate(grass + smoothstep(.025,.1,c.g-c.r)*smoothstep(-.05,.025,c.g-c.b));
      float leaf=max(canopy,_Tree*smoothstep(.17,.48,lum));
      float3 outcol=c;
      if(_Season<.5){
        float3 lightGreen=float3(lum*.82,lum*1.2,lum*.56);
        outcol=lerp(c,lightGreen,leaf*.81);
      }else if(_Season<1.5){
        outcol=lerp(c,float3(lum*.63,lum*1.06,lum*.66),leaf*.72);
      }else if(_Season<2.5){
        float ochre=smoothstep(.44,.65,lum);
        float3 red=float3(1.60,.60,.36)*lum;
        float3 straw=float3(1.17,.96,.62)*lum;
        outcol=lerp(c,lerp(red,straw,ochre*(1-_Tree)),leaf);
        outcol=lerp(outcol,lum.xxx,.13);
      }else{
        float2 cell=floor(i.uv*_MainTex_TexelSize.zw*_Grid);
        float drift=noise(cell*.034)*.64+noise(cell*.16)*.26+hash(cell)*.10;
        float cold=smoothstep(.13,.69,lum);
        float3 ice=lerp(float3(.33,.47,.60),float3(.94,.97,1),cold);
        float cover=smoothstep(.38,.65,drift+lum*.33)*smoothstep(.22,.55,lum);
        float strength=max(leaf*smoothstep(.12,.47,lum),cover);
        if(_House>.5){
            float roof=smoothstep(.28,.58,i.uv.y)*smoothstep(.2,.48,lum);
            strength=roof*smoothstep(.25,.51,drift+.14*lum);
        }
        outcol=lerp(lerp(c,lum*float3(.74,.88,1.13),.52),ice,strength*.94);
      }
      return float4(saturate(outcol),alpha);
   }
   ENDCG
  }
 }
}
