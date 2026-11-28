Shader "City Foundry/Map Colors"
{
    Properties
    {
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZTest [_DepthTest]
            ZWrite [_DepthWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; fixed4 color : COLOR; };
            struct Fragment { float4 position : SV_POSITION; fixed4 color : COLOR; };

            Fragment vert(Vertex v)
            {
                Fragment result;
                result.position = UnityObjectToClipPos(v.position);
                result.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                result.color.rgb = GammaToLinearSpace(result.color.rgb);
                #endif
                return result;
            }
            fixed4 frag(Fragment v) : SV_Target { return v.color; }
            ENDCG
        }
    }
}
