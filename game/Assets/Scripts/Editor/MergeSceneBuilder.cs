using System.Linq;
using Hamster.Game;
using TMPro;
using UniCore.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Hamster.EditorTools.UiKit;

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

        private static Sprite _pixel;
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
            Set(boot, "_runner", board.AddComponent<SaveRunner>());
            Set(boot, "_cover", SceneCover());

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AddToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("MERGE scene built");
        }

        // 위쪽에 점수와 다음 동전, 게임오버에는 화면을 덮는 창
        private static MergeHud Hud(Camera camera, MergeBoard board, MergeConfigAsset config)
        {
            GameObject root = Screen(camera);
            var hud = root.AddComponent<MergeHud>();
            GameObject dim = Dim(root.transform);
            RectTransform safe = Safe(root.transform);

            var header = Rect("Header", safe, Vector2.zero, Vector2.zero);
            Stretch(header);
            var bar = Rect("Bar", header, Vector2.zero, new Vector2(1000f, 220f));
            Button home = HomeButton(bar, new Vector2(-425f, 0f), new Vector2(150f, 220f), 96f);
            Transform money = Card("Money", bar, new Vector2(-70f, 0f), new Vector2(520f, 220f));
            Label("Title", money, "점수", 44f, new Vector2(0f, 58f), new Vector2(470f, 60f));
            TMP_Text amount = Label("Amount", money, "0", 96f, new Vector2(0f, -28f), new Vector2(490f, 120f));
            Transform next = Card("Next", bar, new Vector2(355f, 0f), new Vector2(290f, 220f));
            Label("Title", next, "다음", 44f, new Vector2(0f, 58f), new Vector2(250f, 60f));
            Image coin = Panel("Coin", next, Color.white, new Vector2(0f, -36f), new Vector2(120f, 120f));
            coin.sprite = null;
            coin.preserveAspect = true;

            // 짧은 화면에서는 이름을 점수 옆에 두고 다음 동전을 줄인 한 줄 표시를 대신 쓴다
            var row = Rect("Row", header, Vector2.zero, new Vector2(1000f, 96f));
            Button rowHome = HomeButton(row, new Vector2(-440f, 0f), new Vector2(120f, 96f), 64f);
            Transform rowMoney = Card("Money", row, new Vector2(-55f, 0f), new Vector2(630f, 96f));
            Label("Title", rowMoney, "점수", 56f, new Vector2(-225f, 0f), new Vector2(140f, 80f));
            // 낮은 표시에서도 점수가 읽히게 글자 상자를 카드보다 높게 둔다
            TMP_Text rowAmount = Label("Amount", rowMoney, "0", 82f, new Vector2(75f, 0f), new Vector2(440f, 160f));
            Transform rowNext = Card("Next", row, new Vector2(385f, 0f), new Vector2(230f, 96f));
            Label("Title", rowNext, "다음", 48f, new Vector2(-45f, 0f), new Vector2(110f, 80f));
            Image rowCoin = Panel("Coin", rowNext, Color.white, new Vector2(55f, 0f), new Vector2(72f, 72f));
            rowCoin.sprite = null;
            rowCoin.preserveAspect = true;
            row.gameObject.SetActive(false);

            Transform window = Card("Window", safe, Vector2.zero, new Vector2(820f, 860f));
            window.GetComponent<Image>().raycastTarget = true;
            Label("Title", window, "점수", 56f, new Vector2(0f, 330f), new Vector2(720f, 80f));
            TMP_Text total = Label("Amount", window, "0", 130f, new Vector2(0f, 200f), new Vector2(740f, 170f));
            Label("Earned", window, "점수만큼 톨을 벌었어요", 44f, new Vector2(0f, 80f), new Vector2(720f, 70f));
            Button again = Press("Again", window, "다시 하기", 72f, 0xd97b61, new Vector2(0f, -90f), new Vector2(560f, 180f));
            Button goHome = Press("Go Home", window, "하숙집으로", 60f, 0xbc8967, new Vector2(0f, -300f), new Vector2(560f, 150f));

            Transform question = Card("Question", safe, Vector2.zero, new Vector2(860f, 560f));
            question.GetComponent<Image>().raycastTarget = true;
            Label("Title", question, "이 판을 끝낼까요?", 68f, new Vector2(0f, 160f), new Vector2(780f, 100f));
            Label("Note", question, "번 톨은 그대로 남아요", 46f, new Vector2(0f, 60f), new Vector2(780f, 70f));
            Button stay = Press("Stay", question, "계속하기", 60f, 0xd97b61, new Vector2(200f, -130f), new Vector2(370f, 160f));
            Button leave = Press("Leave", question, "끝내기", 60f, 0xbc8967, new Vector2(-200f, -130f), new Vector2(370f, 160f));

            dim.SetActive(false);
            window.gameObject.SetActive(false);
            question.gameObject.SetActive(false);
            SaveLetters("0123456789,");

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
            Set(hud, "_dim", dim);
            Set(hud, "_window", window.gameObject);
            Set(hud, "_windowMoney", total);
            Set(hud, "_again", again);
            Set(hud, "_goHome", goHome);
            Set(hud, "_home", home);
            Set(hud, "_rowHome", rowHome);
            Set(hud, "_question", question.gameObject);
            Set(hud, "_stay", stay);
            Set(hud, "_leave", leave);
            Set(hud, "_font", Font());
            return hud;
        }

        private static Button HomeButton(Transform parent, Vector2 position, Vector2 size, float width)
        {
            Transform card = Card("Home", parent, position, size);
            var face = card.GetComponent<Image>();
            face.raycastTarget = true;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            Image icon = Panel("Icon", card, Hex(0xbc8967), Vector2.zero, new Vector2(width, width * 14f / 16f));
            icon.type = Image.Type.Simple;
            icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Board/home.png");
            return button;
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
    }
}
