// A hero building model (a full 3D mesh, such as a Tripo FBX) in the campaign city. CityMapView.ShowHero turns the
// model into the city's 2:1 view, so world space here is the half-cube shader's view space and the CitySky globals
// light it the same way: albedo x (ambient + sun x N.L). It writes depth to sort its own faces; the view pushes it
// behind the city's z, so buildings drawn after it still draw over it.
// ponytail: no shadows, rain, clouds or window glow yet; borrow them from HalfCubeSpriteLit if hero buildings stay.
Shader "Crookedile/City/Hero Building Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _AmbientStrength;
                half _DiffuseStrength;
            CBUFFER_END

            float4 _CityLightDirection; // view space, toward the sun
            float4 _CityLightColor;
            float4 _CityAmbientColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half diffuse = saturate(dot(normalize(input.normalWS), (half3)_CityLightDirection.xyz));
                half3 light = (half3)_CityAmbientColor.rgb * _AmbientStrength + (half3)_CityLightColor.rgb * diffuse * _DiffuseStrength;
                return half4(albedo * light, 1);
            }
            ENDHLSL
        }
    }
}
