Shader "Adventurers Guild/Steppe Wind"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 positionCS : SV_POSITION;
                half3 tint : TEXCOORD0;
                half fog : TEXCOORD1;
            };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                float3 p = TransformObjectToWorld(v.positionOS);
                float3 root = TransformObjectToWorld(float3(0,0,0));
                float h = max(0, v.positionOS.y);
                float wave = sin(dot(root.xz,float2(.35,.15)) - _Time.y * 1.9)
                           + .32 * sin(dot(p.xz,float2(1.6,.45)) - _Time.y * 3.2);
                p.xz += float2(.115,.035) * h*h * (.48 + wave);
                // Sink the blades into the matching ground tint before terrain detail culling.
                float fade = smoothstep(48, 85, distance(_WorldSpaceCameraPos.xyz, root));
                p.y -= fade * (max(0,p.y-root.y) + .18);
                o.positionCS = TransformWorldToHClip(p);
                half3 pigment = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment = SRGBToLinear(pigment);
                #endif
                Light sun = GetMainLight();
                half3 light = SampleSH(half3(0,1,0)) + sun.color * saturate(.2h + .65h * sun.direction.y);
                o.tint = pigment * clamp(light,.35h,1.35h);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Output i) : SV_Target { return half4(MixFog(i.tint,i.fog),1); }
            ENDHLSL
        }
    }
}
