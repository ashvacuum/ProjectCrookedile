using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Editor
{
    /// <summary>
    /// Every concept-art prompt in the <see cref="ConceptPromptKit"/>, one per subject, for the
    /// style and view picked at the top, each with a Copy button to paste into ChatGPT. Files
    /// dropped on a subject (ChatGPT images, the Tripo model) are copied into
    /// <see cref="ConceptRoot"/>/&lt;subject&gt; and filed on that subject's take for the current
    /// style and view. Subjects are grouped by category. A turnaround sheet on a take splits into
    /// the separate views Tripo's multi-view input wants.
    /// </summary>
    public class ConceptPromptWindow : EditorWindow
    {
        private const string KitPath = "Assets/Art/AI/ConceptPromptKit.asset";
        private const string ConceptRoot = "Assets/Art/AI/Concepts";
        private const float Thumb = 72;
        private static readonly string[] SheetViews = { "front", "left", "back", "right" };

        private ConceptPromptKit _kit;
        private int _style;
        private int _view;
        private string _custom = "";
        private Vector2 _scroll;
        private GUIStyle _wrap;
        private readonly HashSet<string> _collapsed = new();

        [MenuItem("Crookedile/Art/Concept Prompts")]
        private static void Open() => GetWindow<ConceptPromptWindow>("Concept Prompts");

        private void OnGUI()
        {
            if (_kit == null)
                _kit = FindOrCreateKit();
            _wrap ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };

            using (new EditorGUILayout.HorizontalScope())
            {
                _kit = (ConceptPromptKit)EditorGUILayout.ObjectField("Kit", _kit, typeof(ConceptPromptKit), false);
                if (GUILayout.Button("Edit kit", GUILayout.Width(70)))
                    Selection.activeObject = _kit;
            }
            if (_kit == null || _kit.Styles.Count == 0 || _kit.Views.Count == 0)
            {
                EditorGUILayout.HelpBox("The kit needs at least one style and one view.", MessageType.Warning);
                return;
            }

            _style = EditorGUILayout.Popup("Style", Mathf.Min(_style, _kit.Styles.Count - 1), Names(_kit.Styles));
            _view = EditorGUILayout.Popup("View", Mathf.Min(_view, _kit.Views.Count - 1), Names(_kit.Views));
            var style = _kit.Styles[_style];
            var view = _kit.Views[_view];

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            foreach (var category in _kit.Subjects.GroupBy(s => s.Category))
            {
                var open = !_collapsed.Contains(category.Key);
                if (EditorGUILayout.Foldout(open, $"{category.Key} ({category.Count()})", true, EditorStyles.foldoutHeader) != open)
                {
                    if (open)
                        _collapsed.Add(category.Key);
                    else
                        _collapsed.Remove(category.Key);
                }
                if (!open)
                    continue;
                foreach (var subject in category)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        PromptRow(subject.Name, ConceptPromptKit.Compose(style, view, subject.Text));
                        Takes(subject);
                        DropZone(subject, style.Name, view.Name);
                    }
                }
            }

            EditorGUILayout.Space();
            _custom = EditorGUILayout.TextField("Custom subject", _custom);
            if (!string.IsNullOrWhiteSpace(_custom))
                PromptRow("Custom (add it to the kit to file results)", ConceptPromptKit.Compose(style, view, _custom));


            EditorGUILayout.EndScrollView();
        }

        private void PromptRow(string label, string prompt)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                if (GUILayout.Button("Copy", GUILayout.Width(60)))
                {
                    EditorGUIUtility.systemCopyBuffer = prompt;
                    ShowNotification(new GUIContent($"Copied {label}"), 1);
                }
            }
            EditorGUILayout.SelectableLabel(
                prompt,
                _wrap,
                GUILayout.Height(_wrap.CalcHeight(new GUIContent(prompt), position.width - 40))
            );
        }

        private void Takes(ConceptPromptKit.Subject subject)
        {
            foreach (var take in subject.Takes)
            {
                EditorGUILayout.LabelField($"{take.Style} / {take.View}", EditorStyles.miniBoldLabel);
                var sheet = _kit.Views.FirstOrDefault(v => v.Name == take.View && v.IsSheet);
                Texture2D toSplit = null;
                using (new EditorGUILayout.HorizontalScope())
                {
                    foreach (var tex in take.Concepts.Where(t => t != null))
                    {
                        using (new EditorGUILayout.VerticalScope(GUILayout.Width(Thumb)))
                        {
                            if (GUILayout.Button(tex, GUILayout.Width(Thumb), GUILayout.Height(Thumb)))
                                EditorGUIUtility.PingObject(tex);
                            if (
                                sheet != null
                                && GUILayout.Button(new GUIContent("Split", "Cut this turnaround sheet into one PNG per view for Tripo"), EditorStyles.miniButton)
                            )
                                toSplit = tex;
                        }
                    }
                    GUILayout.FlexibleSpace();
                }
                if (toSplit != null)
                {
                    var views = SplitSheet(toSplit, sheet.SheetColumns, sheet.SheetRows);
                    Undo.RecordObject(_kit, "Split turnaround sheet");
                    take.Concepts.InsertRange(take.Concepts.IndexOf(toSplit) + 1, views.Where(v => !take.Concepts.Contains(v)));
                    EditorUtility.SetDirty(_kit);
                    AssetDatabase.SaveAssets();
                    GUIUtility.ExitGUI();
                }
                EditorGUI.BeginChangeCheck();
                Object model;
                using (new EditorGUILayout.HorizontalScope())
                {
                    model = EditorGUILayout.ObjectField("Model", take.Model, typeof(Object), false);
                    using (new EditorGUI.DisabledScope(take.Model is not GameObject))
                    {
                        if (GUILayout.Button(new GUIContent("Maps", "Emission, specular and occlusion maps for this model"), GUILayout.Width(50)))
                        {
                            Selection.activeObject = HeroMaps((GameObject)take.Model);
                        }
                    }
                }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_kit, "Set concept model");
                    take.Model = model;
                    EditorUtility.SetDirty(_kit);
                }
            }
        }

        private void DropZone(ConceptPromptKit.Subject subject, string style, string view)
        {
            var rect = GUILayoutUtility.GetRect(0, 28, GUILayout.ExpandWidth(true));
            GUI.Box(rect, $"Drop ChatGPT images / Tripo model here ({style} / {view})", EditorStyles.helpBox);

            var e = Event.current;
            if (!rect.Contains(e.mousePosition) || (e.type != EventType.DragUpdated && e.type != EventType.DragPerform))
                return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (e.type != EventType.DragPerform)
                return;
            DragAndDrop.AcceptDrag();
            e.Use();

            var assets = DragAndDrop.paths.Select(p => Import(p, subject.Name)).Where(a => a != null).ToList();
            if (assets.Count == 0)
                return;

            Undo.RecordObject(_kit, "File concept results");
            var take = subject.Takes.LastOrDefault(t => t.Style == style && t.View == view);
            if (take == null)
                subject.Takes.Add(take = new ConceptPromptKit.Take(style, view));
            foreach (var asset in assets)
            {
                if (asset is Texture2D tex)
                    take.Concepts.Add(tex);
                else
                    take.Model = asset;
            }
            EditorUtility.SetDirty(_kit);
            AssetDatabase.SaveAssets();
            GUIUtility.ExitGUI(); // the layout pass drew this subject without the new take
        }

        /// <summary>A project asset as is; a file from outside the project is copied into the subject's folder first.</summary>
        private static Object Import(string path, string subjectName)
        {
            path = path.Replace('\\', '/');
            if (!path.StartsWith("Assets/"))
            {
                var folder = $"{ConceptRoot}/{string.Concat(subjectName.Split(Path.GetInvalidFileNameChars()))}";
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                    AssetDatabase.Refresh();
                }
                var target = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{Path.GetFileName(path)}");
                File.Copy(path, target);
                AssetDatabase.ImportAsset(target);
                path = target;
            }
            return AssetDatabase.LoadMainAssetAtPath(path);
        }

        /// <summary>
        /// Cuts a turnaround sheet of equal cells into &lt;sheet&gt;_front/_left/_back/_right PNGs beside
        /// it, cells read left to right, top to bottom in that order, overwriting earlier splits.
        /// </summary>
        private static List<Texture2D> SplitSheet(Texture2D sheet, int columns, int rows)
        {
            var path = AssetDatabase.GetAssetPath(sheet);
            var src = new Texture2D(2, 2);
            if (!src.LoadImage(File.ReadAllBytes(path)))
            {
                DestroyImmediate(src);
                EditorUtility.DisplayDialog("Split", $"Could not read {path}. Save it as PNG or JPG.", "OK");
                return new List<Texture2D>();
            }
            int w = src.width / columns, h = src.height / rows;
            var inset = Mathf.RoundToInt(Mathf.Min(w, h) * 0.02f); // drops the divider lines

            var stem = $"{Path.GetDirectoryName(path)}/{Path.GetFileNameWithoutExtension(path)}".Replace('\\', '/');
            var results = new List<Texture2D>();
            for (var i = 0; i < Mathf.Min(columns * rows, SheetViews.Length); i++)
            {
                var view = SheetViews[i];
                int x = i % columns * w, y = src.height - (i / columns + 1) * h; // pixel rows count from the bottom
                var cut = new Texture2D(w - 2 * inset, h - 2 * inset, TextureFormat.RGBA32, false);
                cut.SetPixels(src.GetPixels(x + inset, y + inset, cut.width, cut.height));
                var target = $"{stem}_{view}.png";
                File.WriteAllBytes(target, cut.EncodeToPNG());
                DestroyImmediate(cut);
                AssetDatabase.ImportAsset(target);
                results.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(target));
            }
            DestroyImmediate(src);
            return results;
        }

        // The model's HeroBuildingMaps, made beside the model the first time.
        private static HeroBuildingMaps HeroMaps(GameObject model)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(HeroBuildingMaps)))
            {
                var maps = AssetDatabase.LoadAssetAtPath<HeroBuildingMaps>(AssetDatabase.GUIDToAssetPath(guid));
                if (maps != null && maps.Model == model)
                {
                    return maps;
                }
            }

            var created = CreateInstance<HeroBuildingMaps>();
            created.Model = model;
            string path = AssetDatabase.GetAssetPath(model);
            AssetDatabase.CreateAsset(created, $"{Path.GetDirectoryName(path)}/{Path.GetFileNameWithoutExtension(path)}_Maps.asset".Replace('\\', '/'));
            return created;
        }

        private static string[] Names<T>(IReadOnlyList<T> parts)
            where T : ConceptPromptKit.Part => parts.Select(p => p.Name).ToArray();

        private static ConceptPromptKit FindOrCreateKit()
        {
            var guid = AssetDatabase.FindAssets("t:" + nameof(ConceptPromptKit)).FirstOrDefault();
            if (guid != null)
                return AssetDatabase.LoadAssetAtPath<ConceptPromptKit>(AssetDatabase.GUIDToAssetPath(guid));
            var kit = CreateInstance<ConceptPromptKit>();
            AssetDatabase.CreateAsset(kit, KitPath);
            return kit;
        }
    }
}
