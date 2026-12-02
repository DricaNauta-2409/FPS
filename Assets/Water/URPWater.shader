// Água para URP: ondas Gerstner, refração, cor por profundidade, espuma na borda,
// reflexo do ambiente (skybox/reflection probe) e brilho do sol.
// Requer "Depth Texture" e "Opaque Texture" ligados no URP Asset.
Shader "Custom/URP Water"
{
    Properties
    {
        [Header(Cor)]
        _ShallowColor ("Cor rasa", Color) = (0.25, 0.75, 0.8, 0.35)
        _DeepColor ("Cor funda", Color) = (0.02, 0.15, 0.3, 0.95)
        _DepthMaxDistance ("Distância da cor funda", Float) = 6

        [Header(Ondas  dirX dirZ inclinacao comprimento)]
        _WaveA ("Onda A", Vector) = (1, 0, 0.15, 20)
        _WaveB ("Onda B", Vector) = (0, 1, 0.12, 12)
        _WaveC ("Onda C", Vector) = (1, 1, 0.08, 7)
        _WaveSpeed ("Velocidade das ondas", Float) = 1

        [Header(Detalhe)]
        [Normal] _NormalMap ("Normal map", 2D) = "bump" {}
        _NormalStrength ("Força do normal", Range(0, 2)) = 0.6
        _NormalTiling ("Tiling do normal", Float) = 0.08
        _NormalSpeed ("Velocidade do normal", Float) = 0.03

        [Header(Luz)]
        _Smoothness ("Suavidade", Range(0, 1)) = 0.95
        _ReflectionStrength ("Força do reflexo", Range(0, 1)) = 0.8
        _RefractionStrength ("Força da refração", Range(0, 0.2)) = 0.04

        [Header(Espuma)]
        _FoamColor ("Cor da espuma", Color) = (1, 1, 1, 1)
        _FoamDistance ("Distância da espuma", Float) = 0.6
        _FoamScale ("Escala do ruído da espuma", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float4 _WaveA, _WaveB, _WaveC;
                float _WaveSpeed, _DepthMaxDistance;
                float _NormalStrength, _NormalTiling, _NormalSpeed;
                float _Smoothness, _ReflectionStrength, _RefractionStrength;
                float _FoamDistance, _FoamScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 tangentWS  : TEXCOORD2;
                float3 bitangentWS: TEXCOORD3;
                float4 screenPos  : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
            };

            // Mesma fórmula usada em WaterSurface.cs (para a flutuação bater com o visual)
            float3 Gerstner(float4 wave, float3 p, float t, inout float3 tangent, inout float3 binormal)
            {
                float steep = wave.z;
                float k = 6.28318530718 / max(wave.w, 0.01);
                float c = sqrt(9.8 / k);
                float2 d = normalize(wave.xy + 1e-5);
                float f = k * (dot(d, p.xz) - c * t);
                float a = steep / k;
                float s = sin(f), co = cos(f);

                tangent  += float3(-d.x * d.x * steep * s, d.x * steep * co, -d.x * d.y * steep * s);
                binormal += float3(-d.x * d.y * steep * s, d.y * steep * co, -d.y * d.y * steep * s);
                return float3(d.x * a * co, a * s, d.y * a * co);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 p = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;

                float3 tangent = float3(1, 0, 0);
                float3 binormal = float3(0, 0, 1);
                float3 offset = Gerstner(_WaveA, p, t, tangent, binormal)
                              + Gerstner(_WaveB, p, t, tangent, binormal)
                              + Gerstner(_WaveC, p, t, tangent, binormal);
                p += offset;

                OUT.positionWS = p;
                OUT.positionCS = TransformWorldToHClip(p);
                OUT.normalWS = normalize(cross(binormal, tangent));
                OUT.tangentWS = normalize(tangent);
                OUT.bitangentWS = normalize(binormal);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float t = _Time.y;
                float2 uvW = IN.positionWS.xz * _NormalTiling;

                // Dois normal maps rolando em direções diferentes
                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvW + t * _NormalSpeed * float2(1, 0.3)), _NormalStrength);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvW * 1.7 - t * _NormalSpeed * float2(0.4, 1)), _NormalStrength);
                half3 nTS = normalize(half3(n1.xy + n2.xy, n1.z * n2.z));

                float3x3 tbn = float3x3(IN.tangentWS, IN.bitangentWS, IN.normalWS);
                float3 N = normalize(mul(nTS, tbn));
                if (!isFrontFace) N = -N;
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Profundidade da água atrás deste pixel
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float surfDepth = IN.screenPos.w;
                float2 refrUV = screenUV + nTS.xy * _RefractionStrength;
                float depthDiff = LinearEyeDepth(SampleSceneDepth(refrUV), _ZBufferParams) - surfDepth;
                if (depthDiff < 0) // objeto na frente da água: não distorcer
                {
                    refrUV = screenUV;
                    depthDiff = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams) - surfDepth;
                }
                depthDiff = max(depthDiff, 0);

                // Cor por profundidade + refração
                half4 waterCol = lerp(_ShallowColor, _DeepColor, saturate(depthDiff / _DepthMaxDistance));
                half3 sceneCol = SampleSceneColor(refrUV);
                half3 col = lerp(sceneCol, waterCol.rgb, waterCol.a);

                // Reflexo do ambiente com Fresnel
                half fresnel = pow(1.0 - saturate(dot(N, V)), 5) * 0.95 + 0.05;
                half3 refl = GlossyEnvironmentReflection(reflect(-V, N), 1.0 - _Smoothness, 1.0);
                if (isFrontFace) col = lerp(col, refl, fresnel * _ReflectionStrength);

                // Brilho do sol
                Light light = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 H = normalize(light.direction + V);
                float specPow = exp2(10 * _Smoothness + 1);
                col += pow(saturate(dot(N, H)), specPow) * light.color * light.shadowAttenuation * _Smoothness;
                col *= lerp(0.6, 1.0, light.shadowAttenuation);

                // Espuma na borda (onde a água encosta em objetos/terreno)
                float foamEdge = 1 - saturate(depthDiff / max(_FoamDistance, 0.001));
                float noise = ValueNoise(IN.positionWS.xz * _FoamScale + t * 0.5);
                float foam = step(1 - foamEdge, noise * 0.8 + 0.1) * foamEdge;
                col = lerp(col, _FoamColor.rgb, foam * _FoamColor.a);

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
