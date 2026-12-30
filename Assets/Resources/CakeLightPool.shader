Shader "Sweets/CakeLightPool"
{
    Properties
    {
        _Strength ("Strength", Float) = 0
        _Stars ("Stars", Float) = 0
        _Progress ("Progress", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float2 xy : TEXCOORD0; };
            float _Strength, _Stars, _Progress;
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                if (_Stars > .5)
                {
                    float3 center = TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                    center.xy += p.xy * length(mul((float3x3)unity_ObjectToWorld, float3(1,0,0)));
                    o.pos = mul(UNITY_MATRIX_P, float4(center, 1));
                }
                o.xy = p.xy * 2;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                if (_Stars > .5)
                {
                    // Stagger the glints so each rises and fades independently.
                    float2 grid = (i.xy + 1) * 3;
                    float2 cell = floor(grid);
                    float seed = frac(sin(dot(cell, float2(12.9898,78.233))) * 43758.5453);
                    float phase = frac(_Progress * 2.4 + seed);
                    float pulse = sin(phase * 3.141593);
                    float2 offset = float2(.24 * sin(seed * 47), .36 * (phase - .5));
                    float2 q = abs(frac(grid) - .5 - offset);
                    float radius = length(cell + .5 + offset - 3);
                    float ring = smoothstep(.85,1.45,radius) * (1-smoothstep(2.6,3.3,radius));
                    float dist = length(q);
                    float crossDist = dist + 28 * q.x * q.y;
                    float star = 1-smoothstep(.18*pulse,.27*pulse+.012,crossDist);
                    float glow = .48 * (1-smoothstep(0,.26,dist));
                    half3 light = lerp(half3(1,.48,.05),half3(1.8,1.6,1.1),star);
                    return half4(light, saturate(star+glow)*ring*pulse*_Strength);
                }
                float d = length(i.xy);
                float rim = smoothstep(.15,.21,d);
                half3 tint = half3(1,.81,.47) * (1-rim);
                return half4(tint, _Strength * lerp(.23,1,rim) * (1-smoothstep(.64,1,d)));
            }
            ENDHLSL
        }
    }
}
