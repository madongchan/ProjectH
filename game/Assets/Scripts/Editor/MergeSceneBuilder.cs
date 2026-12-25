using System.Linq;
using Hamster.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using SafeArea = UniCore.Layout.SafeArea;

namespace Hamster.EditorTools
{
    // 합치기 장면, 동전 프리팹, 설정 자산을 만들어 저장한다
    public static class MergeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Merge.unity";
        private const string SpriteFolder = "Assets/Sprites/";
        private const string MaterialFolder = "Assets/Materials/";
        private const string PrefabFolder = "Assets/Prefabs/";
        private const string DataFolder = "Assets/Data/";

        // 도트 하나가 기준 화면의 4픽셀이 되는 배율
        private const float PanelDots = 100f / 60f / 4f;
        private const string FontFolder = "Assets/Fonts/";

        // 화면에 지금 쓰는 글자. 글꼴 자산에 미리 그려 두고, 새 글자는 실행 중에 더해진다
        private const string UsedLetters = "0123456789, 점수다음시하기";

        private static TMP_FontAsset _font;
        private static Sprite _pixel;
        private static Sprite _round;
        private static PhysicsMaterial2D _material;

        [MenuItem("Hamster/Build Merge Scene")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            System.IO.Directory.CreateDirectory(MaterialFolder);
            System.IO.Directory.CreateDirectory(PrefabFolder);
            System.IO.Directory.CreateDirectory(DataFolder);
            AssetDatabase.Refresh();
            _pixel = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Board/pixel.png");

            // 손으로 맞춘 값이 사라지지 않게 설정, 프리팹, 물리 재질은 없을 때만 만든다
            _material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialFolder + "Coin.physicsMaterial2D");
            if (_material == null)
            {
                _material = new PhysicsMaterial2D("Coin") { bounciness = 0.1f, friction = 0.5f };
                AssetDatabase.CreateAsset(_material, MaterialFolder + "Coin.physicsMaterial2D");
            }

