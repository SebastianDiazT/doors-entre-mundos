Shader "CGVCM/PortalWindow"
{
    Properties { _MainTex("Destination",2D)="black"{} }
    SubShader
    {
        Tags {"Queue"="Geometry+10" "RenderType"="Opaque"}
        Cull Back ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f {float4 position:SV_POSITION;float4 screen:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.position);return o;}
            fixed4 frag(v2f i):SV_Target{return tex2Dproj(_MainTex,UNITY_PROJ_COORD(i.screen));}
            ENDCG
        }
    }
}
