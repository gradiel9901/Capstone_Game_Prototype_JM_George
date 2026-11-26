Shader "Custom/SoloLevelingShadow"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ShadowCoreColor ("Shadow Core Color", Color) = (0.03, 0.015, 0.08, 1)
        _ShadowSmokeColor ("Shadow Smoke Color", Color) = (0.36, 0.10, 0.78, 1)
        _RimColorPrimary ("Rim Color Primary (Violet)", Color) = (0.64, 0.24, 1.0, 1)
        _RimColorSecondary ("Rim Color Secondary (Monarch Blue)", Color) = (0.16, 0.68, 1.0, 1)
        _OutlineThickness ("Outline Thickness (Pixels)", Range(0.5, 4.0)) = 1.65
        _GlowIntensity ("Glow Intensity", Range(1.0, 5.0)) = 2.4
        _SmokeSpeed ("Smoke Rise Speed", Range(0.5, 8.0)) = 3.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SoloLevelingShadow2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadowCoreColor;
                half4 _ShadowSmokeColor;
                half4 _RimColorPrimary;
                half4 _RimColorSecondary;
                float _OutlineThickness;
                float _GlowIntensity;
                float _SmokeSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float alpha = tex.a * IN.color.a;

                float2 stepUV = _MainTex_TexelSize.xy * _OutlineThickness;
                float aUp = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(0, stepUV.y)).a;
                float aDn = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - float2(0, stepUV.y)).a;
                float aLt = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - float2(stepUV.x, 0)).a;
                float aRt = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(stepUV.x, 0)).a;

                float neighborMin = min(min(aUp, aDn), min(aLt, aRt));
                float neighborMax = max(max(aUp, aDn), max(aLt, aRt));

                // Inner edge highlight (where sprite meets transparent border)
                float innerRim = saturate((alpha - neighborMin) * 2.2) * step(0.08, alpha);
                // Soft outer aura halo around silhouette
                float outerAura = saturate(neighborMax - alpha) * 0.88;

                // Swirling upward solo-leveling shadow flame bands
                float t = _Time.y * _SmokeSpeed;
                float wave1 = sin(IN.uv.x * 26.0 + t * 0.9 + cos(IN.uv.y * 18.0 - t));
                float wave2 = cos(IN.uv.y * 32.0 - t * 1.45 + IN.uv.x * 12.0);
                float smokeFactor = saturate((wave1 * 0.5 + wave2 * 0.5) * 0.5 + 0.5);
                smokeFactor = pow(smokeFactor, 2.2);

                // Preserve bright eye/detail sparks faintly as glowing cyan-violet veins
                float origLum = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                float veinGlow = smoothstep(0.62, 0.95, origLum) * alpha;

                half3 mixRim = lerp(_RimColorPrimary.rgb, _RimColorSecondary.rgb, saturate(sin(IN.uv.y * 14.0 - t * 1.2) * 0.5 + 0.5));
                half3 interior = lerp(_ShadowCoreColor.rgb, _ShadowSmokeColor.rgb, smokeFactor * 0.55);
                interior += mixRim * (innerRim * _GlowIntensity * 0.72 + veinGlow * 0.95);

                half3 auraCol = mixRim * _GlowIntensity * 0.85;
                half3 finalRGB = lerp(auraCol, interior, step(0.08, alpha));
                float finalAlpha = saturate(max(alpha, outerAura * 0.85)) * IN.color.a;

                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "SoloLevelingShadowFallback"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadowCoreColor;
                half4 _ShadowSmokeColor;
                half4 _RimColorPrimary;
                half4 _RimColorSecondary;
                float _OutlineThickness;
                float _GlowIntensity;
                float _SmokeSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float alpha = tex.a * IN.color.a;
                float2 stepUV = _MainTex_TexelSize.xy * _OutlineThickness;
                float aUp = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(0, stepUV.y)).a;
                float aDn = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - float2(0, stepUV.y)).a;
                float aLt = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv - float2(stepUV.x, 0)).a;
                float aRt = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(stepUV.x, 0)).a;
                float neighborMin = min(min(aUp, aDn), min(aLt, aRt));
                float neighborMax = max(max(aUp, aDn), max(aLt, aRt));
                float innerRim = saturate((alpha - neighborMin) * 2.2) * step(0.08, alpha);
                float outerAura = saturate(neighborMax - alpha) * 0.88;
                float t = _Time.y * _SmokeSpeed;
                float wave = saturate((sin(IN.uv.x * 26.0 + t * 0.9) + cos(IN.uv.y * 30.0 - t * 1.4)) * 0.25 + 0.5);
                half3 mixRim = lerp(_RimColorPrimary.rgb, _RimColorSecondary.rgb, 0.45);
                half3 interior = lerp(_ShadowCoreColor.rgb, _ShadowSmokeColor.rgb, wave * 0.55) + mixRim * (innerRim * _GlowIntensity * 0.72);
                half3 finalRGB = lerp(mixRim * _GlowIntensity * 0.85, interior, step(0.08, alpha));
                float finalAlpha = saturate(max(alpha, outerAura * 0.85)) * IN.color.a;
                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
}
