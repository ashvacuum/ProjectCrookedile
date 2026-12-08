// Lights the half-cube city (city-generator.md §6): one light (sun or moon) set as globals by CitySky, and height-aware shadows that
// step toward the sun across the per-cell height texture CityMapView publishes. URP's 2D lights do not touch it.
Shader "Crookedile/2D/Half Cube Lit"
{
    Properties
    {
        _MainTex("Face Atlas", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _SpecularMap("Specular Mask", 2D) = "black" {}
        _OcclusionMap("Ambient Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0, 1)) = 1
        _EmissionMap("Emission Mask", 2D) = "black" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
        _RoofBaseColor("Roof Fill", Color) = (0.34, 0.45, 0.43, 1)
        _WallBaseColor("Wall Fill", Color) = (0.76, 0.69, 0.56, 1)
        _EmissionColor("Emission Color", Color) = (1, 0.78, 0.38, 1)
        _EmissionStrength("Emission Strength", Range(0, 4)) = 1
        _AmbientStrength("Ambient Strength", Range(0, 2)) = 0.45
        _DiffuseStrength("Sun Strength", Range(0, 2)) = 0.8
        _SpecularStrength("Specular Strength", Range(0, 2)) = 0.35
        _SpecularPower("Specular Sharpness", Range(1, 128)) = 24
        _FaceSpecularScale("Face Specular Scale (Roof, Left, Right)", Vector) = (0.7, 0.08, 0.2, 0)
        _SpecularEdgeOnly("Specular Edge Only", Range(0, 1)) = 1
        _EdgeHighlightColor("Edge Highlight Color", Color) = (1, 0.82, 0.58, 1)
        _EdgeHighlightStrength("Edge Highlight Strength", Range(0, 2)) = 0.5
        _EdgeHighlightWidth("Edge Highlight Width", Range(0.005, 0.1)) = 0.025
        _SelectionOutlinePixels("Selection Outline Width (px)", Range(1, 8)) = 3
        _SelectionPulseSpeed("Selection Outline Pulse Speed", Range(0, 10)) = 2.5
        _WaterShore("Water Shore", Color) = (0.42, 0.66, 0.60, 1)
        _WaterMid("Water Middle", Color) = (0.28, 0.52, 0.54, 1)
        _WaterDeep("Water Deep", Color) = (0.18, 0.36, 0.44, 1)
        _WaterMidCells("Water Middle Band From (cells)", Range(0.5, 16)) = 1.5
        _WaterDeepCells("Water Deep Band From (cells)", Range(1, 32)) = 5
        _WaterBandWobble("Water Band Wobble (cells)", Range(0, 3)) = 0.6
        _WaterMottle("Water Mottle", Range(0, 0.3)) = 0.05
        _WaterInk("Water Ink", Color) = (0.15, 0.18, 0.20, 1)
        _WaterInkPixels("Water Ink Width (px)", Range(0, 8)) = 2
        _WaterFoamColor("Water Foam", Color) = (0.93, 0.89, 0.77, 1)
        _WaterFoamCells("Water Foam Width (cells)", Range(0, 0.3)) = 0.12
        _WaterFoamBreath("Water Foam Swell", Range(0, 1)) = 0.3
        _WaterStrokeDensity("Water Stroke Density", Range(0, 1)) = 0.15
        _WaterStrokeSpacing("Water Stroke Spacing (cells)", Range(1, 10)) = 3
        _WaterStrokeLength("Water Stroke Length (cells)", Range(0.1, 2)) = 0.4
        _WaterStrokePixels("Water Stroke Weight (px)", Range(0.5, 6)) = 1.5
        _WaterStrokeShore("Water Strokes From (cells)", Range(0, 16)) = 2
        _WaterSpeed("Water Speed", Range(0, 1)) = 0.15
        _WaterNightGlow("Water Night Glow", Range(0, 1)) = 0.3
        [HideInInspector][NoScaleOffset] _WaterShoreMap("Water Shore Distance", 2D) = "black" {}
        [HideInInspector] _WaterShoreSize("Water Shore Map Size", Vector) = (1, 1, 0, 0)
        [PerRendererData] _SelectionColor("Selection Outline (rgb, a = strength)", Color) = (1, 0.8, 0.35, 0)
        [PerRendererData] _RoofAtlasRect("Roof Atlas Rect", Vector) = (0, 0.5, 0.5, 0.5)
        [PerRendererData] _LeftAtlasRect("Left Atlas Rect", Vector) = (0.5, 0.5, 0.5, 0.5)
        [PerRendererData] _RightAtlasRect("Right Atlas Rect", Vector) = (0, 0, 0.5, 0.5)
        [PerRendererData] _UpperAtlasRect("Upper Floor Atlas Rect (stacked facades)", Vector) = (0, 0, 0.5, 0.5)
        _FacadeTileWidth("Stacked Facade: Tiles per Atlas Repeat", Range(0.25, 4)) = 1
        _FacadeBays("Stacked Facade: Window Bays per Repeat", Range(1, 8)) = 4
        _LitWindowChance("Stacked Facade: Lit Window Chance", Range(0, 1)) = 0.55
        _GlassReflection("Glass Reflection", Range(0, 1)) = 0
        _GlassThreshold("Glass: Specular Mask From", Range(0, 1)) = 0.77
        _GlassStreaks("Glass Streaks", Range(0, 1)) = 0.35
        _GlassCloudReach("Glass Cloud Reach (cells)", Range(0, 16)) = 4
        [PerRendererData] _AtlasQuarterTurns("Atlas Quarter Turns", Float) = 0
        [PerRendererData] _AtlasFlipX("Atlas Flip X", Float) = 0
        [PerRendererData] _AtlasFlipY("Atlas Flip Y", Float) = 0
        [PerRendererData] _NormalStrength("Normal Strength", Range(0, 2)) = 1
        [PerRendererData] _NormalFlipX("Normal Flip X", Float) = 1
        [PerRendererData] _NormalFlipY("Normal Flip Y", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment
            #pragma multi_compile_instancing

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_SpecularMap);
            SAMPLER(sampler_SpecularMap);
            TEXTURE2D(_OcclusionMap);
            SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_WaterShoreMap);
            SAMPLER(sampler_WaterShoreMap);

            // Globals from CitySky and CityMapView; never material properties, so no material can override them.
            TEXTURE2D(_CityHeightMap);       // per cell: building wall height in screen units, texel (row, column)
            float4 _CityLightDirection;        // view space, toward the sun
            float4 _CityLightDirectionGrid;    // (row, column, up) in cell units, toward the sun
            float4 _CityLightColor;
            float4 _CityAmbientColor;
            float _CityEmissionScale;
            float4 _CityShadow;              // strength, step (cells), reach (cells), bias (cells)
            float4 _CityGrid;                // half width, half height, screen height per cell of 3D height
            float4 _CityMapOrigin;           // world position of cell (0, 0)
            float4 _CityHeightMapSize;       // rows, columns, tallest building (cells); rows 0 = no map, no shadows
            float4 _CityClouds;              // coverage (0 = none), softness, density, size (cells)
            float4 _CityCloudWind;           // xy = drift in cells per second along (row, column)
            float4 _CityCloudLight;          // city light bounced off cloud undersides, rgb
            TEXTURE2D(_CityGlowMap);         // window light over the grid, texel x = row; filtered
            SAMPLER(sampler_CityGlowMap);
            float4 _CityGlow;                // height fade (cells), enabled (0 = no glow map)
            float4 _CityRain;                // wetness (0 = dry), darkening, sky reflection, puddle coverage
            float4 _CityRainSurface;         // puddle size (cells), glow smear strength, glow smear length (cells)
            float4 _CityRainSeed;            // xy = puddle noise offset from the run seed, in noise cells

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 faceData : TEXCOORD1; // face id (0 roof or ground, 1 left wall, 2 right wall), height
                // Baked atlas lookup for meshes that hold many cells (CityMapView's ground chunks): atlas uv, quarter
                // turns, and w = 2. A mesh without this channel reads (0, 0, 0, 1) on some APIs (D3D), so baked means
                // w above 1.5, and such meshes use the per-renderer atlas rects instead. w = 3 is water. w = 4 is a
                // stacked facade wall (HalfCubeBuilding): x = wall length in tiles, y = storeys, z = window light seed.
                float4 atlasData : TEXCOORD2;
                // Which of the face's uv edges lie on the building's outline: (uv.x = 0, uv.x = 1, uv.y = 0, uv.y = 1),
                // 2 = outlined. Set by HalfCubeBuilding; a mesh without it reads (0, 0, 0, 1) on D3D, so the test is
                // above 1.5 and such meshes never outline.
                float4 outlineEdges : TEXCOORD3;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float faceId : TEXCOORD1;
                float3 gridPosition : TEXCOORD2; // row, column, height in cells
                half3 normalWS : TEXCOORD3;
                half3 tangentWS : TEXCOORD4;
                half3 bitangentWS : TEXCOORD5;
                float4 atlasData : TEXCOORD6;
                float4 outlineEdges : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RoofBaseColor;
                half4 _WallBaseColor;
                half4 _EmissionColor;
                half _EmissionStrength;
                half _AmbientStrength;
                half _DiffuseStrength;
                half _SpecularStrength;
                half _SpecularPower;
                half4 _FaceSpecularScale;
                half _SpecularEdgeOnly;
                half4 _EdgeHighlightColor;
                half _EdgeHighlightStrength;
                half _EdgeHighlightWidth;
                half _OcclusionStrength;
                half _SelectionOutlinePixels;
                half _SelectionPulseSpeed;
                half4 _WaterShore;
                half4 _WaterMid;
                half4 _WaterDeep;
                half _WaterMidCells;
                half _WaterDeepCells;
                half _WaterBandWobble;
                half _WaterMottle;
                half4 _WaterInk;
                half _WaterInkPixels;
                half4 _WaterFoamColor;
                half _WaterFoamCells;
                half _WaterFoamBreath;
                half _WaterStrokeDensity;
                half _WaterStrokeSpacing;
                half _WaterStrokeLength;
                half _WaterStrokePixels;
                half _WaterStrokeShore;
                half _WaterSpeed;
                half _WaterNightGlow;
                float4 _WaterShoreSize;
                half _FacadeTileWidth;
                half _FacadeBays;
                half _LitWindowChance;
                half _GlassReflection;
                half _GlassThreshold;
                half _GlassStreaks;
                half _GlassCloudReach;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(PerInstance)
                UNITY_DEFINE_INSTANCED_PROP(float4, _RoofAtlasRect)
                UNITY_DEFINE_INSTANCED_PROP(float4, _LeftAtlasRect)
                UNITY_DEFINE_INSTANCED_PROP(float4, _RightAtlasRect)
                UNITY_DEFINE_INSTANCED_PROP(float4, _UpperAtlasRect)
                UNITY_DEFINE_INSTANCED_PROP(float, _AtlasQuarterTurns)
                UNITY_DEFINE_INSTANCED_PROP(float, _AtlasFlipX)
                UNITY_DEFINE_INSTANCED_PROP(float, _AtlasFlipY)
                UNITY_DEFINE_INSTANCED_PROP(float, _NormalStrength)
                UNITY_DEFINE_INSTANCED_PROP(float, _NormalFlipX)
                UNITY_DEFINE_INSTANCED_PROP(float, _NormalFlipY)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SelectionColor)
            UNITY_INSTANCING_BUFFER_END(PerInstance)

            float2 TransformAtlasUV(float2 uv, float quarterTurns, float flipX, float flipY)
            {
                if (quarterTurns > 0.5 && quarterTurns < 1.5)
                {
                    uv = float2(uv.y, 1.0 - uv.x);
                }
                else if (quarterTurns > 1.5 && quarterTurns < 2.5)
                {
                    uv = 1.0 - uv;
                }
                else if (quarterTurns > 2.5)
                {
                    uv = float2(1.0 - uv.y, uv.x);
                }

                if (flipX > 0.5)
                {
                    uv.x = 1.0 - uv.x;
                }

                if (flipY > 0.5)
                {
                    uv.y = 1.0 - uv.y;
                }

                return uv;
            }

            half3 TransformAtlasNormal(half3 normalTS, float quarterTurns, float flipX, float flipY)
            {
                normalTS.x *= flipX > 0.5 ? -1.0h : 1.0h;
                normalTS.y *= flipY > 0.5 ? -1.0h : 1.0h;

                if (quarterTurns > 0.5 && quarterTurns < 1.5)
                {
                    normalTS.xy = half2(-normalTS.y, normalTS.x);
                }
                else if (quarterTurns > 1.5 && quarterTurns < 2.5)
                {
                    normalTS.xy = -normalTS.xy;
                }
                else if (quarterTurns > 2.5)
                {
                    normalTS.xy = half2(normalTS.y, -normalTS.x);
                }

                return normalTS;
            }

            // Mesh UVs stay local so each renderer can select atlas cells independently.
            float2 GetAtlasUV(float2 uv, half faceId)
            {
                float4 rect = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _RoofAtlasRect);
                if (faceId > 0.5h && faceId < 1.5h)
                {
                    rect = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _LeftAtlasRect);
                }
                else if (faceId > 1.5h)
                {
                    rect = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _RightAtlasRect);
                }

                float quarterTurns = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasQuarterTurns);
                float flipX = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasFlipX);
                float flipY = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasFlipY);
                return rect.xy + TransformAtlasUV(uv, quarterTurns, flipX, flipY) * rect.zw;
            }

            // A stacked facade wall: the face's uv splits into storeys up and repeats along, the bottom storey on the
            // wall's own (ground floor) cell and every storey above on the upper-floor cell. Returns the atlas uv and,
            // in cellScale, how much atlas uv one unit of face uv spans, for mip gradients across the repeats.
            float2 StackedAtlasUV(float2 uv, half faceId, float4 atlasData, out float2 cellIndex, out float2 cellUv, out float2 cellScale)
            {
                float repeats = max(1.0, round(atlasData.x / max((float)_FacadeTileWidth, 0.05)));
                float storeys = max(1.0, round(atlasData.y));
                float2 cell = uv * float2(repeats, storeys);
                cellIndex = min(floor(cell), float2(repeats, storeys) - 1.0);
                cellUv = cell - cellIndex;
                float4 rect = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _UpperAtlasRect);
                if (cellIndex.y < 0.5)
                {
                    rect = faceId < 1.5h
                        ? UNITY_ACCESS_INSTANCED_PROP(PerInstance, _LeftAtlasRect)
                        : UNITY_ACCESS_INSTANCED_PROP(PerInstance, _RightAtlasRect);
                }

                cellScale = float2(repeats, storeys) * rect.zw;
                return rect.xy + cellUv * rect.zw;
            }

            // 0 to 1, fixed per window bay: which bay along the wall (_FacadeBays per repeat), which storey, which wall.
            float BayRoll(float2 cellIndex, float2 cellUv, half faceId, float seed)
            {
                float bays = max(1.0, round((float)_FacadeBays));
                float bay = cellIndex.x * bays + min(floor(cellUv.x * bays), bays - 1.0);
                float2 lattice = float2(bay + faceId * 131.0 + seed * 0.731, cellIndex.y + seed * 0.317);
                return frac(sin(dot(lattice, float2(12.9898, 78.233))) * 43758.5453);
            }

            // 1 or 0 per window bay above the ground floor: a seeded share of bays is lit, each at its own brightness.
            // The lobby (bottom storey) always is.
            half WindowLit(float2 cellIndex, float2 cellUv, half faceId, float seed)
            {
                if (cellIndex.y < 0.5)
                {
                    return 1.0h;
                }

                float roll = BayRoll(cellIndex, cellUv, faceId, seed);
                return roll < _LitWindowChance ? (half)lerp(0.65, 1.0, frac(roll * 61.3)) : 0.0h;
            }

            // A point drawn `height` screen units above the ground at world xy stands on exactly one grid cell.
            float3 WorldToGrid(float3 positionWS, float height)
            {
                float2 local = positionWS.xy - _CityMapOrigin.xy - float2(0.0, height);
                float alongWidth = local.x / max(_CityGrid.x, 1e-5);
                float alongHeight = local.y / max(_CityGrid.y, 1e-5);
                return float3((alongWidth + alongHeight) * 0.5, (alongWidth - alongHeight) * 0.5, height / max(_CityGrid.z, 1e-5));
            }

            // The surface's outward normal in (row, column, up): roof and ground up, left wall -row, right wall +column.
            float3 GridNormal(half faceId)
            {
                return faceId < 0.5h ? float3(0, 0, 1) : faceId < 1.5h ? float3(-1, 0, 0) : float3(0, 1, 0);
            }

            // 1 in sunlight, 1 - strength in shadow. Steps from the surface toward the sun; any cell taller than the ray
            // at that point blocks it. Without a map (rows 0) nothing is shadowed.
            // ponytail: one sample per step gives cell-sharp edges; jitter a few samples if they read as stair-stepped.
            half SunVisibility(float3 gridPosition, half faceId)
            {
                float3 toSun = _CityLightDirectionGrid.xyz;
                if (toSun.z <= 0.0)
                {
                    return 0.0h;
                }

                if (_CityHeightMapSize.x < 1.0)
                {
                    return 1.0h;
                }

                float3 origin = gridPosition + GridNormal(faceId) * _CityShadow.w;
                float stepCells = max(_CityShadow.y, 0.02);
                int steps = (int)min(512.0, _CityShadow.z / stepCells);
                [loop]
                for (int index = 1; index <= steps; index++)
                {
                    float3 probe = origin + toSun * (index * stepCells);
                    if (probe.z > _CityHeightMapSize.z)
                    {
                        break;
                    }

                    int2 cell = int2(round(probe.xy));
                    if (cell.x < 0 || cell.y < 0 || cell.x >= (int)_CityHeightMapSize.x || cell.y >= (int)_CityHeightMapSize.y)
                    {
                        break;
                    }

                    float blocker = LOAD_TEXTURE2D(_CityHeightMap, cell).r / max(_CityGrid.z, 1e-5);
                    if (blocker > probe.z)
                    {
                        return 1.0h - (half)_CityShadow.x;
                    }
                }

                return 1.0h;
            }

            float2 CloudGradient(float2 lattice)
            {
                lattice = float2(dot(lattice, float2(127.1, 311.7)), dot(lattice, float2(269.5, 183.3)));
                return frac(sin(lattice) * 43758.5453) * 2.0 - 1.0;
            }

            // Perlin-style gradient noise, roughly -0.7 to 0.7.
            float CloudNoise(float2 position)
            {
                float2 lattice = floor(position);
                float2 local = frac(position);
                float2 blend = local * local * (3.0 - 2.0 * local);
                float bottom = lerp(dot(CloudGradient(lattice), local), dot(CloudGradient(lattice + float2(1, 0)), local - float2(1, 0)), blend.x);
                float top = lerp(dot(CloudGradient(lattice + float2(0, 1)), local - float2(0, 1)), dot(CloudGradient(lattice + 1.0), local - 1.0), blend.x);
                return lerp(bottom, top, blend.y);
            }

            // 0 in clear sky, 1 under thick cloud, at a grid position. The second layer is smaller and slower, so shapes
            // change as they drift instead of sliding as one sheet.
            float CloudCover(float2 position)
            {
                float2 drift = _CityCloudWind.xy * _Time.y;
                float size = max(_CityClouds.w, 0.5);
                float noise = CloudNoise((position - drift) / size) * 0.65 + CloudNoise((position - drift * 0.6) / (size * 0.45) + 17.3) * 0.35;
                float density = saturate(noise * 0.75 + 0.5);
                float threshold = 1.0 - _CityClouds.x;
                return smoothstep(threshold - _CityClouds.y * 0.5, threshold + _CityClouds.y * 0.5 + 1e-4, density);
            }

            // 1 in clear sky, down to 1 - density under thick cloud. Nothing cloud-shaped is drawn: two layers of drifting
            // noise over the grid dim direct sunlight with soft edges. Each point reads the clouds along its ray to the
            // sun, so a roof and the ground it shades agree and the pattern leans as the sun moves.
            // ponytail: the drift is wind x shader time, so changing the wind jumps the pattern; accumulate an offset on
            // the CPU if forecasts change wind mid-scene.
            half CloudShade(float3 gridPosition)
            {
                float3 toSun = _CityLightDirectionGrid.xyz;
                if (_CityClouds.x <= 0.0 || toSun.z <= 0.0)
                {
                    return 1.0h;
                }

                float2 position = gridPosition.xy - toSun.xy * (gridPosition.z / max(toSun.z, 0.1));
                return (half)(1.0 - CloudCover(position) * _CityClouds.z);
            }

            // City light bounced off the cloud overhead: a warm glow under cloud, scaled by the night emission so it
            // vanishes by day. Read straight up, not along the light, since the source is the city itself.
            half3 CloudLight(float3 gridPosition)
            {
                if (_CityClouds.x <= 0.0)
                {
                    return 0.0h;
                }

                return (half3)_CityCloudLight.rgb * (half)(CloudCover(gridPosition.xy) * _CityEmissionScale);
            }

            // Baked window light at this point, fading out with height so it lights streets and low walls, not roofs.
            half3 WindowGlow(float3 gridPosition)
            {
                if (_CityGlow.y < 0.5 || _CityHeightMapSize.x < 1.0)
                {
                    return 0.0h;
                }

                float2 uv = (gridPosition.xy + 0.5) / _CityHeightMapSize.xy;
                half fade = (half)saturate(1.0 - gridPosition.z / max(_CityGlow.x, 0.01));
                return (half3)SAMPLE_TEXTURE2D(_CityGlowMap, sampler_CityGlowMap, uv).rgb * fade;
            }

            // 0 to 1 puddle cover on a flat surface: noise over the grid whose cut-off falls as wetness rises, biased
            // into creases (dark occlusion) so they fill first. No puddle texture: shapes are the noise.
            half PuddleMask(float3 gridPosition, half occlusionMask, half wetness)
            {
                float noise = CloudNoise(gridPosition.xy / max(_CityRainSurface.x, 0.1) + 41.7 + _CityRainSeed.xy) * 0.75 + 0.5;
                float crease = (1.0 - occlusionMask) * 0.3;
                float threshold = 1.0 - _CityRain.w * wetness;
                return (half)smoothstep(threshold, threshold + 0.08, noise + crease);
            }

            // Window glow from just up the screen, stretched down a wet surface like light on a wet street.
            half3 GlowSmear(float3 gridPosition)
            {
                half3 sum = 0.0h;
                [unroll]
                for (int index = 1; index <= 3; index++)
                {
                    // (+row, -column) is straight up the screen.
                    float2 up = float2(0.5, -0.5) * (_CityRainSurface.z * index / 3.0);
                    sum += WindowGlow(float3(gridPosition.xy + up, 0.0));
                }

                return sum / 3.0h;
            }

            // Cells from the waterline at a grid position. _WaterShoreMap holds, per cell, the steps to the nearest land
            // (land 0); filtered, its 0.5 contour lies on the shared edge of a land and a water cell, so subtracting
            // 0.5 gives the distance from the waterline (negative only in the filtered-off tips of water corners). Past
            // the map edge it keeps growing, so the open sea past the coast carries on from the coast's last cells.
            float ShoreDistance(float2 position)
            {
                float2 size = max(_WaterShoreSize.xy, 1.0);
                float2 inside = clamp(position, -0.5, size - 0.5);
                float steps = SAMPLE_TEXTURE2D(_WaterShoreMap, sampler_WaterShoreMap, (inside + 0.5) / size).r;
                return steps - 0.5 + length(position - inside);
            }

            float WaterHash(float2 lattice)
            {
                return frac(sin(dot(lattice, float2(12.9898, 78.233))) * 43758.5453);
            }

            // Sparse cream wave strokes: at most one short arch per spot of a screen-space lattice, on a seeded share of
            // the spots, each fading in and out on its own slow cycle while the set drifts. Line weight is in pixels.
            half WaveStrokes(float2 position, float time)
            {
                float2 screen = float2(position.x + position.y, position.x - position.y) * float2(0.5, 0.25);
                float pixel = max(fwidth(screen.y), 1e-5);
                float spacing = max((float)_WaterStrokeSpacing, 0.25);
                float2 lattice = (screen + float2(time * 0.3, time * 0.05)) / spacing;
                float2 id = floor(lattice);
                float chance = WaterHash(id);
                float2 centre = 0.3 + 0.4 * float2(WaterHash(id + 17.1), WaterHash(id + 43.7));
                float2 local = (frac(lattice) - centre) * spacing;
                float halfLength = max((float)_WaterStrokeLength * 0.5, 1e-3);
                float sag = local.y + 0.5 * local.x * local.x / halfLength;
                float mark = saturate(_WaterStrokePixels * 0.5 - abs(sag) / pixel + 0.5);
                float ends = 1.0 - smoothstep(halfLength * 0.6, halfLength, abs(local.x));
                float life = saturate(sin(time * 2.0 + chance * 40.0) * 1.5);
                return (half)(mark * ends * life * step(chance, _WaterStrokeDensity));
            }

            // Sea and river (CityMapView marks their vertices atlasData.w = 3), painted to sit with the city's ink and
            // wash: stepped teal bands by distance from the shore with wandering edges, a dark ink line at the waterline
            // with a cream foam band inside it that slowly swells and thins, sparse wave strokes offshore, and a faint
            // slow mottle for brushwork. Lit flat like the ground, so the clock, building shadows and cloud shade apply.
            half4 WaterColor(Varyings input)
            {
                float2 position = input.gridPosition.xy;
                float time = _Time.y * _WaterSpeed;
                float shore = ShoreDistance(position);
                float pixel = max(fwidth(shore), 1e-5);

                float banded = shore + CloudNoise(position * 0.35 + float2(time * 0.2, 11.3)) * _WaterBandWobble;
                const float soft = 0.12;
                half3 albedo = lerp(_WaterShore.rgb, _WaterMid.rgb, (half)smoothstep(_WaterMidCells - soft, _WaterMidCells + soft, banded));
                albedo = lerp(albedo, _WaterDeep.rgb, (half)smoothstep(_WaterDeepCells - soft, _WaterDeepCells + soft, banded));
                albedo *= 1.0h + (half)(CloudNoise(position * 0.18 + float2(-time * 0.1, 5.7)) * _WaterMottle);

                half strokes = WaveStrokes(position, time) * (half)smoothstep(_WaterStrokeShore, _WaterStrokeShore + 1.0, shore);
                albedo = lerp(albedo, _WaterFoamColor.rgb, strokes);

                float swell = 1.0 + _WaterFoamBreath * CloudNoise(position * 0.5 + float2(time, -time * 0.7) + 3.1) * 1.4;
                half foam = (half)saturate((_WaterFoamCells * swell - shore) / pixel + 0.5);
                albedo = lerp(albedo, _WaterFoamColor.rgb, foam);
                half ink = (half)saturate(_WaterInkPixels + 0.5 - abs(shore) / pixel);
                albedo = lerp(albedo, _WaterInk.rgb, ink);

                half visibility = SunVisibility(input.gridPosition, 0.0h) * CloudShade(input.gridPosition);
                half diffuse = saturate(dot(normalize(input.normalWS), (half3)_CityLightDirection.xyz)) * visibility;
                half3 color = albedo * ((half3)_CityAmbientColor.rgb * _AmbientStrength + (half3)_CityLightColor.rgb * diffuse * _DiffuseStrength + CloudLight(input.gridPosition));
                // Night: window light falls on the water like on the street, with a faint smear from the shore.
                color += (albedo * WindowGlow(input.gridPosition) + GlowSmear(input.gridPosition) * _WaterNightGlow) * _CityEmissionScale;
                return half4(color, input.color.a);
            }

            // What a wall's glass shows (city-generator.md §6.6): the sky from CitySky's colours, horizon at the foot of
            // the wall to zenith at the top, the drifting clouds out in front of it, higher points seeing farther out, and
            // painterly diagonal streaks. Nothing is mirrored for real; it follows the time of day and the weather.
            half3 GlassReflection(float3 gridPosition, half faceId, float wallUvY)
            {
                half3 zenith = (half3)_CityAmbientColor.rgb;
                half3 horizon = lerp(zenith, (half3)_CityLightColor.rgb, 0.6h);
                half3 sky = lerp(horizon, zenith, (half)saturate(wallUvY));

                float3 outward = GridNormal(faceId);
                float2 seen = gridPosition.xy + outward.xy * (_GlassCloudReach + gridPosition.z * 2.0);
                half cover = _CityClouds.x > 0.0 ? (half)CloudCover(seen) : 0.0h;
                half3 cloud = (half3)_CityLightColor.rgb * 0.85h + zenith * 0.35h + (half3)_CityCloudLight.rgb;
                half3 reflection = lerp(sky, cloud, cover * 0.8h);

                // Two-tone bands up and across the wall, hard-edged like a brush stroke rather than a soft gradient.
                float diagonal = (gridPosition.x - gridPosition.y) * 0.5 + gridPosition.z * 1.5;
                half band = (half)step(0.78, frac(diagonal * 0.35)) + (half)step(0.93, frac(diagonal * 0.35 + 0.4)) * 0.5h;
                return reflection + band * _GlassStreaks * (half3)_CityLightColor.rgb * 0.5h;
            }

            Varyings LitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);

                Varyings output = (Varyings)0;
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                output.atlasData = input.atlasData;
                output.outlineEdges = input.outlineEdges;
                output.color = input.color * _Color;
                output.faceId = input.faceData.x;
                // Heights are authored in object space; a scaled object scales them with its geometry.
                float heightScale = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
                output.gridPosition = WorldToGrid(positionWS, input.faceData.y * heightScale);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.bitangentWS = normalize(cross(output.normalWS, output.tangentWS) * (input.tangentOS.w * GetOddNegativeScale()));
                return output;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                // atlasData.w: 2 = a baked ground cell, 3 = water, 4 = a stacked facade wall; 0 or 1 (a mesh without
                // the channel, on D3D) = none of them.
                if (input.atlasData.w > 2.5 && input.atlasData.w < 3.5)
                {
                    return WaterColor(input);
                }

                bool stacked = input.atlasData.w > 3.5;
                bool bakedAtlas = !stacked && input.atlasData.w > 1.5;
                float2 cellIndex;
                float2 cellUv;
                float2 cellScale;
                float2 stackedUV = StackedAtlasUV(input.uv, input.faceId, input.atlasData, cellIndex, cellUv, cellScale);
                float2 plainUV = bakedAtlas ? input.atlasData.xy : GetAtlasUV(input.uv, input.faceId);
                float2 atlasUV = stacked ? stackedUV : plainUV;
                // Gradients from the unwrapped uv, so the repeat seams of a stacked wall don't drop to the smallest mip.
                float2 uvDx = stacked ? ddx(input.uv) * cellScale : ddx(plainUV);
                float2 uvDy = stacked ? ddy(input.uv) * cellScale : ddy(plainUV);
                half4 source = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, atlasUV, uvDx, uvDy);
                half4 normalSource = SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_NormalMap, atlasUV, uvDx, uvDy);
                half specularMask = SAMPLE_TEXTURE2D_GRAD(_SpecularMap, sampler_SpecularMap, atlasUV, uvDx, uvDy).r;
                half occlusionMask = SAMPLE_TEXTURE2D_GRAD(_OcclusionMap, sampler_OcclusionMap, atlasUV, uvDx, uvDy).r;
                half emissionMask = SAMPLE_TEXTURE2D_GRAD(_EmissionMap, sampler_EmissionMap, atlasUV, uvDx, uvDy).r;
                emissionMask *= stacked ? WindowLit(cellIndex, cellUv, input.faceId, input.atlasData.z) : 1.0h;
                half3 fillColor = input.faceId < 0.5h ? _RoofBaseColor.rgb : _WallBaseColor.rgb;
                half3 albedo = lerp(fillColor, source.rgb, source.a) * input.color.rgb;

                half3 normalTS = UnpackNormal(normalSource);
                half normalStrength = UNITY_ACCESS_INSTANCED_PROP(PerInstance, _NormalStrength);
                normalTS = normalize(lerp(half3(0, 0, 1), normalTS, normalSource.a * normalStrength));
                normalTS = TransformAtlasNormal(
                    normalTS,
                    // A baked cell's z is its quarter turns, plus 4 when mirrored (CityMapView's avenue cells).
                    bakedAtlas ? fmod(input.atlasData.z, 4.0) : UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasQuarterTurns),
                    bakedAtlas ? step(3.5, input.atlasData.z) : UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasFlipX),
                    bakedAtlas ? 0.0 : UNITY_ACCESS_INSTANCED_PROP(PerInstance, _AtlasFlipY)
                );
                normalTS.x *= UNITY_ACCESS_INSTANCED_PROP(PerInstance, _NormalFlipX);
                normalTS.y *= UNITY_ACCESS_INSTANCED_PROP(PerInstance, _NormalFlipY);
                half3 normal = normalize(input.tangentWS * normalTS.x + input.bitangentWS * normalTS.y + input.normalWS * normalTS.z);

                // Rain (city-generator.md §6.3): flat surfaces soak fully, walls a quarter. Puddles only lie flat, turn
                // the surface smooth (no normal map) and mirror the overcast sky.
                half flat = input.faceId < 0.5h ? 1.0h : 0.0h;
                half wetness = (half)_CityRain.x * lerp(0.25h, 1.0h, flat);
                half puddle = wetness > 0.0h ? PuddleMask(input.gridPosition, occlusionMask, (half)_CityRain.x) * flat : 0.0h;
                albedo *= 1.0h - (half)_CityRain.y * saturate(wetness + puddle * 0.3h);
                normal = normalize(lerp(normal, (half3)normalize(input.normalWS), puddle));

                half3 toSun = (half3)_CityLightDirection.xyz;
                half3 sunColor = (half3)_CityLightColor.rgb;
                half visibility = SunVisibility(input.gridPosition, input.faceId) * CloudShade(input.gridPosition);
                half diffuse = saturate(dot(normal, toSun)) * visibility;
                half occlusion = lerp(1.0h, occlusionMask, _OcclusionStrength);
                half3 color = albedo * occlusion * ((half3)_CityAmbientColor.rgb * _AmbientStrength + sunColor * diffuse * _DiffuseStrength + CloudLight(input.gridPosition));

                half3 halfDirection = normalize(toSun + half3(0, 0, -1));
                half faceSpecularScale = input.faceId < 0.5h ? _FaceSpecularScale.x : input.faceId < 1.5h ? _FaceSpecularScale.y : _FaceSpecularScale.z;
                half roofFace = 1.0h - step(0.5h, input.faceId);
                half rightFace = step(1.5h, input.faceId);
                half roofLeftEdge = 1.0h - smoothstep(0.0h, _EdgeHighlightWidth, input.uv.y);
                half rightOuterEdge = 1.0h - smoothstep(0.0h, _EdgeHighlightWidth, 1.0h - input.uv.x);
                half edgeHighlight = max(roofLeftEdge * roofFace, rightOuterEdge * rightFace);
                half specularGate = lerp(1.0h, edgeHighlight, _SpecularEdgeOnly);
                half specular = pow(saturate(dot(normal, halfDirection)), _SpecularPower) * specularMask * _SpecularStrength * faceSpecularScale * specularGate;
                color += (specular + edgeHighlight * _EdgeHighlightStrength * _EdgeHighlightColor.rgb) * sunColor * visibility;
                // Fake reflections on wall glass (the specular mask above _GlassThreshold). Bays vary: most reflect fully,
                // some weakly (blinds drawn). Before emission, so lit windows still show through at night.
                if (_GlassReflection > 0.0h && input.faceId > 0.5h)
                {
                    half glass = (half)saturate((specularMask - _GlassThreshold) / 0.05h);
                    float bayRoll = frac(BayRoll(cellIndex, cellUv, input.faceId, input.atlasData.z) * 17.31);
                    half bayStrength = bayRoll < 0.25 ? 0.3h : (half)lerp(0.7, 1.0, bayRoll);
                    half3 reflection = GlassReflection(input.gridPosition, input.faceId, input.uv.y);
                    color = lerp(color, reflection, glass * bayStrength * _GlassReflection);
                }

                color += emissionMask * _EmissionColor.rgb * _EmissionStrength * _CityEmissionScale;
                color += albedo * occlusion * WindowGlow(input.gridPosition) * _CityEmissionScale;
                half shine = saturate(wetness * flat * 0.4h + puddle);
                color += (half3)_CityAmbientColor.rgb * (half)_CityRain.z * shine;
                color += GlowSmear(input.gridPosition) * (half)_CityRainSurface.y * shine * _CityEmissionScale;
                // Selection outline (a building picked out on the map, e.g. a district with somewhere to go): a
                // pulsing line of fixed screen width around the building's silhouette, except its two ground
                // edges. Each face marks which of its uv edges are on that outline (outlineEdges), so a flat roof
                // and a gable both outline correctly. Off (a = 0) unless a renderer sets _SelectionColor.
                half4 selection = (half4)UNITY_ACCESS_INSTANCED_PROP(PerInstance, _SelectionColor);
                if (selection.a > 0.0h)
                {
                    // Distance to an edge in pixels: its uv distance over how much uv one pixel spans.
                    float2 pixelUv = max(fwidth(input.uv), 1e-5);
                    float2 fromLow = input.uv / pixelUv;
                    float2 fromHigh = (1.0 - input.uv) / pixelUv;
                    float4 edges = input.outlineEdges;
                    float pixels = 1e6;
                    pixels = edges.x > 1.5 ? min(pixels, fromLow.x) : pixels;
                    pixels = edges.y > 1.5 ? min(pixels, fromHigh.x) : pixels;
                    pixels = edges.z > 1.5 ? min(pixels, fromLow.y) : pixels;
                    pixels = edges.w > 1.5 ? min(pixels, fromHigh.y) : pixels;
                    half onOutline = (half)saturate(_SelectionOutlinePixels - pixels);
                    half pulse = 0.75h + 0.25h * (half)sin(_Time.y * _SelectionPulseSpeed);
                    color = lerp(color, selection.rgb * pulse, onOutline * saturate(selection.a));
                }

                return half4(color, input.color.a);
            }
            ENDHLSL
        }
    }
}
