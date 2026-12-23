Shader "OmniZenith/DaySky"
{
    Properties
    {
        _Zenith ("Zenith colour", Color) = (0.16, 0.36, 0.78, 1)
        _Horizon ("Horizon colour", Color) = (0.62, 0.78, 0.96, 1)
        _DuskColor ("Sunrise / sunset colour", Color) = (1.0, 0.52, 0.22, 1)
        _SunGlowColor ("Sun glow colour", Color) = (1.0, 0.93, 0.75, 1)
        _Alpha ("Sky opacity (0 = night, 1 = day)", Range(0, 1)) = 0
        _Dusk ("Sunrise / sunset amount", Range(0, 1)) = 0
        _SunDir ("Sun direction", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Background+1" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Front

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith;
                float4 _Horizon;
                float4 _DuskColor;
                float4 _SunGlowColor;
                float _Alpha;
                float _Dusk;
                float4 _SunDir;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 s = normalize(_SunDir.xyz);

                // gradient: pale at the horizon, deep blue at the zenith
                float h = saturate(d.y);
                float g = pow(1.0 - h, 2.2);
                float3 col = lerp(_Zenith.rgb, _Horizon.rgb, g);

                float cosS = saturate(dot(d, s));

                // warm band around the Sun at sunrise / sunset, strongest near the horizon
                float dusk = pow(cosS, 3.0) * _Dusk * (0.35 + 0.65 * g);
                col = lerp(col, _DuskColor.rgb, saturate(dusk));

                // glow around the Sun
                float glow = pow(cosS, 24.0) * 0.55 + pow(cosS, 220.0) * 0.9;
                col += _SunGlowColor.rgb * glow;

                // below the horizon the scene keeps its dark ground
                float up = smoothstep(-0.03, 0.03, d.y);
                return half4(col, _Alpha * up);
            }
            ENDHLSL
        }
    }
}
