Shader "Adventurers Guild/Horizon Lab"
{
    Properties { _Marker("Calibration marker", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ LAB_BEND
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Marker;
            CBUFFER_END
            struct Input { float3 pos : POSITION; half4 color : COLOR; };
            struct Output { float4 pos : SV_POSITION; half3 color : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                float3 p = TransformObjectToWorld(v.pos);
                float2 delta = p.xz - _WorldSpaceCameraPos.xz;
                float d2 = dot(delta,delta);
                #if defined(LAB_BEND)
                    p.y -= d2 * (1.0 / 12742000.0);
                #endif
                o.pos = TransformWorldToHClip(p);
                half3 pigment = lerp(v.color.rgb, half3(1,.31,.055), _Marker);
                half haze = (1-exp2(-sqrt(d2)*.000025)) * (1-.8*_Marker);
                o.color = lerp(pigment,half3(.72,.81,.88),haze);
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color = SRGBToLinear(o.color);
                #endif
                return o;
            }
            half4 frag(Output i) : SV_Target { return half4(i.color,1); }
            ENDHLSL
        }
    }
}
