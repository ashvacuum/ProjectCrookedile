using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crookedile.Editor
{
    /// <summary>
    /// The modular prompt kit for concept art (ChatGPT) that is turned into 3D (Tripo). A prompt is
    /// style + subject + view + the style's negative. The turnaround-sheet view gets every side Tripo
    /// needs from one generation. Add a piece by adding a list entry. <see cref="ConceptPromptWindow"/> shows them.
    /// The defaults below seed a new asset; after that the asset is the source of truth.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Art/Concept Prompt Kit", fileName = "ConceptPromptKit")]
    public class ConceptPromptKit : ScriptableObject
    {
        [Serializable]
        public class Part
        {
            [Tooltip("Short name shown in the prompt window.")]
            [SerializeField]
            private string _name;

            [Tooltip("The prompt text this part contributes.")]
            [SerializeField, TextArea(2, 8)]
            private string _text;

            [Tooltip("Styles only: appended at the end of the prompt (things the image must not be).")]
            [SerializeField, TextArea(1, 3)]
            private string _negative;

            [Tooltip("Views only: columns of a turnaround sheet, 0 if the view is a single image. Cells read left to right, top to bottom as front, left, back, right.")]
            [SerializeField, Min(0)]
            private int _sheetColumns;

            [Tooltip("Views only: rows of a turnaround sheet.")]
            [SerializeField, Min(0)]
            private int _sheetRows;

            public string Name => _name;
            public string Text => _text;
            public string Negative => _negative;
            public int SheetColumns => _sheetColumns;
            public int SheetRows => _sheetRows;
            public bool IsSheet => _sheetColumns * _sheetRows > 1;

            public Part(string name, string text, string negative = "", int sheetColumns = 0, int sheetRows = 0)
            {
                _name = name;
                _text = text;
                _negative = negative;
                _sheetColumns = sheetColumns;
                _sheetRows = sheetRows;
            }
        }

        /// <summary>A subject plus everything generated for it, one take per style and view tried.</summary>
        [Serializable]
        public class Subject : Part
        {
            [Tooltip("Section the window files this subject under, e.g. Characters, Wearables, Hand props. Any text; new names make new sections.")]
            [SerializeField]
            private string _category;

            [Tooltip("Results for this subject: concept images pasted from ChatGPT and the model from Tripo.")]
            [SerializeField]
            private List<Take> _takes = new();

            public string Category => string.IsNullOrWhiteSpace(_category) ? "Uncategorized" : _category;
            public List<Take> Takes => _takes;

            public Subject(string category, string name, string text)
                : base(name, text) => _category = category;
        }

        /// <summary>What one style + view produced: the ChatGPT images and the Tripo model made from them.</summary>
        [Serializable]
        public class Take
        {
            [Tooltip("Style name the concepts were prompted with.")]
            [SerializeField]
            private string _style;

            [Tooltip("View name the concepts were prompted with.")]
            [SerializeField]
            private string _view;

            [Tooltip("Concept images from ChatGPT: the turnaround sheet and the views split from it.")]
            [SerializeField]
            private List<Texture2D> _concepts = new();

            [Tooltip("The model Tripo made from the concepts (GLB via glTFast, or FBX/OBJ).")]
            [SerializeField]
            private UnityEngine.Object _model;

            [Tooltip("What worked, what to try next.")]
            [SerializeField, TextArea(1, 4)]
            private string _notes;

            public string Style => _style;
            public string View => _view;
            public List<Texture2D> Concepts => _concepts;
            public UnityEngine.Object Model
            {
                get => _model;
                set => _model = value;
            }

            public Take(string style, string view)
            {
                _style = style;
                _view = view;
            }
        }

        [Tooltip("The look. Its negative goes last in the prompt.")]
        [SerializeField]
        private List<Part> _styles = new()
        {
            new(
                "Art bible (hand-drawn)",
                "Hand-drawn 2D: confident thick ink outlines with varied weight, characters drawn like an animated cartoon with strong expressive acting and clear silhouettes. Rounded, appealing anthropomorphic animals with a sly satirical edge: likeable on the surface, shady underneath. Warm lighting, rich but slightly muted colour: mustard, teal, brick red, cream, olive. Filipino political satire.",
                "NOT photoreal, NOT anime, NOT flat vector, NOT grimdark."
            ),
            new(
                "Toon 3D",
                "Stylized 3D toon character render, cel-shaded with soft two-tone shading, clean readable shapes, chunky appealing proportions like a premium animated feature. Rounded anthropomorphic animals with a sly satirical edge. Rich but slightly muted colour: mustard, teal, brick red, cream, olive. Filipino political satire.",
                "NOT photoreal, NOT anime, NOT grimdark, no outlines baked into the colour."
            ),
            new(
                "Toon 3D (buildings and props)",
                "Stylized 3D toon render, cel-shaded with soft two-tone shading, clean readable shapes, chunky simplified proportions like a premium animated feature. Rich but slightly muted colour: mustard, teal, brick red, cream, olive. Filipino political satire.",
                "NOT photoreal, NOT anime, NOT grimdark, no outlines baked into the colour."
            ),
            new(
                "Clay",
                "Smooth stylized clay sculpt render, matte material, simple hand-painted colour, chunky appealing forms, mustard, teal, brick red, cream, olive palette. Filipino political satire.",
                "NOT photoreal, NOT glossy, NOT grimdark."
            ),
        };

        [Tooltip("Framing that makes an image Tripo-ready: one subject, plain background, no cast shadow.")]
        [SerializeField]
        private List<Part> _views = new()
        {
            new(
                "Turnaround sheet (front / side / back)",
                "A wide landscape turnaround sheet of exactly one subject drawn three times side by side in one row, in three equal columns separated by thin straight vertical lines. Left column: front view. Middle column: left side view in profile. Right column: back view. Identical design, colours, proportions, scale and neutral pose in every column (characters standing upright in an A-pose with arms slightly away from the body; objects upright in their natural resting orientation with no base or floor), each one whole and centered in its column with margin, all standing on the same baseline, orthographic eye-level camera. Plain flat light-grey background, even flat lighting, no cast shadow, no labels, no text.",
                sheetColumns: 3,
                sheetRows: 1
            ),
            new(
                "Turnaround sheet (front / left / back / right, 2x2)",
                FourViewSheet,
                sheetColumns: 2,
                sheetRows: 2
            ),
            new(
                "Character (A-pose front)",
                "Exactly one character, full body head to feet, standing in a neutral A-pose with arms slightly away from the body and fingers apart, legs apart, facing the camera straight on. Orthographic front view, eye-level camera, centered, whole figure in frame with margin. Plain flat light-grey background, even flat lighting, no cast shadow, no props, no text."
            ),
            new(
                "Character (3/4)",
                "Exactly one character, full body head to feet, relaxed neutral standing pose, three-quarter front view, eye-level camera, centered with margin. Plain flat light-grey background, even flat lighting, no cast shadow, no text."
            ),
            new(
                "Prop",
                "Exactly one object, isolated, three-quarter view from slightly above, centered with margin, entire object in frame. Plain flat light-grey background, even flat lighting, no cast shadow, no text, no hands."
            ),
            new(
                "Building",
                "Exactly one standalone building, isolated with no street, ground or neighbours, three-quarter view from slightly above, entire building in frame with margin. Plain flat light-grey background, even flat lighting, no cast shadow, no people, no legible text."
            ),
            new(
                "Hero building (game angle)",
                "Exactly one standalone landmark building, isolated, with no street, ground, cars, trees or neighbours. Seen from its front-left corner at a three-quarter angle with the camera 30 degrees above, orthographic with no perspective so vertical lines stay vertical: the front wall, one side wall and the roof all show. Bold readable silhouette, chunky simplified forms, entire building in frame with margin. Plain flat light-grey background, even flat lighting from the front, no cast shadow, no people, no legible text or logos."
            ),
            new(
                "Kit piece",
                "Exactly one isolated game-asset kit piece, upright in its natural resting orientation, real-world proportions, no base, no floor, no stand, nothing attached that is not part of the piece. Three-quarter view from slightly above, centered with margin, whole piece in frame. Simple clean readable shapes. Plain flat light-grey background, even flat lighting, no cast shadow, no text, no hands."
            ),
        };

        [Tooltip("What to draw. Each gets its own prompt in the window.")]
        [SerializeField]
        private List<Subject> _subjects = new()
        {
            new("Characters", "Croc", "a heavy-set older crocodile politician, deadpan expression, plain cream barong tagalog, dark slacks, polished shoes"),
            new("Characters", "Faith Leader", "a serene goat televangelist-politician in white robes with a gold sash, hands open in blessing"),
            new("Characters", "Nepo Baby", "a young pampered pig heir in designer streetwear and gold chains, sunglasses pushed up on the head"),
            new("Characters", "Celebrity", "a glamorous peacock showbiz celebrity-turned-candidate in a sequined jacket, camera-ready smile"),
            new("Wearables", "Campaign sash", "a satin campaign sash in teal with a mustard trim and a blank badge"),
            new("Wearables", "Aviator sunglasses", "gold-framed aviator sunglasses with dark lenses"),
            new("Hand props", "Microphone", "a dented handheld stage microphone with a short cable stub"),
            new("Hand props", "Megaphone", "a battered cream and brick-red plastic megaphone"),
            new("Set dressing", "Podium", "a wooden campaign podium with a dented microphone and a faded party seal on the front"),
            new("Set dressing", "Monobloc chair", "a white plastic monobloc chair, slightly scuffed"),
            new("Set dressing", "Tarpaulin banner", "a sagging vinyl campaign tarpaulin banner on two bamboo poles, smiling candidate photo, no legible text"),
            new("Hero buildings", "Capitol", Capitol),
            new("Hero buildings", "Mall", "a sprawling Filipino reclamation-area shopping mall: a huge boxy concrete and glass block with a curved glass entrance atrium, a giant blank rooftop sign panel, rows of rooftop air-conditioning units and a water tank, a multi-level parking ramp on one side, big blank banner panels on the walls, cream and teal cladding with mustard accents"),
            new("Buildings", "Sari-sari store", "a small Filipino sari-sari corner store with a painted wooden front, grilled service window and tin roof"),
        };

        private const string Capitol =
            "a grand Filipino provincial capitol modelled on the Cebu Provincial Capitol: a symmetrical white neoclassical government building with a tall central dome rising above the entrance, a projecting front portico of tall columns under a triangular pediment with a sculpted relief, a wide flight of front steps, and long two-storey wings on either side with rows of tall windows between pilasters. Cream and white walls, a teal-grey dome, mustard trim. Chunky simplified forms";

        private const string FourViewSheet =
            "A turnaround sheet of exactly one subject drawn four times in a 2x2 grid of four equal quadrants separated by thin straight lines. Top-left: front view. Top-right: left side view. Bottom-left: back view. Bottom-right: right side view. Every view is straight-on and orthographic with no perspective, camera level with the middle of the subject, so vertical lines stay vertical. Identical design, colours, proportions and scale in every quadrant, each one whole and centered in its quadrant with margin, all on the same baseline, isolated with no street, ground, trees, cars or people. Plain flat light-grey background, even flat lighting, no cast shadow, no labels, no text.";

        public IReadOnlyList<Part> Styles => _styles;
        public IReadOnlyList<Part> Views => _views;
        public IReadOnlyList<Subject> Subjects => _subjects;

        public static string Compose(Part style, Part view, string subject) =>
            $"{style.Text}\n\nSubject: {subject}.\n\n{view.Text}\n\n{style.Negative}".Trim();
    }
}
