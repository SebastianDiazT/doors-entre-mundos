Shader "CGVCM/RegionalSky"
{
    Properties
    {
        _Horizon("Horizonte",Color)=(.43,.53,.56,1)
        _Zenith("Cenit",Color)=(.16,.32,.49,1)
        _Daylight("Luz diurna",Range(0,1))=1
    }
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f{float4 pos:SV_POSITION;float3 direction:TEXCOORD0;};
            fixed4 _Horizon,_Zenith;float _Daylight;
            v2f vert(float4 vertex:POSITION){v2f o;o.pos=UnityObjectToClipPos(vertex);o.direction=vertex.xyz;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float3 d=normalize(i.direction);float elevation=saturate(d.y);
                // Match Unity's linear fog uniform so terrain and sky share the same horizon.
                fixed3 color=lerp(unity_FogColor.rgb,_Zenith.rgb,pow(elevation,.45));
                float2 p=d.xz/(abs(d.y)+.24);
                float cloud=sin(p.x*.7+p.y*.3+_Time.y*.012)*sin(p.y*1.4-p.x*.4-_Time.y*.009);
                cloud=smoothstep(.25,.85,cloud)*smoothstep(0,.16,elevation)*.12*_Daylight;
                color+=cloud;return fixed4(color,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
