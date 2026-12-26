using System.Collections.Generic;
using System.Linq;
using TMPro;
using UniCore.Transition;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using SafeArea = UniCore.Layout.SafeArea;

namespace Hamster.EditorTools
{
    // 장면을 만드는 코드가 함께 쓰는 화면 조각: 판, 카드, 글자, 버튼
    public static class UiKit
    {
        private const string SpriteFolder = "Assets/Sprites/";
        private const string FontFolder = "Assets/Fonts/";

        // 도트 하나가 기준 화면의 4픽셀이 되는 배율
        private const float PanelDots = 100f / 60f / 4f;

        // 장면에 쓴 글자. 글꼴 자산에 미리 그려 두어 실행 중에 새로 그리지 않는다
        private static readonly HashSet<char> Letters = new HashSet<char>();

        private static TMP_FontAsset _font;
        private static Sprite _round;

        // 카메라 앞에 뜨는 화면. 크기는 1080x1920을 기준으로 맞춘다
        public static GameObject Screen(Camera camera)
        {
            _round = RoundSprite();
            _font = Font();
            Letters.Clear();
            var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return root;
        }

        // 창 뒤를 노치까지 어둡게 덮고 뒤쪽 버튼을 막는다
        public static GameObject Dim(Transform parent)
        {
            Image dim = Panel("Dim", parent, new Color32(0x4a, 0x34, 0x28, 0xa0), Vector2.zero, Vector2.zero);
            dim.sprite = null;
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            return dim.gameObject;
        }

        // 노치와 시스템 막대를 뺀 자리
        public static RectTransform Safe(Transform parent)
        {
            RectTransform safe = Rect("Safe Area", parent, Vector2.zero, Vector2.zero);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }

        // Jua.ttf가 있으면 글꼴 자산을 만든다. 없으면 TextMeshPro의 기본 글꼴로 남는다
        public static TMP_FontAsset Font()
        {
            var made = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "Jua SDF.asset");
            if (made != null)
            {
                return made;
            }

            var file = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + "Jua.ttf");
            if (file == null)
            {
                return null;
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                file, 72, 8, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
            AssetDatabase.CreateAsset(font, FontFolder + "Jua SDF.asset");
            font.atlasTexture.name = "Jua SDF Atlas";
            font.material.name = "Jua SDF Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);

            // 빌드할 때 미리 그려 둔 글자를 지우지 않게 한다
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        // 장면의 글자와 실행 중에 나오는 글자(more)를 글꼴 자산에 더한다. 장면을 저장하기 전에 부른다
        public static void SaveLetters(string more)
        {
            if (_font == null)
            {
                return;
            }

            Letters.UnionWith(more);
            string letters = string.Concat(Letters);
            _font.TryAddCharacters(letters);
            if (!_font.HasCharacters(letters, out List<char> missing))
            {
                Debug.LogError("UI font has no " + string.Concat(missing));
            }
            EditorUtility.SetDirty(_font);
        }

        private static Sprite RoundSprite()
        {
            string path = SpriteFolder + "Board/round.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.spriteBorder == Vector4.zero)
            {
                importer.spriteBorder = new Vector4(10f, 10f, 10f, 10f);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // 판을 떨어뜨리는 자리를 가리지 않게, 눌리는 것만 raycastTarget을 켠다
        public static Image Panel(string name, Transform parent, Color color, Vector2 position, Vector2 size)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = _round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = PanelDots;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // 갈색 테두리를 두른 크림색 판
        public static Transform Card(string name, Transform parent, Vector2 position, Vector2 size)
        {
            Image edge = Panel(name, parent, Hex(0xbc8967), position, size);
            Image face = Panel("Face", edge.transform, Hex(0xfff8ea), Vector2.zero, Vector2.zero);
            Stretch(face.rectTransform);
            face.rectTransform.offsetMin = new Vector2(8f, 8f);
            face.rectTransform.offsetMax = new Vector2(-8f, -8f);
            return edge.transform;
        }

        public static TMP_Text Label(string name, Transform parent, string text, float size, Vector2 position,
            Vector2 box)
        {
            var label = Rect(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                label.font = _font;
            }

            Letters.UnionWith(text);
            label.text = text;
            label.fontSize = size;
            label.fontSizeMax = size;
            label.fontSizeMin = 24f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Hex(0x5c4433);
            label.raycastTarget = false;
            return label;
        }

        public static Button Press(string name, Transform parent, string text, float size, int color, Vector2 position,
            Vector2 box)
        {
            Image face = Panel(name, parent, Hex(color), position, box);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            if (text.Length > 0)
            {
                TMP_Text label = Label("Text", face.transform, text, size, Vector2.zero, box - new Vector2(40f, 40f));
                label.color = Hex(0xfff8ea);
            }
            return button;
        }

        // 장면이 바뀌는 동안 화면을 덮는 것
        public static ScreenTransition SceneCover()
        {
            const string path = "Assets/Prefabs/SceneCover.prefab";
            var saved = AssetDatabase.LoadAssetAtPath<ScreenTransition>(path);
            if (saved != null)
            {
                return saved;
            }

            var root = new GameObject("Scene Cover");
            var cover = root.AddComponent<ScreenTransition>();
            var serialized = new SerializedObject(cover);
            serialized.FindProperty("_coverColor").colorValue = Hex(0x4a3428);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ScreenTransition>();
        }

        // 게임은 하숙집에서 시작하므로 first면 맨 앞에 넣는다
        public static void AddToBuild(string scenePath, bool first = false)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(scene => scene.path != scenePath))
            {
                scenes.Insert(first ? 0 : scenes.Count, new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        public static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
