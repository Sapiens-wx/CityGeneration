Shader "Custom/Building"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        scale("Scale", Float) = 1
        scale_coef("Scale Coef", Float) = 1
        amp("Amp", Float) = 1
        amp_coef("Amp Coef", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            // 👇 URP 光照 & 阴影关键开关
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 positionWS  : TEXCOORD2;
            };

            // =====perlin noise=====
            // hash函数（伪随机）
            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // 平滑函数（fade curve）
            float3 fade(float3 t)
            {
                return t * t * t * (t * (t * 6 - 15) + 10);
            }

            // 梯度函数
            float grad(float hash, float3 p)
            {
                float h = hash * 16.0;
                float3 grad = float3(
                    frac(h) * 2.0 - 1.0,
                    frac(h * 1.3) * 2.0 - 1.0,
                    frac(h * 1.7) * 2.0 - 1.0
                );
                return dot(normalize(grad), p);
            }

            // 主函数：3D Perlin Noise
            float perlin3D(float3 p)
            {
                float3 pi = floor(p);   // 整数格点
                float3 pf = frac(p);    // 局部坐标

                float3 w = fade(pf);

                // 8个角
                float n000 = grad(hash(pi + float3(0,0,0)), pf - float3(0,0,0));
                float n100 = grad(hash(pi + float3(1,0,0)), pf - float3(1,0,0));
                float n010 = grad(hash(pi + float3(0,1,0)), pf - float3(0,1,0));
                float n110 = grad(hash(pi + float3(1,1,0)), pf - float3(1,1,0));

                float n001 = grad(hash(pi + float3(0,0,1)), pf - float3(0,0,1));
                float n101 = grad(hash(pi + float3(1,0,1)), pf - float3(1,0,1));
                float n011 = grad(hash(pi + float3(0,1,1)), pf - float3(0,1,1));
                float n111 = grad(hash(pi + float3(1,1,1)), pf - float3(1,1,1));

                // 三线性插值
                float nx00 = lerp(n000, n100, w.x);
                float nx10 = lerp(n010, n110, w.x);
                float nx01 = lerp(n001, n101, w.x);
                float nx11 = lerp(n011, n111, w.x);

                float nxy0 = lerp(nx00, nx10, w.y);
                float nxy1 = lerp(nx01, nx11, w.y);

                return lerp(nxy0, nxy1, w.z); // [-1,1]
            }
            // ======================

            float scale, scale_coef, amp_coef, amp;

            float layerd_noise(float3 co){
                float amp=1;
                float cur_scale=scale;
                float res=0;
                for(int i=0;i<4;++i){
                    res+=perlin3D(co*cur_scale)*amp;
                    amp*=amp_coef;
                    cur_scale*=scale_coef;
                }
                return res;
            }

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float4 _BaseMap_ST;
            float4 _Color;

            Varyings vert (Attributes v)
            {
                Varyings o;

                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionHCS = TransformWorldToHClip(o.positionWS);

                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);

                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 normal = normalize(i.normalWS);

                // 👇 获取主光（包含阴影信息）
                Light light = GetMainLight();

                float NdotL = max(0.05, dot(normal, light.direction));

                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Color.rgb;
                albedo+=(perlin3D(i.positionWS*scale)-.5)*2*amp;

                // 👇 shadow 已经包含在 light.shadowAttenuation 里
                float3 diffuse = albedo * light.color * NdotL * light.shadowAttenuation;

                return float4(diffuse, 1);
            }

            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            // 阴影关键字
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes v)
            {
                Varyings o;

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);

                // 👇 关键：应用 shadow bias（防止阴影 acne）
                o.positionHCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, normalWS, 0)
                );

                return o;
            }

            half4 ShadowPassFragment(Varyings i) : SV_Target
            {
                return 0;
            }

            ENDHLSL
        }
    }
}