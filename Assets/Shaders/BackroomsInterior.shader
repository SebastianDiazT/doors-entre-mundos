Shader "CGVCM/BackroomsInterior"
{
    Properties
    {
        _Color("Tint", Color)=(1,1,1,1)
        _MainTex("Surface",2D)="white"{}
        _BumpMap("Normal",2D)="bump"{}
        _BumpScale("Normal strength",Float)=1
        _EmissionColor("Local emission",Color)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        // No skylight, ambient probes, or baked illumination: only local lights and the flashlight.
        #pragma surface surf Lambert fullforwardshadows noambient
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap;
        fixed4 _Color,_EmissionColor;
        half _BumpScale;
        struct Input {float2 uv_MainTex;float2 uv_BumpMap;};
        void surf(Input IN,inout SurfaceOutput o)
        {
            o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
            half3 normal=UnpackNormal(tex2D(_BumpMap,IN.uv_BumpMap));normal.xy*=_BumpScale;o.Normal=normalize(normal);
            o.Emission=_EmissionColor.rgb;o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
