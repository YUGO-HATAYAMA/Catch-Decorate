Shader "SweetsKingdom/WhippedCoating"
{
    Properties { _Coverage("Coverage", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Coverage;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION; float3 local:TEXCOORD0; half3 normal:TEXCOORD1; float3 world:TEXCOORD2; };
            Varyings Vert(float3 p:POSITION, float3 n:NORMAL)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p + n * (.014 + .032 * _Coverage));
                o.local = p; o.world = TransformObjectToWorld(p);
                o.normal = TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 p = i.local;
                float wave = sin(4*p.x + 2*p.z) + .55*sin(7*p.z - 5*p.x) + .28*cos(11*p.x + p.z);
                float edge = .5 + .25*sin(2.6*p.y + wave) + .14*wave;
                float mask = _Coverage - clamp(edge, .04, .96);
                clip(mask);
                half3 n = normalize(i.normal);
                Light sun = GetMainLight();
                half lit = saturate(dot(n,sun.direction)*.55+.45);
                half3 color = lerp(half3(.62,.40,.31),half3(1,.965,.84),lit);
                color += .15 * pow(saturate(dot(n,normalize(sun.direction+GetWorldSpaceNormalizeViewDir(i.world)))),16);
                return half4(color * (.82+.18*smoothstep(0,.04,mask)),1);
            }
            ENDHLSL
        }
    }
}
