Shader "City Foundry/Map Colors"
{
    Properties
    {
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
        [HideInInspector] _SourceBlend ("Source", Float) = 1
        [HideInInspector] _DestBlend ("Destination", Float) = 0
        [HideInInspector] _Compare ("Compare", Float) = 8
        [HideInInspector] _Operation ("Operation", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZTest [_DepthTest]
            ZWrite [_DepthWrite]
            Blend [_SourceBlend] [_DestBlend]
            // A single stencil bit prevents overlapping silhouettes from stacking.
            Stencil { Ref 32 ReadMask 32 WriteMask 32 Comp [_Compare] Pass [_Operation] }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ FOUNDRY_SHADOW
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; fixed4 color : COLOR; };
            struct Fragment { float4 position : SV_POSITION; fixed4 color : COLOR; float3 world : TEXCOORD0; };
            float _FoundryNight, _FoundryOvercast, _FoundryTime, _FoundryTour;
            float4 _FoundryLight;

            Fragment vert(Vertex v)
            {
                Fragment result;
                float3 p=mul(unity_ObjectToWorld,v.position).xyz;
                result.world=p;
                #if defined(FOUNDRY_SHADOW)
                    p.xz+=_FoundryLight.xy*max(0,p.y-.1);
                    p.y=.165;
                    result.position=mul(UNITY_MATRIX_VP,float4(p,1));
                    result.color=float4(.07,.13,.22,.22*(1-.64*_FoundryNight)*(1-.53*_FoundryOvercast));
                #else
                    result.position=UnityObjectToClipPos(v.position);
                    result.color=v.color;
                    float channel=v.color.a;
                    float autumn=_FoundryLight.z, winter=_FoundryLight.w;
                    if (abs(channel-.45)<.02)
                    {
                        float3 leaves=lerp(float3(.82,.32,.13),float3(.99,.71,.18),.5+.5*sin(p.x*.32+p.z*.11));
                        result.color.rgb=lerp(result.color.rgb,leaves*(.5+v.color.g),autumn*.84);
                    }
                    if (channel>.41 && channel<.59)
                        result.color.rgb=lerp(result.color.rgb,.59+.53*v.color.rgb,winter*.72);
                    if (abs(channel-.25)<.02)
                    {
                        result.color.rgb=lerp(result.color.rgb,float3(.80,.75,.53),autumn*.7);
                        result.color.rgb=lerp(result.color.rgb,float3(.82,.88,.90),winter*.88);
                    }
                    result.color.rgb*=lerp(float3(1,1,1),float3(.78,.84,.92),_FoundryOvercast);
                    result.color.rgb*=lerp(float3(1,1,1),float3(.33,.45,.67),_FoundryNight);
                    float window=1.0-step(.01,channel);
                    result.color.rgb=lerp(result.color.rgb,float3(1,.81,.50),window*_FoundryNight*.91);
                    float lamp=step(.085,channel)*(1.0-step(.135,channel));
                    result.color.rgb=lerp(result.color.rgb,v.color.rgb,lamp);
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                    result.color.rgb=GammaToLinearSpace(result.color.rgb);
                #endif
                return result;
            }
            fixed4 frag(Fragment v) : SV_Target
            {
                #if defined(FOUNDRY_SHADOW)
                    clip(v.world.y-.27);
                    return v.color;
                #else
                    float2 p=v.world.xz;
                    float3 c=v.color.rgb;
                    if (abs(v.color.a-.35)<.02)
                    {
                        float t=_FoundryTime;
                        float ripple=sin(p.y*3.2+p.x*.74+t*1.55+sin(p.x*.78+p.y*.9-t*.53));
                        float sparkle=sin(.9*p.x-.81*p.y+t*1.24)*.5+.5;
                        c+=.021*ripple+.17*smoothstep(.944,1,ripple)*smoothstep(.78,1,sparkle)*(1-.6*_FoundryNight);
                    }
                    if (abs(v.color.a-.25)<.02)
                    {
                        float variation=sin(p.x*.137+sin(p.y*.095))*cos(p.y*.11)+.5*sin(dot(p,float2(.46,.27)));
                        c*=1+.027*variation;
                    }
                    if (_FoundryTour>.5)
                    {
                        float3 diff=v.world-_WorldSpaceCameraPos;
                        float3 d=normalize(diff);
                        float3 horizon=lerp(float3(.93,.91,.79),float3(.11,.17,.27),_FoundryNight);
                        horizon=lerp(horizon,horizon*float3(.76,.81,.9),_FoundryOvercast);
                        if (abs(v.color.a-.65)<.02)
                        {
                            float3 blue=lerp(float3(.28,.63,.87),float3(.028,.05,.13),_FoundryNight);
                            c=lerp(horizon,blue,saturate(d.y*2.4));
                            float clouds=sin(d.x*13+_FoundryTime*.05)+cos(d.z*24+d.y*14)+.45*sin(d.y*94+d.z*51+sin(d.x*54));
                            c=lerp(c,horizon,smoothstep(1.25,2.1,clouds)*.47);
                            float sun=dot(d,normalize(float3(.55,.31,.63)));
                            c=lerp(c,float3(1,.95,.75),smoothstep(.998,.9986,sun));
                            float ridge=.036+.025*sin(11*d.x+19*d.z)+.011*sin(41*d.x-49*d.z)+.003*sin(189*d.x+106*d.z);
                            if (d.y<ridge) c=lerp(horizon,blue,.24*smoothstep(-.039,.042,d.y));
                            float foothills=.014+.015*cos(23*d.z-31*d.x)+.006*sin(78*d.x+84*d.z);
                            if (d.y<foothills) c=lerp(horizon,blue,.37*smoothstep(-.037,.03,d.y));
                            #ifndef UNITY_COLORSPACE_GAMMA
                                c=GammaToLinearSpace(c);
                            #endif
                        }
                        else
                        {
                            #ifndef UNITY_COLORSPACE_GAMMA
                                horizon=GammaToLinearSpace(horizon);
                            #endif
                            c=lerp(c,horizon,smoothstep(24,158,length(diff))*.98);
                        }
                    }
                    return fixed4(c,1);
                #endif
            }
            ENDCG
        }
    }
}
