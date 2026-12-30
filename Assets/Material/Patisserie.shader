Shader "SweetsKingdom/Patisserie"
{
    Properties { _BaseColor("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Out {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 tint:COLOR;};
            Out Vert(float3 p:POSITION, float3 n:NORMAL, half4 tint:COLOR)
            {
                Out o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.tint=tint;
                return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float3 n=normalize(i.n);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half diffuse=saturate(dot(n,sun.direction)*.72+.28);
                half3 shade=half3(.49,.39,.51)+.14*n.y;
                half3 color=i.tint.rgb*(shade+half3(.57,.56,.44)*diffuse*sun.shadowAttenuation);
                float3 cell=frac(floor(i.world*32)*float3(.1031,.11369,.13787));
                cell+=dot(cell,cell.yzx+19.19);
                float crumb=frac((cell.x+cell.y)*cell.z);
                color*=1+(.5-crumb)*.18*i.tint.a*saturate(1-distance(i.world,_WorldSpaceCameraPos)/32);
                color+=.12*pow(saturate(dot(n,normalize(v+sun.direction))),30)*sun.shadowAttenuation;
                float mist=smoothstep(40,640,distance(i.world,_WorldSpaceCameraPos));
                return half4(lerp(color,half3(.77,.91,1),mist*.65),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
