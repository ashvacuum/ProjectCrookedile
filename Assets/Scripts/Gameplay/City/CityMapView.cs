using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.City
{
    // Draws a CityMapData (city-generator.md §5-6): the ground as square chunks, one mesh per chunk with each
    // cell's atlas piece baked in, and a half-cube per building lot, grouped by the chunk its front cell is in.
    // In Play mode chunks outside the camera's view switch their renderers off, so the cost follows what is on
    // screen rather than the map's size. Everything it spawns is DontSave and rebuilt on enable, so the scene
    // stores only the map reference.
    [ExecuteAlways]
    public sealed class CityMapView : MonoBehaviour
    {
        // Neighbour bits in the road atlas's own frame: N = +column, E = +row (the cell's image up and right).
        private const int NORTH = 1;
        private const int EAST = 2;
        private const int SOUTH = 4;
        private const int WEST = 8;

        // Chunk submeshes, one per ground material.
        private const int GROUND_SUBMESH = 0;
        private const int SEA_SUBMESH = 1;
        private const int AVENUE_SUBMESH = 2;
        private const int PARK_SUBMESH = 3;

        // One cell side of the 3D city behind the drawing, in view units (IsoGrid: a cell is 1 x 0.5 on screen).
        private const float CELL_SIDE = 0.7071068f;

        private const string HERO_SHADER = "Crookedile/City/Hero Building Lit";

        // How far behind the city's z a hero model's depth sits (camera far plane is 1000).
        private const float HERO_DEPTH_OFFSET = 50f;

        // Ground never overlaps a building, so every chunk draws below every building.
        private const int GROUND_SORTING_ORDER = -1000;
        private static readonly int RoofBaseColorId = Shader.PropertyToID("_RoofBaseColor");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int SpecularStrengthId = Shader.PropertyToID("_SpecularStrength");
        private static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");
        private static readonly int HeightMapId = Shader.PropertyToID("_CityHeightMap");
        private static readonly int HeightMapSizeId = Shader.PropertyToID("_CityHeightMapSize");
        private static readonly int MapOriginId = Shader.PropertyToID("_CityMapOrigin");
        private static readonly int GridId = Shader.PropertyToID("_CityGrid");
        private static readonly int SelectionColorId = Shader.PropertyToID("_SelectionColor");
        private static readonly int WaterShoreId = Shader.PropertyToID("_WaterShore");
        private static readonly int WaterMidId = Shader.PropertyToID("_WaterMid");
        private static readonly int WaterDeepId = Shader.PropertyToID("_WaterDeep");
        private static readonly int WaterMidCellsId = Shader.PropertyToID("_WaterMidCells");
        private static readonly int WaterDeepCellsId = Shader.PropertyToID("_WaterDeepCells");
        private static readonly int WaterBandWobbleId = Shader.PropertyToID("_WaterBandWobble");
        private static readonly int WaterMottleId = Shader.PropertyToID("_WaterMottle");
        private static readonly int WaterInkId = Shader.PropertyToID("_WaterInk");
        private static readonly int WaterInkPixelsId = Shader.PropertyToID("_WaterInkPixels");
        private static readonly int WaterFoamColorId = Shader.PropertyToID("_WaterFoamColor");
        private static readonly int WaterFoamCellsId = Shader.PropertyToID("_WaterFoamCells");
        private static readonly int WaterFoamBreathId = Shader.PropertyToID("_WaterFoamBreath");
        private static readonly int WaterStrokeDensityId = Shader.PropertyToID(
            "_WaterStrokeDensity"
        );
        private static readonly int WaterStrokeSpacingId = Shader.PropertyToID(
            "_WaterStrokeSpacing"
        );
        private static readonly int WaterStrokeLengthId = Shader.PropertyToID("_WaterStrokeLength");
        private static readonly int WaterStrokePixelsId = Shader.PropertyToID("_WaterStrokePixels");
        private static readonly int WaterStrokeShoreId = Shader.PropertyToID("_WaterStrokeShore");
        private static readonly int WaterSpeedId = Shader.PropertyToID("_WaterSpeed");
        private static readonly int WaterNightGlowId = Shader.PropertyToID("_WaterNightGlow");
        private static readonly int WaterShoreMapId = Shader.PropertyToID("_WaterShoreMap");
        private static readonly int WaterShoreSizeId = Shader.PropertyToID("_WaterShoreSize");

        // Road atlas cells (row, column) and which neighbours each connects to unrotated.
        private static readonly (Vector2Int cell, int mask)[] RoadPieces =
        {
            (new Vector2Int(0, 0), NORTH | SOUTH), // straight
            (new Vector2Int(0, 1), SOUTH | EAST), // corner
            (new Vector2Int(0, 2), WEST | EAST | SOUTH), // T junction
            (new Vector2Int(0, 3), NORTH | EAST | SOUTH | WEST), // cross
            (new Vector2Int(1, 1), SOUTH), // dead end
        };
        private static readonly Vector2Int PavementPlain = new Vector2Int(2, 0);
        private static readonly Vector2Int PavementCracked = new Vector2Int(2, 1);
        private static readonly (Vector2Int cell, int quarterTurns)[] RoadByMask = BuildRoadTable();

        // One cell's quad, around its centre; uv.x runs along +row and uv.y along +column, like the road preview tile.
        private static readonly Vector3[] CellCorners =
        {
            IsoGrid.CellToLocal(-0.5f, -0.5f),
            IsoGrid.CellToLocal(0.5f, -0.5f),
            IsoGrid.CellToLocal(0.5f, 0.5f),
            IsoGrid.CellToLocal(-0.5f, 0.5f),
        };
        private static readonly Vector2[] CornerUvs =
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
        };

        [Tooltip("The map to draw. Any City Map asset works as a saved test map.")]
        [SerializeField]
        private CityMapData _map;

        [Tooltip(
            "Lit material using the road atlas; its pavement and street cells draw land and streets."
        )]
        [SerializeField]
        private Material _groundMaterial;

        [Tooltip(
            "Lit material using the avenue atlas (AvenueSurfaceLit): each avenue cell draws half the avenue, picked from where the rest of it lies. Empty draws avenues in the placeholder colour."
        )]
        [SerializeField]
        private Material _avenueSurface;

        [Tooltip("Half-cube building prefab spawned for each lot.")]
        [SerializeField]
        private GameObject _buildingPrefab;

        [Tooltip("Water colour along the shore and in narrow rivers.")]
        [SerializeField, FoldoutGroup("Water", Expanded = false)]
        private Color _shoreWater = new Color(0.42f, 0.66f, 0.60f);

        [Tooltip("Water colour of the middle band.")]
        [SerializeField, FoldoutGroup("Water")]
        private Color _middleWater = new Color(0.28f, 0.52f, 0.54f);

        [Tooltip("Water colour offshore and over the open sea past the coast.")]
        [SerializeField, FoldoutGroup("Water")]
        private Color _deepWater = new Color(0.18f, 0.36f, 0.44f);

        [Tooltip("How far from the shore the middle band starts.")]
        [SerializeField, Range(0.5f, 16f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _middleBandCells = 1.5f;

        [Tooltip("How far from the shore the deep band starts.")]
        [SerializeField, Range(1f, 32f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _deepBandCells = 5f;

        [Tooltip(
            "How far the band edges wander, so they read as painted washes rather than contour lines."
        )]
        [SerializeField, Range(0f, 3f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _bandWobble = 0.6f;

        [Tooltip("Faint tone variation across the water, like brushwork. 0 is flat colour.")]
        [SerializeField, Range(0f, 0.3f), FoldoutGroup("Water")]
        private float _mottle = 0.05f;

        [Tooltip("Colour of the ink line at the waterline.")]
        [SerializeField, FoldoutGroup("Water")]
        private Color _inkColor = new Color(0.15f, 0.18f, 0.20f);

        [Tooltip(
            "Width of the ink line at the waterline, in screen pixels, so it matches at every zoom."
        )]
        [SerializeField, Range(0f, 8f), SuffixLabel("px", true), FoldoutGroup("Water")]
        private float _inkPixels = 2f;

        [Tooltip("Colour of the shore foam and the wave strokes.")]
        [SerializeField, FoldoutGroup("Water")]
        private Color _foamColor = new Color(0.93f, 0.89f, 0.77f);

        [Tooltip(
            "Width of the foam band inside the ink line. Capped small so a one-cell river stays water."
        )]
        [SerializeField, Range(0f, 0.3f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _foamCells = 0.12f;

        [Tooltip("How much the foam band swells and thins along the shore.")]
        [SerializeField, Range(0f, 1f), FoldoutGroup("Water")]
        private float _foamSwell = 0.3f;

        [Tooltip("Share of offshore spots carrying a wave stroke. 0 turns strokes off.")]
        [SerializeField, Range(0f, 1f), FoldoutGroup("Water")]
        private float _strokeDensity = 0.15f;

        [Tooltip("Spacing between the spots a wave stroke can sit on.")]
        [SerializeField, Range(1f, 10f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _strokeSpacing = 3f;

        [Tooltip("Length of a wave stroke.")]
        [SerializeField, Range(0.1f, 2f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _strokeLength = 0.4f;

        [Tooltip("Line weight of a wave stroke, in screen pixels.")]
        [SerializeField, Range(0.5f, 6f), SuffixLabel("px", true), FoldoutGroup("Water")]
        private float _strokePixels = 1.5f;

        [Tooltip("How far from the shore wave strokes begin, so rivers and shallows stay calm.")]
        [SerializeField, Range(0f, 16f), SuffixLabel("cells", true), FoldoutGroup("Water")]
        private float _strokeShoreCells = 2f;

        [Tooltip(
            "How fast the water moves: the foam's swell, the strokes' drift and fade, the bands' wander. Low keeps it calm."
        )]
        [SerializeField, Range(0f, 1f), FoldoutGroup("Water")]
        private float _waterSpeed = 0.15f;

        [Tooltip("At night, how much the shore's lit windows smear across the water.")]
        [SerializeField, Range(0f, 1f), FoldoutGroup("Water")]
        private float _nightGlow = 0.3f;

        [Tooltip("Colour of avenue cells while no Avenue Surface material is assigned.")]
        [SerializeField]
        private Color _avenueColor = new Color(0.5f, 0.48f, 0.56f);

        [Tooltip(
            "Placeholder colour for park cells (open land the generator keeps empty) until grass art exists."
        )]
        [SerializeField]
        private Color _parkColor = new Color(0.38f, 0.56f, 0.32f);

        [Tooltip(
            "Side of a ground chunk, in cells. Each chunk is one mesh and the unit of culling: bigger means fewer objects, smaller means tighter culling."
        )]
        [SerializeField, Range(4, 64), FoldoutGroup("Chunks and culling", Expanded = false)]
        private int _chunkCells = 16;

        [Tooltip(
            "Camera whose view decides which chunks draw in Play mode. Blank uses the main camera."
        )]
        [SerializeField, FoldoutGroup("Chunks and culling")]
        private Camera _cullCamera;

        [Tooltip(
            "Extra room around the camera's view before a chunk is switched off, in world units, so nothing pops in at the screen edge while panning."
        )]
        [SerializeField, Min(0f), SuffixLabel("units", true), FoldoutGroup("Chunks and culling")]
        private float _cullMargin = 2f;

        [Tooltip(
            "Open sea drawn past the coast edge, in cells, so the city looks out over water and the camera can pan out over it. The coast is the map edge that is mostly sea; 0 draws none."
        )]
        [
            SerializeField,
            Range(0, 128),
            SuffixLabel("cells", true),
            FoldoutGroup("Chunks and culling")
        ]
        private int _seaApronCells = 32;

        [Tooltip(
            "Tuning for the painter's Randomize button, which replaces the whole map with a random test city."
        )]
        [SerializeField, FoldoutGroup("Randomizer", Expanded = false), InlineProperty, HideLabel]
        private CityMapRandomizer _randomizer = new CityMapRandomizer();

        [Tooltip(
            "Window light spilling onto streets and nearby walls at night. Rebaked whenever the buildings change."
        )]
        [SerializeField, FoldoutGroup("Window Glow", Expanded = false), InlineProperty, HideLabel]
        private CityGlow _glow = new CityGlow();

        // A square block of cells: one ground mesh, and the buildings whose front cell is inside it.
        private sealed class Chunk
        {
            public RectInt Cells;
            public GameObject Root;
            public Mesh Mesh;
            public MeshRenderer Ground;
            public readonly List<MeshRenderer> Buildings = new List<MeshRenderer>();
            public Bounds Bounds;
            public bool Visible = true;
        }

        private readonly List<Chunk> _chunks = new List<Chunk>();
        private GameObject _apron;
        private Mesh _apronMesh;
        private readonly List<GameObject> _buildings = new List<GameObject>();
        private Vector2Int _builtSize;
        private int _builtChunkCells;
        private Material _seaMaterial;
        private Material _avenueMaterial;
        private Material _parkMaterial;
        private Texture2D _clearTexture;
        private Texture2D _heightMap;
        private MaterialPropertyBlock _outlineBlock;
        private readonly Dictionary<Material, Material> _heroMaterials = new Dictionary<Material, Material>();
        private Texture2D _shoreMap;

        public CityMapData Map => _map;
        public CityMapRandomizer Randomizer => _randomizer;

        // From land toward the open sea in grid steps, (0, +1) when the last column is the coast; zero when no edge is
        // mostly sea. Set on rebuild.
        public Vector2Int SeaOutward { get; private set; }

        // How far the open sea reaches past the coast edge, in cells; 0 when there is no coast.
        public int SeaApronCells => SeaOutward == Vector2Int.zero ? 0 : _seaApronCells;

        // Outlines a building with the shader's selection outline: rgb is the colour, alpha the strength, and
        // an alpha of 0 turns it off. The index is the building's place in Map.Buildings. Cleared when the
        // buildings are rebuilt.
        public void SetBuildingOutline(int index, Color outline)
        {
            if (index < 0 || index >= _buildings.Count || _buildings[index] == null)
            {
                return;
            }

            if (!_buildings[index].TryGetComponent(out MeshRenderer meshRenderer))
            {
                return;
            }

            _outlineBlock ??= new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(_outlineBlock);
            _outlineBlock.SetColor(SelectionColorId, outline);
            meshRenderer.SetPropertyBlock(_outlineBlock);
        }

        // Draws a hero model (a 3D mesh, such as a Tripo FBX) in place of a building until the buildings are rebuilt.
        // The model is fitted inside the lot, turned into the city's 2:1 view (IsoGrid's view axes: model +X along
        // +row, +Y up, -Z along +column, so its -X and -Z faces show) and lit by CitySky's globals through the Hero
        // Building Lit shader. It writes depth to sort its own faces, pushed behind the city's z so it never hides a
        // building drawn after it. Returns its top above the ground in screen units, for the district marker.
        // ponytail: no shadows cast or received, no window glow and no selection outline; add them to the hero shader
        // if hero buildings stay.
        public float ShowHero(int index, GameObject model, int quarterTurns)
        {
            if (model == null || index < 0 || index >= _buildings.Count || _buildings[index] == null)
            {
                return 0f;
            }

            // Measured in the model's own space, quarter turn included, before it joins the city.
            GameObject instance = Instantiate(model, Vector3.zero, Quaternion.Euler(0f, 90f * quarterTurns, 0f));
            foreach (Transform part in instance.GetComponentsInChildren<Transform>())
            {
                part.gameObject.hideFlags = HideFlags.HideAndDontSave;
            }

            MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                DestroyOwned(instance);
                return 0f;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (MeshRenderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            CityMapData.Building building = _map.Buildings[index];
            float scale = Mathf.Min(
                building.Lot.width * CELL_SIDE / Mathf.Max(bounds.size.x, 0.0001f),
                building.Lot.height * CELL_SIDE / Mathf.Max(bounds.size.z, 0.0001f)
            );
            Vector2 center = building.Lot.center - new Vector2(0.5f, 0.5f);
            Chunk chunk = _chunks[ChunkIndex(building.FrontCell)];

            var hero = new GameObject($"Hero {model.name} {building.Lot.x},{building.Lot.y}")
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            hero.transform.SetParent(chunk.Root.transform, false);
            hero.transform.localPosition =
                IsoGrid.CellToLocal(center.x, center.y) + (Vector3.forward * HERO_DEPTH_OFFSET);
            hero.transform.localRotation = Quaternion.LookRotation(-IsoGrid.ColumnView, IsoGrid.UpView);
            hero.transform.localScale = Vector3.one * scale;
            instance.transform.SetParent(hero.transform, false);
            instance.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            int sortingOrder = _buildings[index].TryGetComponent(out MeshRenderer halfCube) ? halfCube.sortingOrder : 0;
            chunk.Buildings.Remove(halfCube);
            foreach (MeshRenderer renderer in renderers)
            {
                renderer.sharedMaterial = HeroMaterial(renderer.sharedMaterial);
                renderer.sortingOrder = sortingOrder;
                renderer.enabled = chunk.Visible;
                chunk.Buildings.Add(renderer);
            }

            DestroyOwned(_buildings[index]);
            _buildings[index] = hero;
            return bounds.size.y * scale * IsoGrid.UpView.y;
        }

        // The model's own material when it is already on the Hero Building Lit shader (HeroBuildingMaps puts it there
        // with its maps), else one made per source material from its colour texture alone.
        // The fallback finds the shader by name; it is in builds because Graphics settings list it under Always
        // Included Shaders (a shader found only by name is otherwise stripped).
        private Material HeroMaterial(Material source)
        {
            if (source == null || source.shader.name == HERO_SHADER)
            {
                return source;
            }

            if (!_heroMaterials.TryGetValue(source, out Material material) || material == null)
            {
                material = new Material(Shader.Find(HERO_SHADER))
                {
                    name = $"{source.name} (hero)",
                    hideFlags = HideFlags.HideAndDontSave,
                    mainTexture = source.mainTexture,
                };
                _heroMaterials[source] = material;
            }

            return material;
        }

        // Draws another map, such as one generated for the run.
        public void Show(CityMapData map)
        {
            _map = map;
            Rebuild();
        }

        #region Lifecycle

        private void OnEnable()
        {
            Rebuild();
        }

        private void Update()
        {
            // The shadow test maps world positions to cells, so it follows the map if the view moves.
            Shader.SetGlobalVector(MapOriginId, transform.position);

            // Edit mode draws everything, so the Scene view and the painter never lose chunks off the game camera.
            if (Application.isPlaying)
            {
                Cull();
            }
        }

        private void OnDisable()
        {
            Clear();
            Shader.SetGlobalVector(HeightMapSizeId, Vector4.zero);
            DestroyOwned(_seaMaterial);
            DestroyOwned(_avenueMaterial);
            DestroyOwned(_parkMaterial);
            DestroyOwned(_clearTexture);
            DestroyOwned(_heightMap);
            DestroyOwned(_shoreMap);
            _glow.Release();
        }

        private void OnValidate()
        {
            // Glow and water tuning show straight away; both are cheap next to rebuilding the ground.
            if (isActiveAndEnabled)
            {
                _glow.Publish(_map);
                ApplyWaterSettings();
            }
        }

        #endregion

        #region Public API

        [Button]
        public void Rebuild()
        {
            Clear();
            if (_map == null || _groundMaterial == null)
            {
                return;
            }

            EnsureSharedAssets();
            _builtSize = _map.Size;
            _builtChunkCells = _chunkCells;
            BuildShoreMap();
            for (int row = 0; row < _builtSize.x; row += _builtChunkCells)
            {
                for (int column = 0; column < _builtSize.y; column += _builtChunkCells)
                {
                    var cells = new RectInt(
                        row,
                        column,
                        Mathf.Min(_builtChunkCells, _builtSize.x - row),
                        Mathf.Min(_builtChunkCells, _builtSize.y - column)
                    );
                    _chunks.Add(CreateChunk(cells));
                }
            }

            RebuildBuildings();
            BuildSeaApron();
        }

        // Re-picks the art of these cells and their neighbours; call after painting ground or roads. Rebuilds only
        // the chunks those cells fall in.
        public void RefreshCells(IEnumerable<Vector2Int> cells)
        {
            if (NeedsFullRebuild())
            {
                Rebuild();
                return;
            }

            var dirty = new HashSet<int>();
            foreach (Vector2Int cell in cells)
            {
                for (int row = -1; row <= 1; row++)
                {
                    for (int column = -1; column <= 1; column++)
                    {
                        Vector2Int neighbour = cell + new Vector2Int(row, column);
                        if (_map.InBounds(neighbour))
                        {
                            dirty.Add(ChunkIndex(neighbour));
                        }
                    }
                }
            }

            BuildShoreMap();
            foreach (int index in dirty)
            {
                BuildChunkMesh(_chunks[index]);
                UpdateChunkBounds(_chunks[index]);
            }
        }

        public void RebuildBuildings()
        {
            for (int index = 0; index < _buildings.Count; index++)
            {
                DestroyOwned(_buildings[index]);
            }

            _buildings.Clear();
            foreach (Chunk chunk in _chunks)
            {
                chunk.Buildings.Clear();
            }

            PublishHeightMap();
            _glow.Publish(_map);
            if (_map != null && _buildingPrefab != null && _chunks.Count > 0)
            {
                int[] drawOrder = DrawOrder(_map.Buildings);
                for (int index = 0; index < _map.Buildings.Count; index++)
                {
                    _buildings.Add(CreateBuilding(_map.Buildings[index], drawOrder[index]));
                }
            }

            foreach (Chunk chunk in _chunks)
            {
                UpdateChunkBounds(chunk);
            }
        }

        // One texel per cell holding the building height there, for the shader's shadow test (city-generator.md §6.2).
        // ponytail: one map at a time; a second enabled view overwrites the first's globals.
        private void PublishHeightMap()
        {
            if (_map == null)
            {
                Shader.SetGlobalVector(HeightMapSizeId, Vector4.zero);
                return;
            }

            Vector2Int size = _map.Size;
            if (_heightMap == null || _heightMap.width != size.x || _heightMap.height != size.y)
            {
                DestroyOwned(_heightMap);
                _heightMap = new Texture2D(size.x, size.y, TextureFormat.RFloat, false, true)
                {
                    name = "City Height Map",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            Color[] heights = new Color[size.x * size.y];
            float tallest = 0f;
            foreach (CityMapData.Building building in _map.Buildings)
            {
                tallest = Mathf.Max(tallest, building.ShadowHeight);
                foreach (Vector2Int cell in building.Lot.allPositionsWithin)
                {
                    // Texel x is the row and y the column, matching the shader's Load(int2(row, column)).
                    heights[(cell.y * size.x) + cell.x] = new Color(
                        building.ShadowHeight,
                        0f,
                        0f,
                        0f
                    );
                }
            }

            _heightMap.SetPixels(heights);
            _heightMap.Apply(false);
            Shader.SetGlobalTexture(HeightMapId, _heightMap);
            Shader.SetGlobalVector(
                HeightMapSizeId,
                new Vector4(size.x, size.y, tallest / IsoGrid.SCREEN_HEIGHT_PER_CELL, 0f)
            );
            Shader.SetGlobalVector(MapOriginId, transform.position);
            Shader.SetGlobalVector(
                GridId,
                new Vector4(
                    IsoGrid.HALF_WIDTH,
                    IsoGrid.HALF_HEIGHT,
                    IsoGrid.SCREEN_HEIGHT_PER_CELL,
                    0f
                )
            );
        }

        public bool NeedsFullRebuild()
        {
            return _map != null
                && (
                    _builtSize != _map.Size || _builtChunkCells != _chunkCells || _chunks.Count == 0
                );
        }

        #endregion

        #region Private API

        private int ChunksAcross => (_builtSize.y + _builtChunkCells - 1) / _builtChunkCells;

        private int ChunkIndex(Vector2Int cell)
        {
            return ((cell.x / _builtChunkCells) * ChunksAcross) + (cell.y / _builtChunkCells);
        }

        private Chunk CreateChunk(RectInt cells)
        {
            var chunk = new Chunk
            {
                Cells = cells,
                Root = new GameObject($"Chunk {cells.x},{cells.y}")
                {
                    hideFlags = HideFlags.HideAndDontSave,
                },
                Mesh = new Mesh
                {
                    name = $"City Chunk {cells.x},{cells.y}",
                    hideFlags = HideFlags.HideAndDontSave,
                },
            };
            chunk.Root.transform.SetParent(transform, false);
            chunk.Root.AddComponent<MeshFilter>().sharedMesh = chunk.Mesh;
            chunk.Ground = chunk.Root.AddComponent<MeshRenderer>();
            chunk.Ground.sortingOrder = GROUND_SORTING_ORDER;
            chunk.Ground.sharedMaterials = new[]
            {
                _groundMaterial,
                _seaMaterial,
                _avenueSurface != null ? _avenueSurface : _avenueMaterial,
                _parkMaterial,
            };
            BuildChunkMesh(chunk);
            return chunk;
        }

        // Every cell of the chunk as a quad, sorted into the ground, sea and avenue submeshes. Ground cells carry
        // their atlas piece and rotation in uv2 (see the half-cube shader's atlasData), so one mesh draws them all.
        private void BuildChunkMesh(Chunk chunk)
        {
            int cellCount = chunk.Cells.width * chunk.Cells.height;
            var vertices = new List<Vector3>(cellCount * 4);
            var uvs = new List<Vector2>(cellCount * 4);
            var atlas = new List<Vector4>(cellCount * 4);
            var submeshes = new[]
            {
                new List<int>(),
                new List<int>(),
                new List<int>(),
                new List<int>(),
            };

            foreach (Vector2Int cell in chunk.Cells.allPositionsWithin)
            {
                int submesh = CellLook(cell, out Vector2Int atlasCell, out int quarterTurns);
                AvenuePieces.Piece avenue = default;
                if (submesh == AVENUE_SUBMESH && _avenueSurface != null)
                {
                    avenue = AvenuePieces.Pick(cell, _map.GetRoad, IsRiver);
                    atlasCell = avenue.Cell;
                }

                Vector3 center = IsoGrid.CellToLocal(cell);
                int first = vertices.Count;
                Vector4 rect = CityRoadTile.AtlasRect(atlasCell.x, atlasCell.y);
                for (int corner = 0; corner < 4; corner++)
                {
                    vertices.Add(center + CellCorners[corner]);
                    uvs.Add(CornerUvs[corner]);
                    // w = 2 marks a baked ground cell and w = 3 water (the shader's tests sit above 1.5: a missing
                    // channel can read w = 1); water reads its shore distance from the shore map. Park, and avenues
                    // without their atlas, are flat placeholder colours (w = 0).
                    if (submesh == AVENUE_SUBMESH && _avenueSurface != null)
                    {
                        // z carries the quarter turns plus 4 when mirrored, for the shader's normal map.
                        Vector2 turned = AvenuePieces.TransformUv(
                            CornerUvs[corner],
                            avenue.QuarterTurns,
                            avenue.Flip
                        );
                        atlas.Add(
                            new Vector4(
                                rect.x + (turned.x * rect.z),
                                rect.y + (turned.y * rect.w),
                                avenue.QuarterTurns + (avenue.Flip ? 4f : 0f),
                                2f
                            )
                        );
                    }
                    else if (submesh == GROUND_SUBMESH)
                    {
                        Vector2 turned = TurnAtlasUv(CornerUvs[corner], quarterTurns);
                        atlas.Add(
                            new Vector4(
                                rect.x + (turned.x * rect.z),
                                rect.y + (turned.y * rect.w),
                                quarterTurns,
                                2f
                            )
                        );
                    }
                    else if (submesh == SEA_SUBMESH)
                    {
                        atlas.Add(new Vector4(0f, 0f, 0f, 3f));
                    }
                    else
                    {
                        atlas.Add(Vector4.zero);
                    }
                }

                submeshes[submesh]
                    .AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            // Ground faces up in the 3D city, like a roof; tangents run along +row with uv.x.
            Vector3 up = IsoGrid.UpView;
            var tangent = new Vector4(IsoGrid.RowView.x, IsoGrid.RowView.y, IsoGrid.RowView.z, 1f);
            var normals = new Vector3[vertices.Count];
            var tangents = new Vector4[vertices.Count];
            var faceData = new Vector2[vertices.Count];
            var colors = new Color[vertices.Count];
            for (int index = 0; index < vertices.Count; index++)
            {
                normals[index] = up;
                tangents[index] = tangent;
                colors[index] = Color.white;
            }

            Mesh mesh = chunk.Mesh;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, faceData);
            mesh.SetUVs(2, atlas);
            mesh.colors = colors;
            mesh.subMeshCount = submeshes.Length;
            for (int index = 0; index < submeshes.Length; index++)
            {
                mesh.SetTriangles(submeshes[index], index);
            }

            mesh.RecalculateBounds();
        }

        // Which submesh the cell draws in and, for ground, its atlas piece. Avenues count as road, so a street
        // meeting an avenue joins it.
        private int CellLook(Vector2Int cell, out Vector2Int atlasCell, out int quarterTurns)
        {
            atlasCell = Vector2Int.zero;
            quarterTurns = 0;
            if (_map.GetGround(cell) == CityMapData.Ground.Sea)
            {
                return SEA_SUBMESH;
            }

            CityMapData.Road road = _map.GetRoad(cell);
            if (_map.GetGround(cell) == CityMapData.Ground.Park && road == CityMapData.Road.None)
            {
                return PARK_SUBMESH;
            }

            // A river draws as water; a road across it draws as road, the bridge.
            if (_map.GetGround(cell) == CityMapData.Ground.River && road == CityMapData.Road.None)
            {
                return SEA_SUBMESH;
            }

            if (road == CityMapData.Road.Avenue)
            {
                return AVENUE_SUBMESH;
            }

            if (road == CityMapData.Road.Street)
            {
                (atlasCell, quarterTurns) = RoadByMask[NeighbourMask(cell)];
                return GROUND_SUBMESH;
            }

            // Cosmetic only: a fixed hash so a cell keeps its look between rebuilds.
            atlasCell =
                ((cell.x * 73856093) ^ (cell.y * 19349663)) % 6 == 0
                    ? PavementCracked
                    : PavementPlain;
            return GROUND_SUBMESH;
        }

        // The coast is the map edge with the most sea, if more than half of it is sea.
        private Vector2Int DetectSeaOutward()
        {
            Vector2Int size = _map.Size;
            (Vector2Int outward, int length, System.Func<int, Vector2Int> cell)[] edges =
            {
                (Vector2Int.left, size.y, index => new Vector2Int(0, index)),
                (Vector2Int.right, size.y, index => new Vector2Int(size.x - 1, index)),
                (Vector2Int.down, size.x, index => new Vector2Int(index, 0)),
                (Vector2Int.up, size.x, index => new Vector2Int(index, size.y - 1)),
            };
            Vector2Int best = Vector2Int.zero;
            float bestShare = 0.5f;
            foreach ((Vector2Int outward, int length, System.Func<int, Vector2Int> cell) in edges)
            {
                int sea = 0;
                for (int index = 0; index < length; index++)
                {
                    sea += _map.GetGround(cell(index)) == CityMapData.Ground.Sea ? 1 : 0;
                }

                float share = sea / (float)Mathf.Max(1, length);
                if (share > bestShare)
                {
                    best = outward;
                    bestShare = share;
                }
            }

            return best;
        }

        // One flat sea quad past the coast edge, as wide as that edge. Its uvs sit mid-face so the shader's edge
        // highlight and selection outline never draw on it; it has no atlas data, so it takes the sea material's look.
        private void BuildSeaApron()
        {
            SeaOutward = DetectSeaOutward();
            if (SeaOutward == Vector2Int.zero || _seaApronCells <= 0)
            {
                return;
            }

            Vector2 min = new Vector2(-0.5f, -0.5f);
            Vector2 max = new Vector2(_builtSize.x - 0.5f, _builtSize.y - 0.5f);
            if (SeaOutward.x > 0)
            {
                min.x = max.x;
                max.x += _seaApronCells;
            }
            else if (SeaOutward.x < 0)
            {
                max.x = min.x;
                min.x -= _seaApronCells;
            }
            else if (SeaOutward.y > 0)
            {
                min.y = max.y;
                max.y += _seaApronCells;
            }
            else
            {
                max.y = min.y;
                min.y -= _seaApronCells;
            }

            _apronMesh = new Mesh
            {
                name = "City Sea Apron",
                hideFlags = HideFlags.HideAndDontSave,
            };
            _apronMesh.vertices = new[]
            {
                IsoGrid.CellToLocal(min.x, min.y),
                IsoGrid.CellToLocal(max.x, min.y),
                IsoGrid.CellToLocal(max.x, max.y),
                IsoGrid.CellToLocal(min.x, max.y),
            };
            Vector3 up = IsoGrid.UpView;
            var tangent = new Vector4(IsoGrid.RowView.x, IsoGrid.RowView.y, IsoGrid.RowView.z, 1f);
            _apronMesh.normals = new[] { up, up, up, up };
            _apronMesh.tangents = new[] { tangent, tangent, tangent, tangent };
            var middle = new Vector2(0.5f, 0.5f);
            _apronMesh.uv = new[] { middle, middle, middle, middle };
            _apronMesh.SetUVs(1, new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });
            var water = new Vector4(0f, 0f, 0f, 3f);
            _apronMesh.SetUVs(2, new[] { water, water, water, water });
            _apronMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            _apronMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _apronMesh.RecalculateBounds();

            _apron = new GameObject("Sea Apron") { hideFlags = HideFlags.HideAndDontSave };
            _apron.transform.SetParent(transform, false);
            _apron.AddComponent<MeshFilter>().sharedMesh = _apronMesh;
            MeshRenderer apronRenderer = _apron.AddComponent<MeshRenderer>();
            apronRenderer.sortingOrder = GROUND_SORTING_ORDER;
            apronRenderer.sharedMaterial = _seaMaterial;
        }

        // One texel per cell holding the steps (4 neighbours) to the nearest land, land 0, for the water shader's
        // distance from the waterline. Texel x is the row, as in the height map. Capped, since the deepest band sits
        // well inside the cap.
        private void BuildShoreMap()
        {
            const int CAP = 64;
            Vector2Int size = _map.Size;
            int[] steps = new int[size.x * size.y];
            var frontier = new Queue<Vector2Int>();
            for (int row = 0; row < size.x; row++)
            {
                for (int column = 0; column < size.y; column++)
                {
                    var cell = new Vector2Int(row, column);
                    bool water = IsWater(cell);
                    steps[(column * size.x) + row] = water ? CAP : 0;
                    if (!water)
                    {
                        frontier.Enqueue(cell);
                    }
                }
            }

            Vector2Int[] neighbours =
            {
                Vector2Int.right,
                Vector2Int.left,
                Vector2Int.up,
                Vector2Int.down,
            };
            while (frontier.Count > 0)
            {
                Vector2Int cell = frontier.Dequeue();
                int next = steps[(cell.y * size.x) + cell.x] + 1;
                foreach (Vector2Int offset in neighbours)
                {
                    Vector2Int neighbour = cell + offset;
                    if (
                        _map.InBounds(neighbour)
                        && steps[(neighbour.y * size.x) + neighbour.x] > next
                    )
                    {
                        steps[(neighbour.y * size.x) + neighbour.x] = next;
                        frontier.Enqueue(neighbour);
                    }
                }
            }

            if (_shoreMap == null || _shoreMap.width != size.x || _shoreMap.height != size.y)
            {
                DestroyOwned(_shoreMap);
                _shoreMap = new Texture2D(size.x, size.y, TextureFormat.RHalf, false, true)
                {
                    name = "City Shore Distance",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            var texels = new Color[steps.Length];
            for (int index = 0; index < steps.Length; index++)
            {
                texels[index] = new Color(steps[index], 0f, 0f, 0f);
            }

            _shoreMap.SetPixels(texels);
            _shoreMap.Apply(false);
            ApplyWaterSettings();
        }

        private bool IsWater(Vector2Int cell)
        {
            CityMapData.Ground ground = _map.GetGround(cell);
            return ground == CityMapData.Ground.Sea || ground == CityMapData.Ground.River;
        }

        // Pushes the Water settings and the shore map to the sea material, which draws the sea, rivers and the open sea
        // past the coast.
        private void ApplyWaterSettings()
        {
            if (_seaMaterial == null)
            {
                return;
            }

            _seaMaterial.SetColor(WaterShoreId, _shoreWater);
            _seaMaterial.SetColor(WaterMidId, _middleWater);
            _seaMaterial.SetColor(WaterDeepId, _deepWater);
            _seaMaterial.SetFloat(WaterMidCellsId, _middleBandCells);
            _seaMaterial.SetFloat(WaterDeepCellsId, _deepBandCells);
            _seaMaterial.SetFloat(WaterBandWobbleId, _bandWobble);
            _seaMaterial.SetFloat(WaterMottleId, _mottle);
            _seaMaterial.SetColor(WaterInkId, _inkColor);
            _seaMaterial.SetFloat(WaterInkPixelsId, _inkPixels);
            _seaMaterial.SetColor(WaterFoamColorId, _foamColor);
            _seaMaterial.SetFloat(WaterFoamCellsId, _foamCells);
            _seaMaterial.SetFloat(WaterFoamBreathId, _foamSwell);
            _seaMaterial.SetFloat(WaterStrokeDensityId, _strokeDensity);
            _seaMaterial.SetFloat(WaterStrokeSpacingId, _strokeSpacing);
            _seaMaterial.SetFloat(WaterStrokeLengthId, _strokeLength);
            _seaMaterial.SetFloat(WaterStrokePixelsId, _strokePixels);
            _seaMaterial.SetFloat(WaterStrokeShoreId, _strokeShoreCells);
            _seaMaterial.SetFloat(WaterSpeedId, _waterSpeed);
            _seaMaterial.SetFloat(WaterNightGlowId, _nightGlow);
            if (_shoreMap != null)
            {
                _seaMaterial.SetTexture(WaterShoreMapId, _shoreMap);
                _seaMaterial.SetVector(
                    WaterShoreSizeId,
                    new Vector4(_shoreMap.width, _shoreMap.height, 0f, 0f)
                );
            }
        }

        // The half-cube shader's TransformAtlasUV for a quarter-turn count, baked on the CPU.
        private static Vector2 TurnAtlasUv(Vector2 uv, int quarterTurns)
        {
            switch (quarterTurns)
            {
                case 1:
                    return new Vector2(uv.y, 1f - uv.x);
                case 2:
                    return new Vector2(1f - uv.x, 1f - uv.y);
                case 3:
                    return new Vector2(1f - uv.y, uv.x);
                default:
                    return uv;
            }
        }

        private int NeighbourMask(Vector2Int cell)
        {
            int mask = 0;
            mask |= IsRoad(cell + Vector2Int.up) ? NORTH : 0;
            mask |= IsRoad(cell + Vector2Int.right) ? EAST : 0;
            mask |= IsRoad(cell + Vector2Int.down) ? SOUTH : 0;
            mask |= IsRoad(cell + Vector2Int.left) ? WEST : 0;
            return mask;
        }

        private bool IsRiver(Vector2Int cell)
        {
            return _map.GetGround(cell) == CityMapData.Ground.River;
        }

        private bool IsRoad(Vector2Int cell)
        {
            return _map.GetRoad(cell) != CityMapData.Road.None;
        }

        // Parented to the chunk its front cell is in, so culling switches it with that chunk.
        private GameObject CreateBuilding(CityMapData.Building building, int sortingOrder)
        {
            Vector2Int front = building.FrontCell;
            Chunk chunk = _chunks[ChunkIndex(front)];
            GameObject instance = Instantiate(_buildingPrefab, chunk.Root.transform, false);
            instance.name = $"Building {building.Lot.x},{building.Lot.y}";
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.transform.localPosition = IsoGrid.CellToLocal(front);
            if (instance.TryGetComponent(out HalfCubeBuilding halfCube))
            {
                halfCube.Configure(
                    building.Lot.width,
                    building.Lot.height,
                    building.WallHeight,
                    building.Roof,
                    building.RoofPitch,
                    building.RoofColor,
                    building.StackedStoreys,
                    // Which upper-floor windows are lit: fixed per lot, so a building keeps its pattern.
                    (building.Lot.x * 73.1f) + (building.Lot.y * 151.7f)
                );
            }

            if (instance.TryGetComponent(out MeshRenderer meshRenderer))
            {
                if (building.Facade != null)
                {
                    meshRenderer.sharedMaterial = building.Facade;
                }

                meshRenderer.sortingOrder = sortingOrder;
                meshRenderer.enabled = chunk.Visible;
                chunk.Buildings.Add(meshRenderer);
            }

            return instance;
        }

        // Each building's sorting order, back to front. A lot is behind another when it lies wholly on later rows or
        // wholly on earlier columns and the other is not behind it that way too (then they sit side by side on screen
        // and never overlap). One cell per lot cannot order touching lots of different sizes, so lots are ranked by
        // drawing everything behind a lot before it.
        // ponytail: O(n²) pair test per rebuild, fine for a few thousand lots; bucket lots by screen column if the
        // city grows past that. Orders past short.MaxValue would wrap, which a 64 x 64 city never reaches.
        public static int[] DrawOrder(IReadOnlyList<CityMapData.Building> buildings)
        {
            int count = buildings.Count;
            RectInt[] lots = new RectInt[count];
            for (int index = 0; index < count; index++)
            {
                lots[index] = buildings[index].Lot;
            }

            int[] order = new int[count];
            // 0 unvisited, 1 on the stack, 2 placed.
            byte[] state = new byte[count];
            int next = 0;
            Stack<(int Lot, int Other)> stack = new Stack<(int, int)>();
            for (int root = 0; root < count; root++)
            {
                if (state[root] != 0)
                {
                    continue;
                }

                state[root] = 1;
                stack.Push((root, 0));
                while (stack.Count > 0)
                {
                    (int lot, int other) = stack.Pop();
                    while (other < count && (state[other] != 0 || !Behind(lots[other], lots[lot])))
                    {
                        other++;
                    }

                    if (other < count)
                    {
                        // A lot behind this one draws first; come back for the rest after it. A lot already on the
                        // stack is skipped above, so a cycle cannot loop.
                        stack.Push((lot, other + 1));
                        state[other] = 1;
                        stack.Push((other, 0));
                        continue;
                    }

                    state[lot] = 2;
                    order[lot] = next++;
                }
            }

            return order;
        }

        // Rows grow away from the camera and columns toward it (IsoGrid.LocalToGrid).
        public static bool Behind(RectInt lot, RectInt other)
        {
            return Separates(lot, other) && !Separates(other, lot);
        }

        private static bool Separates(RectInt back, RectInt front)
        {
            return back.xMin >= front.xMax || back.yMax <= front.yMin;
        }

        // The chunk's ground plus every building on it, roofs included, so a tall building never pops in late.
        private static void UpdateChunkBounds(Chunk chunk)
        {
            chunk.Bounds = chunk.Ground.bounds;
            foreach (MeshRenderer building in chunk.Buildings)
            {
                if (building != null)
                {
                    chunk.Bounds.Encapsulate(building.bounds);
                }
            }
        }

        // Switches each chunk's renderers on or off by whether its bounds touch the camera's view plus the margin.
        // Renderers, not GameObjects: disabling a building would make HalfCubeBuilding throw its mesh away and
        // rebuild it each time it scrolls back into view.
        // ponytail: orthographic cameras only, which is all the city uses; a perspective camera skips culling.
        private void Cull()
        {
            Camera viewer = _cullCamera != null ? _cullCamera : Camera.main;
            if (viewer == null || !viewer.orthographic)
            {
                return;
            }

            float halfHeight = viewer.orthographicSize + _cullMargin;
            float halfWidth = (viewer.orthographicSize * viewer.aspect) + _cullMargin;
            Vector3 center = viewer.transform.position;
            var view = Rect.MinMaxRect(
                center.x - halfWidth,
                center.y - halfHeight,
                center.x + halfWidth,
                center.y + halfHeight
            );
            foreach (Chunk chunk in _chunks)
            {
                Vector3 min = chunk.Bounds.min;
                Vector3 max = chunk.Bounds.max;
                bool visible = view.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
                if (visible == chunk.Visible)
                {
                    continue;
                }

                chunk.Visible = visible;
                chunk.Ground.enabled = visible;
                foreach (MeshRenderer building in chunk.Buildings)
                {
                    if (building != null)
                    {
                        building.enabled = visible;
                    }
                }
            }
        }

        private void EnsureSharedAssets()
        {
            if (_clearTexture == null)
            {
                _clearTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                };
                _clearTexture.SetPixel(0, 0, Color.clear);
                _clearTexture.Apply();
            }

            if (_seaMaterial == null)
            {
                _seaMaterial = CreatePlaceholderMaterial("Water", _deepWater);
            }

            if (_avenueMaterial == null)
            {
                _avenueMaterial = CreatePlaceholderMaterial("Avenue Placeholder", _avenueColor);
            }

            if (_parkMaterial == null)
            {
                _parkMaterial = CreatePlaceholderMaterial("Park Placeholder", _parkColor);
            }

            ApplyWaterSettings();
            _avenueMaterial.SetColor(RoofBaseColorId, _avenueColor);
            _parkMaterial.SetColor(RoofBaseColorId, _parkColor);
        }

        // The half-cube shader fills transparent texels with _RoofBaseColor, so a clear texture gives a flat lit colour.
        private Material CreatePlaceholderMaterial(string materialName, Color color)
        {
            Material material = new Material(_groundMaterial)
            {
                name = materialName,
                hideFlags = HideFlags.HideAndDontSave,
            };
            material.SetTexture(MainTexId, _clearTexture);
            material.SetFloat(SpecularStrengthId, 0f);
            material.SetFloat(OcclusionStrengthId, 0f);
            material.SetColor(RoofBaseColorId, color);
            return material;
        }

        // For every neighbour mask, the atlas piece and quarter turns that connect exactly those neighbours.
        private static (Vector2Int, int)[] BuildRoadTable()
        {
            (Vector2Int, int)[] table = new (Vector2Int, int)[16];
            for (int mask = 0; mask < 16; mask++)
            {
                // A lone cell shows a straight; every other mask has an exact piece.
                table[mask] = (RoadPieces[0].cell, 0);
                foreach ((Vector2Int cell, int pieceMask) in RoadPieces)
                {
                    int rotated = pieceMask;
                    for (int turns = 0; turns < 4; turns++)
                    {
                        if (rotated == mask)
                        {
                            table[mask] = (cell, turns);
                            goto Found;
                        }

                        rotated = QuarterTurn(rotated);
                    }
                }

                Found:
                ;
            }

            return table;
        }

        // One shader quarter turn (TransformAtlasUV) shows the atlas's N side at W, E at N, S at E and W at S.
        private static int QuarterTurn(int mask)
        {
            int turned = 0;
            turned |= (mask & NORTH) != 0 ? WEST : 0;
            turned |= (mask & EAST) != 0 ? NORTH : 0;
            turned |= (mask & SOUTH) != 0 ? EAST : 0;
            turned |= (mask & WEST) != 0 ? SOUTH : 0;
            return turned;
        }

        // Destroying a chunk's root destroys its buildings with it.
        private void Clear()
        {
            foreach (Chunk chunk in _chunks)
            {
                DestroyOwned(chunk.Root);
                DestroyOwned(chunk.Mesh);
            }

            _chunks.Clear();
            _buildings.Clear();
            DestroyOwned(_apron);
            DestroyOwned(_apronMesh);
            _apron = null;
            _apronMesh = null;
            SeaOutward = Vector2Int.zero;
            _builtSize = Vector2Int.zero;
        }

        private static void DestroyOwned(Object owned)
        {
            if (owned == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(owned);
            }
            else
            {
                DestroyImmediate(owned);
            }
        }

        #endregion
    }
}
