Shader "Hidden/FastForwardHero/WorldLabPixelEdges"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _DotSize;
            float _Cell;

            float PixelLuminance(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            float4 Fragment(v2f_img input) : SV_Target
            {
                if (_Cell > 1.0) {
                    float2 stepUV = abs(_MainTex_TexelSize.xy) * _DotSize;
                    input.uv = (floor(input.uv / stepUV) + 0.5) * stepUV;
                }
                float2 horizontal = float2(_DotSize * _MainTex_TexelSize.x, 0);
                float2 vertical = float2(0, _DotSize * _MainTex_TexelSize.y);
                float4 center = tex2D(_MainTex, input.uv);
                float neighborLuminance = 0.25 * (
                    PixelLuminance(tex2D(_MainTex, input.uv - horizontal).rgb) +
                    PixelLuminance(tex2D(_MainTex, input.uv + horizontal).rgb) +
                    PixelLuminance(tex2D(_MainTex, input.uv - vertical).rgb) +
                    PixelLuminance(tex2D(_MainTex, input.uv + vertical).rgb));
                float contrast = clamp((PixelLuminance(center.rgb) - neighborLuminance) * 0.26, -0.045, 0.025);
                return float4(saturate(center.rgb + contrast), center.a);
            }
            ENDCG
        }
    }
}
