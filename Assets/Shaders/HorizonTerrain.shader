Shader "CGVCM/HorizonTerrain"
{
    Properties { _Color("Color",Color)=(1,1,1,1) }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        CGPROGRAM
        #pragma surface surf Lambert
        struct Input { float4 color:COLOR; };
        fixed4 _Color;
        void surf(Input i,inout SurfaceOutput o){o.Albedo=_Color.rgb*i.color.rgb;o.Alpha=1;}
        ENDCG
    }
    Fallback "Diffuse"
}
