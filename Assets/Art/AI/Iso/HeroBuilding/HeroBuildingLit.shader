// A hero building model (a full 3D mesh, such as a Tripo FBX) in the campaign city. CityMapView.ShowHero turns the
// model into the city's 2:1 view, so world space here is the half-cube shader's view space and the CitySky globals
// light it the same way: albedo x occlusion x (ambient + sun x N.L), sun specular where the specular mask allows, and
// emission scaled by the city's night (_CityEmissionScale). The maps share the model's own UVs; HeroBuildingMaps
// writes the emission, specular and occlusion masks from the albedo and the mesh, and Tripo exports the normal map.
// It writes depth to sort its own faces; the view pushes it behind the city's z, so buildings drawn after it still
// draw over it.
// ponytail: no cast or received shadows, rain, clouds or selection outline; borrow them from HalfCubeSpriteLit if
// hero buildings stay.
Shader "Crookedile/City/Hero Building Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _NormalMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength", Range(0, 2)) = 1
        [NoScaleOffset] _SpecularMap("Specular Mask", 2D) = "black" {}
        _SpecularStrength("Specular Strength", Range(0, 2)) = 0.35
        _SpecularPower("Specular Sharpness", Range(1, 128)) = 24
        [NoScaleOffset] _OcclusionMap("Ambient Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0, 1)) = 1
        [NoScaleOffset] _EmissionMap("Emission Mask", 2D) = "black" {}
        _EmissionColor("Emission Color", Color) = (1, 0.78, 0.38, 1)
        _EmissionStrength("Emission Strength", Range(0, 4)) = 1
        _AmbientStrength("Ambient Strength", Range(0, 2)) = 0.45
        _DiffuseStrength("Sun Strength", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            ZWrite On
            ZTest LEqual
            Cull Back
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            TEXTURE2D(_SpecularMap);
            TEXTURE2D(_OcclusionMap);
            TEXTURE2D(_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _NormalStrength;
                half _SpecularStrength;
                half _SpecularPower;
                half _OcclusionStrength;
                half4 _EmissionColor;
                half _EmissionStrength;
                half _AmbientStrength;
                half _DiffuseStrength;
            CBUFFER_END

            float4 _CityLightDirection; // view space, toward the sun
            float4 _CityLightColor;
            float4 _CityAmbientColor;
            float _CityEmissionScale;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2; // w: bitangent sign
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(
                    TransformObjectToWorldDir(input.tangentOS.xyz),
                    input.tangentOS.w * GetOddNegativeScale()
                );
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // All maps share the albedo's UVs and sampler.
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, input.uv));
                half specularMask = SAMPLE_TEXTURE2D(_SpecularMap, sampler_BaseMap, input.uv).r;
                half occlusionMask = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_BaseMap, input.uv).r;
                half emissionMask = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, input.uv).r;

                half3 normalWS = normalize(input.normalWS);
                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = cross(normalWS, tangentWS) * input.tangentWS.w;
                normalTS = normalize(lerp(half3(0, 0, 1), normalTS, _NormalStrength));
                half3 normal = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);

                half3 toSun = (half3)_CityLightDirection.xyz;
                half3 sunColor = (half3)_CityLightColor.rgb;
                half diffuse = saturate(dot(normal, toSun));
                half occlusion = lerp(1.0h, occlusionMask, _OcclusionStrength);
                half3 color = albedo * occlusion * ((half3)_CityAmbientColor.rgb * _AmbientStrength + sunColor * diffuse * _DiffuseStrength);

                // The camera looks along +z, so the view direction is -z.
                half3 halfDirection = normalize(toSun + half3(0, 0, -1));
                color += pow(saturate(dot(normal, halfDirection)), _SpecularPower) * specularMask * _SpecularStrength * sunColor;
                color += emissionMask * _EmissionColor.rgb * _EmissionStrength * _CityEmissionScale;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
