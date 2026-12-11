using System;
using System.Collections.Generic;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;
using System.IO;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crookedile.Editor
{
    /// <summary>
    /// The extra maps of one hero building model (city-generator.md, hero buildings), made from what the model already
    /// has so they line up with its UVs exactly: emission and specular masks keyed from the albedo's colours (window
    /// glass is a colour range in blobs of a size range, so a window colour on a whole roof is left out), and ambient
    /// occlusion baked from the mesh in Blender. Write Maps saves them beside the albedo as _Emission, _Specular and
    /// _Occlusion PNGs and puts the model's material on the Hero Building Lit shader with every map assigned; a normal
    /// map Tripo exported with the model is carried over.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Art/Hero Building Maps", fileName = "HeroBuildingMaps")]
    [Debuggable("Art")]
    public class HeroBuildingMaps : ScriptableObject
    {
        private const string HeroShader = "Crookedile/City/Hero Building Lit";
        private const string BlenderPathKey = "Crookedile.BlenderPath";
        private const string DefaultBlenderPath = @"C:\Program Files\Blender Foundation\Blender 4.2\blender.exe";

        /// <summary>One colour key: pixels in these HSV ranges, kept only in connected blobs of this size.</summary>
        [Serializable]
        public class MaskRule
        {
            [Tooltip("What this rule picks out, for your own reference.")]
            [SerializeField]
            private string _label = "Windows";

            public string Label => _label;

            [Tooltip("Hue range, 0-1 around the colour wheel (teal is about 0.42-0.56).")]
            [SerializeField, MinMaxSlider(0f, 1f, true)]
            private Vector2 _hue = new(0.42f, 0.56f);

            [Tooltip("Saturation range, 0 grey to 1 full colour.")]
            [SerializeField, MinMaxSlider(0f, 1f, true)]
            private Vector2 _saturation = new(0.35f, 1f);

            [Tooltip("Brightness range, 0 black to 1 full.")]
            [SerializeField, MinMaxSlider(0f, 1f, true)]
            private Vector2 _value = new(0f, 0.6f);

            [Tooltip(
                "Size of a connected blob of matching pixels, in percent of the texture. Small keeps windows and drops roofs and domes of the same colour."
            )]
            [SerializeField, MinMaxSlider(0f, 5f, true)]
            private Vector2 _blobPercent = new(0.0001f, 0.06f);

            [Tooltip(
                "Longest side over shortest side of a blob's bounds. Low keeps windows and glass panes and drops long thin trim and cladding stripes of the same colour."
            )]
            [SerializeField, Range(1f, 50f)]
            private float _maxStretch = 6f;

            public bool Matches(Color32 pixel)
            {
                Color.RGBToHSV(pixel, out float h, out float s, out float v);
                return h >= _hue.x && h <= _hue.y && s >= _saturation.x && s <= _saturation.y && v >= _value.x && v <= _value.y;
            }

            public bool Keeps(int blobPixels, int texturePixels, RectInt bounds)
            {
                float percent = 100f * blobPixels / texturePixels;
                float stretch = (float)Mathf.Max(bounds.width, bounds.height) / Mathf.Min(bounds.width, bounds.height);
                return percent >= _blobPercent.x && percent <= _blobPercent.y && stretch <= _maxStretch;
            }

        }

        [Tooltip("The hero building model (the FBX Tripo sent). Its first material gets the maps.")]
        [SerializeField, Required]
        private GameObject _model;

        [Tooltip("What glows at night (lit windows). Pixels any rule keeps are lit.")]
        [SerializeField, ListDrawerSettings(ListElementLabelName = nameof(MaskRule.Label))]
        private List<MaskRule> _emission = new() { new MaskRule() };

        [Tooltip("What catches a sun highlight (glass). Pixels any rule keeps shine.")]
        [SerializeField, ListDrawerSettings(ListElementLabelName = nameof(MaskRule.Label))]
        private List<MaskRule> _specular = new() { new MaskRule() };

        [ShowInInspector, PreviewField(256, ObjectFieldAlignment.Left), ReadOnly, HideLabel, HorizontalGroup("Preview")]
        [Title("Emission preview (yellow)")]
        private Texture2D _emissionPreview;

        [ShowInInspector, PreviewField(256, ObjectFieldAlignment.Left), ReadOnly, HideLabel, HorizontalGroup("Preview")]
        [Title("Specular preview (cyan)")]
        private Texture2D _specularPreview;

        [ShowInInspector, Sirenix.OdinInspector.FilePath(AbsolutePath = true, Extensions = "exe")]
        [Tooltip("Blender, for the occlusion bake. Stored on this machine only.")]
        private string BlenderPath
        {
            get => EditorPrefs.GetString(BlenderPathKey, DefaultBlenderPath);
            set => EditorPrefs.SetString(BlenderPathKey, value);
        }

        public GameObject Model
        {
            get => _model;
            set => _model = value;
        }

        [Button(ButtonSizes.Medium), ButtonGroup("Actions")]
        private void Preview()
        {
            if (!TryReadAlbedo(out Color32[] pixels, out int width, out int height))
            {
                return;
            }

            DestroyImmediate(_emissionPreview);
            DestroyImmediate(_specularPreview);
            _emissionPreview = Overlay(pixels, Mask(pixels, width, height, _emission), width, height, new Color32(255, 230, 60, 255));
            _specularPreview = Overlay(pixels, Mask(pixels, width, height, _specular), width, height, new Color32(60, 230, 255, 255));
        }

        [Button(ButtonSizes.Medium), ButtonGroup("Actions")]
        private void WriteMaps()
        {
            if (!TryReadAlbedo(out Color32[] pixels, out int width, out int height))
            {
                return;
            }

            string stem = AlbedoStem();
            string emission = WriteMask($"{stem}_Emission.png", Mask(pixels, width, height, _emission), width, height);
            string specular = WriteMask($"{stem}_Specular.png", Mask(pixels, width, height, _specular), width, height);
            string occlusion = $"{stem}_Occlusion.png";
            AssignMaps(emission, specular, File.Exists(occlusion) ? occlusion : null);
            Preview();
        }

        [Button(ButtonSizes.Medium), ButtonGroup("Actions")]
        private void BakeOcclusion()
        {
            Material material = ModelMaterial();
            if (material == null || !TryReadAlbedo(out _, out int width, out _))
            {
                return;
            }

            if (!File.Exists(BlenderPath))
            {
                EditorUtility.DisplayDialog("Bake occlusion", $"Blender not found at {BlenderPath}. Set Blender Path.", "OK");
                return;
            }

            string model = Path.GetFullPath(AssetDatabase.GetAssetPath(_model));
            string target = $"{AlbedoStem()}_Occlusion.png";
            string script = Path.GetFullPath("Assets/Scripts/Editor/ConceptPrompts/HeroBakeOcclusion.py");
            var start = new ProcessStartInfo(
                BlenderPath,
                $"-b --factory-startup -P \"{script}\" -- \"{model}\" \"{Path.GetFullPath(target)}\" {width}"
            )
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            try
            {
                EditorUtility.DisplayProgressBar("Bake occlusion", "Blender is baking ambient occlusion...", 0.5f);
                using Process blender = Process.Start(start);
                string log = blender.StandardOutput.ReadToEnd() + blender.StandardError.ReadToEnd();
                blender.WaitForExit();
                if (!File.Exists(target))
                {
                    GameLogger.LogError<HeroBuildingMaps>($"Occlusion bake wrote nothing. Blender said:\n{log}", this);
                    return;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.ImportAsset(target);
            MakeLinear(target);
            material.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(target));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        // Pixels any rule keeps: per rule, matching pixels flood-filled into 4-connected blobs, each blob kept when its
        // size and stretch are in the rule's range.
        private static bool[] Mask(Color32[] pixels, int width, int height, List<MaskRule> rules)
        {
            var mask = new bool[pixels.Length];
            var match = new bool[pixels.Length];
            var seen = new bool[pixels.Length];
            var blob = new List<int>();
            var queue = new Queue<int>();
            foreach (MaskRule rule in rules)
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    match[i] = rule.Matches(pixels[i]);
                    seen[i] = false;
                }

                for (int start = 0; start < pixels.Length; start++)
                {
                    if (!match[start] || seen[start])
                    {
                        continue;
                    }

                    blob.Clear();
                    int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                    seen[start] = true;
                    queue.Enqueue(start);
                    while (queue.Count > 0)
                    {
                        int i = queue.Dequeue();
                        blob.Add(i);
                        int x = i % width;
                        int y = i / width;
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y);
                        maxY = Mathf.Max(maxY, y);
                        Visit(i - 1, x > 0);
                        Visit(i + 1, x < width - 1);
                        Visit(i - width, i >= width);
                        Visit(i + width, i + width < pixels.Length);
                    }

                    var bounds = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                    if (rule.Keeps(blob.Count, pixels.Length, bounds))
                    {
                        foreach (int i in blob)
                        {
                            mask[i] = true;
                        }
                    }
                }
            }

            return mask;

            void Visit(int i, bool inside)
            {
                if (inside && match[i] && !seen[i])
                {
                    seen[i] = true;
                    queue.Enqueue(i);
                }
            }
        }

        private static Texture2D Overlay(Color32[] pixels, bool[] mask, int width, int height, Color32 mark)
        {
            var preview = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var shaded = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                shaded[i] = mask[i] ? mark : new Color32((byte)(p.r * 0.4f), (byte)(p.g * 0.4f), (byte)(p.b * 0.4f), 255);
            }

            preview.SetPixels32(shaded);
            preview.Apply();
            return preview;
        }

        private static string WriteMask(string path, bool[] mask, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var values = new Color32[mask.Length];
            for (int i = 0; i < mask.Length; i++)
            {
                byte v = mask[i] ? (byte)255 : (byte)0;
                values[i] = new Color32(v, v, v, 255);
            }

            texture.SetPixels32(values);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            MakeLinear(path);
            return path;
        }

        // Masks are data, not colour.
        private static void MakeLinear(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }
        }

        private void AssignMaps(string emission, string specular, string occlusion)
        {
            Material material = ModelMaterial();
            if (material == null)
            {
                return;
            }

            // Tripo's normal map sits on the Lit shader's _BumpMap; read it before the shader changes.
            Texture normal = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
            Texture albedo = material.mainTexture;
            if (material.shader.name != HeroShader)
            {
                material.shader = Shader.Find(HeroShader);
            }

            material.mainTexture = albedo;
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emission));
            material.SetTexture("_SpecularMap", AssetDatabase.LoadAssetAtPath<Texture2D>(specular));
            if (occlusion != null)
            {
                material.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(occlusion));
            }

            if (normal != null)
            {
                material.SetTexture("_NormalMap", normal);
            }

            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        private Material ModelMaterial()
        {
            Renderer renderer = _model != null ? _model.GetComponentInChildren<Renderer>() : null;
            if (renderer == null || renderer.sharedMaterial == null)
            {
                EditorUtility.DisplayDialog("Hero building maps", "Set a model with a material first.", "OK");
                return null;
            }

            return renderer.sharedMaterial;
        }

        private string AlbedoStem()
        {
            string path = AssetDatabase.GetAssetPath(ModelMaterial().mainTexture);
            return $"{Path.GetDirectoryName(path)}/{Path.GetFileNameWithoutExtension(path)}".Replace('\\', '/').Replace("_basecolor", "");
        }

        // Read from the file, so the albedo's import settings (not readable, compressed) don't matter.
        private bool TryReadAlbedo(out Color32[] pixels, out int width, out int height)
        {
            pixels = null;
            width = height = 0;
            Material material = ModelMaterial();
            Object albedo = material != null ? material.mainTexture : null;
            if (albedo == null)
            {
                EditorUtility.DisplayDialog("Hero building maps", "The model's material has no albedo texture.", "OK");
                return false;
            }

            var texture = new Texture2D(2, 2);
            bool read = texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(albedo)));
            if (read)
            {
                pixels = texture.GetPixels32();
                width = texture.width;
                height = texture.height;
            }

            DestroyImmediate(texture);
            return read;
        }
    }
}