            var config = AssetDatabase.LoadAssetAtPath<MergeConfigAsset>(DataFolder + "MergeConfig.asset");
            if (config == null)
            {
                config = CreateConfig();
            }

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "Coin.prefab");
            Coin prefab = saved != null ? saved.GetComponent<Coin>() : CoinPrefab();

            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0.25f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex(0xe8d4ad);

            // 벽은 빠른 동전이 뚫지 못하게 두껍게, 넘어가지 못하게 높게 둔다
            Picture("Back", Hex(0xfceed7), new Vector2(0f, 9f), new Vector2(8f, 30f), -20);
            Wall("Left Wall", Hex(0xbc8967), new Vector2(-5f, 5f), new Vector2(2f, 38f));
            Wall("Right Wall", Hex(0xbc8967), new Vector2(5f, 5f), new Vector2(2f, 38f));
            Wall("Floor", Hex(0x926f4b), new Vector2(0f, -10f), new Vector2(12f, 8f));
            var line = new GameObject("Line").transform;
            line.position = new Vector3(0f, 4f, 0f);
            for (int i = 0; i < 13; i++)
            {
                Picture("Dash", Hex(0xd97b61), new Vector2(-3.75f + i * 0.625f, 4f), new Vector2(0.35f, 0.05f), -10)
                    .transform.SetParent(line, true);
            }

            var aim = new GameObject("Aim").AddComponent<SpriteRenderer>();
            aim.sortingOrder = 10;
            aim.enabled = false;

            var board = new GameObject("Board");
            var pool = board.AddComponent<CoinPool>();
            var merge = board.AddComponent<MergeBoard>();
            var input = board.AddComponent<DropInput>();
            var boot = board.AddComponent<MergeSceneBoot>();
            Set(pool, "_config", config);
            Set(pool, "_prefab", prefab);
            Set(merge, "_pool", pool);
            Set(merge, "_config", config);
            Set(input, "_board", merge);
            Set(input, "_camera", camera);
            Set(input, "_aim", aim);
            Set(boot, "_config", config);
            Set(boot, "_board", merge);
            Set(boot, "_camera", camera);
            Set(boot, "_input", input);
            Set(boot, "_hud", Hud(camera, merge, config));

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            if (EditorBuildSettings.scenes.All(scene => scene.path != ScenePath))
            {
                EditorBuildSettings.scenes = EditorBuildSettings.scenes
                    .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("MERGE scene built");
        }

        // 위쪽에 점수와 다음 동전, 게임오버에는 화면을 덮는 창
        private static MergeHud Hud(Camera camera, MergeBoard board, MergeConfigAsset config)
        {
            _round = RoundSprite();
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
            var hud = root.AddComponent<MergeHud>();
            _font = Font();

            // 어둡게 덮는 판은 노치까지, 나머지는 안전 영역 안에 둔다
            Image dim = Panel("Dim", root.transform, new Color32(0x4a, 0x34, 0x28, 0xa0), Vector2.zero, Vector2.zero);
            dim.sprite = null;
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            var safe = Rect("Safe Area", root.transform, Vector2.zero, Vector2.zero);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            var header = Rect("Header", safe, Vector2.zero, Vector2.zero);
            Stretch(header);
            var bar = Rect("Bar", header, Vector2.zero, new Vector2(1000f, 220f));
            Transform money = Card("Money", bar, new Vector2(-155f, 0f), new Vector2(690f, 220f));
            Label("Title", money, "점수", 44f, new Vector2(0f, 58f), new Vector2(620f, 60f));
            TMP_Text amount = Label("Amount", money, "0", 96f, new Vector2(0f, -28f), new Vector2(630f, 120f));
            Transform next = Card("Next", bar, new Vector2(355f, 0f), new Vector2(290f, 220f));
            Label("Title", next, "다음", 44f, new Vector2(0f, 58f), new Vector2(250f, 60f));
            Image coin = Panel("Coin", next, Color.white, new Vector2(0f, -36f), new Vector2(120f, 120f));
            coin.sprite = null;
            coin.preserveAspect = true;

            // 짧은 화면에서는 이름을 점수 옆에 두고 다음 동전을 줄인 한 줄 표시를 대신 쓴다
            var row = Rect("Row", header, Vector2.zero, new Vector2(1000f, 96f));
            Transform rowMoney = Card("Money", row, new Vector2(-125f, 0f), new Vector2(750f, 96f));
            Label("Title", rowMoney, "점수", 56f, new Vector2(-265f, 0f), new Vector2(180f, 80f));
            // 낮은 표시에서도 점수가 읽히게 글자 상자를 카드보다 높게 둔다
            TMP_Text rowAmount = Label("Amount", rowMoney, "0", 82f, new Vector2(90f, 0f), new Vector2(520f, 160f));
            Transform rowNext = Card("Next", row, new Vector2(385f, 0f), new Vector2(230f, 96f));
            Label("Title", rowNext, "다음", 48f, new Vector2(-45f, 0f), new Vector2(110f, 80f));
            Image rowCoin = Panel("Coin", rowNext, Color.white, new Vector2(55f, 0f), new Vector2(72f, 72f));
            rowCoin.sprite = null;
            rowCoin.preserveAspect = true;
            row.gameObject.SetActive(false);

            Transform window = Card("Window", safe, Vector2.zero, new Vector2(820f, 620f));
            window.GetComponent<Image>().raycastTarget = true;
            Label("Title", window, "점수", 56f, new Vector2(0f, 190f), new Vector2(720f, 80f));
            TMP_Text total = Label("Amount", window, "0", 130f, new Vector2(0f, 50f), new Vector2(740f, 170f));
            Image again = Panel("Again", window, Hex(0xd97b61), new Vector2(0f, -160f), new Vector2(560f, 180f));
            again.raycastTarget = true;
            var button = again.gameObject.AddComponent<Button>();
            button.targetGraphic = again;
            Label("Text", again.transform, "다시 하기", 72f, Vector2.zero, new Vector2(520f, 120f)).color = Hex(0xfff8ea);

            dim.gameObject.SetActive(false);
            window.gameObject.SetActive(false);

            Set(hud, "_board", board);
            Set(hud, "_config", config);
            Set(hud, "_camera", camera);
            Set(hud, "_safe", safe);
            Set(hud, "_header", header);
            Set(hud, "_bar", bar);
            Set(hud, "_money", amount);
            Set(hud, "_next", coin);
            Set(hud, "_row", row);
            Set(hud, "_rowMoney", rowAmount);
            Set(hud, "_rowNext", rowCoin);
            Set(hud, "_dim", dim.gameObject);
            Set(hud, "_window", window.gameObject);
            Set(hud, "_windowMoney", total);
            Set(hud, "_again", button);
            Set(hud, "_font", _font);
            return hud;
        }

        // Jua.ttf가 있으면 글꼴 자산을 만든다. 없으면 TextMeshPro의 기본 글꼴로 남는다
        private static TMP_FontAsset Font()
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
            font.TryAddCharacters(UsedLetters, out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogError("MERGE font has no " + missing);
            }

            // 빌드할 때 미리 그려 둔 글자를 지우지 않게 한다
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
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

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // 판을 떨어뜨리는 자리를 가리지 않게, 눌리는 것만 raycastTarget을 켠다
        private static Image Panel(string name, Transform parent, Color color, Vector2 position, Vector2 size)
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
        private static Transform Card(string name, Transform parent, Vector2 position, Vector2 size)
        {
            Image edge = Panel(name, parent, Hex(0xbc8967), position, size);
            Image face = Panel("Face", edge.transform, Hex(0xfff8ea), Vector2.zero, Vector2.zero);
            Stretch(face.rectTransform);
            face.rectTransform.offsetMin = new Vector2(8f, 8f);
            face.rectTransform.offsetMax = new Vector2(-8f, -8f);
            return edge.transform;
        }

        private static TMP_Text Label(string name, Transform parent, string text, float size, Vector2 position,
            Vector2 box)
        {
            var label = Rect(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null)
            {
                label.font = _font;
            }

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

        private static MergeConfigAsset CreateConfig()
        {
            var config = ScriptableObject.CreateInstance<MergeConfigAsset>();
            var serialized = new SerializedObject(config);
            SerializedProperty sprites = serialized.FindProperty("_sprites");
            sprites.arraySize = 10;
            for (int i = 0; i < sprites.arraySize; i++)
            {
                sprites.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}Coins/coin{i:00}.png");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, DataFolder + "MergeConfig.asset");
            return config;
        }

        private static Coin CoinPrefab()
        {
            var root = new GameObject("Coin");
            var body = root.AddComponent<Rigidbody2D>();
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var circle = root.AddComponent<CircleCollider2D>();
            circle.sharedMaterial = _material;
            var art = new GameObject("Art").AddComponent<SpriteRenderer>();
            art.transform.SetParent(root.transform, false);
            // 돌아도 도트 외곽선이 끊기지 않는 재질
            art.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "Coin.mat");
            var coin = root.AddComponent<Coin>();
            Set(coin, "_body", body);
            Set(coin, "_collider", circle);
            Set(coin, "_art", art);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "Coin.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<Coin>();
        }

        private static GameObject Picture(string name, Color color, Vector2 center, Vector2 size, int order)
        {
            var picture = new GameObject(name, typeof(SpriteRenderer));
            var renderer = picture.GetComponent<SpriteRenderer>();
            renderer.sprite = _pixel;
            renderer.color = color;
            renderer.sortingOrder = order;
            picture.transform.position = center;
            // 흰 점 그림은 4x4도트
            picture.transform.localScale = new Vector3(size.x * 15f, size.y * 15f, 1f);
            return picture;
        }

        private static void Wall(string name, Color color, Vector2 center, Vector2 size)
        {
            GameObject wall = Picture(name, color, center, size, -9);
            var box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(4f / 60f, 4f / 60f);
            box.sharedMaterial = _material;
        }

        private static Color Hex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
