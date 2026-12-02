Shader "CGVCM/PortalClear"
{
    Properties { _MainTex("Destination",2D)="black"{} }
    SubShader
    {
        Tags {"Queue"="Geometry+10" "RenderType"="Opaque"}
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            fixed4 frag(v2f i):SV_Target{return tex2D(_MainTex,i.uv);}
            ENDCG
        }
    }
}
