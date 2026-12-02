Shader "CGVCM/PortalWarp"
{
    Properties
    {
        _MainTex ("Portal View", 2D) = "black" {}
        _Tint ("Tint", Color) = (0.7, 0.85, 1, 1)
        _WarpStrength ("Warp Strength", Range(0, 0.15)) = 0.04
        _WarpSpeed ("Warp Speed", Range(0, 8)) = 2.2
        _BlurSpread ("Blur Spread", Range(0, 0.02)) = 0.006
        _Proximity ("Proximity", Range(0, 1)) = 0
        _Vignette ("Vignette", Range(0, 2)) = 1.1
        _NoiseAmp ("Noise Amp", Range(0, 0.05)) = 0.012
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" }
        LOD 100
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tint;
            float _WarpStrength;
            float _WarpSpeed;
            float _BlurSpread;
            float _Proximity;
            float _Vignette;
            float _NoiseAmp;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 centered = uv - 0.5;
                float dist = length(centered);

                float prox = saturate(_Proximity);
                float warp = (_WarpStrength + prox * 0.08) ;
                float t = _Time.y * _WarpSpeed;

                float wave = sin((uv.y + uv.x) * 18.0 + t) * warp;
                wave += cos((uv.x - uv.y) * 24.0 - t * 1.3) * warp * 0.65;
                wave += (hash21(uv * 40.0 + t) - 0.5) * _NoiseAmp * (0.4 + prox);

                float2 warpedUv = uv + float2(wave, -wave * 0.7);
                warpedUv = lerp(uv, warpedUv, 0.55 + prox * 0.45);

                float blur = _BlurSpread * (0.7 + prox * 1.8);
                float4 col = 0;
                col += tex2D(_MainTex, warpedUv + float2( blur, 0));
                col += tex2D(_MainTex, warpedUv + float2(-blur, 0));
                col += tex2D(_MainTex, warpedUv + float2(0,  blur));
                col += tex2D(_MainTex, warpedUv + float2(0, -blur));
                col += tex2D(_MainTex, warpedUv + float2( blur,  blur) * 0.7);
                col += tex2D(_MainTex, warpedUv + float2(-blur, -blur) * 0.7);
                col *= 1.0 / 6.0;

                float vignette = smoothstep(0.95, 0.15, dist * _Vignette);
                col.rgb *= _Tint.rgb * vignette;
                col.rgb = lerp(col.rgb, col.rgb * float3(0.75, 0.9, 1.15), prox * 0.35);

                return col;
            }
            ENDCG
        }
    }
    FallBack "Unlit/Texture"
}
