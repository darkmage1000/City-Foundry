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

            float _FoundryNight;
            float _FoundryOvercast;
            Fragment vert(Vertex v)
            {
                Fragment result;
                result.position = UnityObjectToClipPos(v.position);
                result.color = v.color;
                result.color.rgb *= lerp(float3(1,1,1),float3(.78,.84,.92),_FoundryOvercast);
                result.color.rgb *= lerp(float3(1,1,1),float3(.40,.52,.72),_FoundryNight);
                float window = 1.0 - step(.01, v.color.a);
                result.color.rgb = lerp(result.color.rgb, float3(.97,.78,.47), window * _FoundryNight * .86);
                // Crossing lamps use low, nonzero alpha on this opaque mesh to retain their red light at night.
                float lamp = step(.085, v.color.a) * (1.0 - step(.135, v.color.a));
                result.color.rgb = lerp(result.color.rgb, v.color.rgb, lamp);
                result.color.a = 1;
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
