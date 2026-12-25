using System.Linq;
using Hamster.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Hamster.EditorTools
{
    // 합치기 장면, 동전 프리팹, 설정 자산을 만들어 저장한다
    public static class MergeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Merge.unity";
        private const string ArtFolder = "Assets/Art/";
        private const string Folder = "Assets/Merge/";

        private static Sprite _pixel;
        private static PhysicsMaterial2D _material;

        [MenuItem("Hamster/Build Merge Scene")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            System.IO.Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            _pixel = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "Board/pixel.png");

            _material = new PhysicsMaterial2D("Coin") { bounciness = 0.05f, friction = 0.3f };
            AssetDatabase.CreateAsset(_material, Folder + "Coin.physicsMaterial2D");

            var config = ScriptableObject.CreateInstance<MergeConfigAsset>();
            var serialized = new SerializedObject(config);
            SerializedProperty sprites = serialized.FindProperty("_sprites");
            sprites.arraySize = 10;
            for (int i = 0; i < sprites.arraySize; i++)
            {
                sprites.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}Coins/temp/coin{i:00}.png");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, Folder + "MergeConfig.asset");

            Coin prefab = CoinPrefab();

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
            Set(boot, "_config", config);
            Set(boot, "_board", merge);
            Set(boot, "_camera", camera);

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
            var coin = root.AddComponent<Coin>();
            Set(coin, "_body", body);
            Set(coin, "_collider", circle);
            Set(coin, "_art", art);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, Folder + "Coin.prefab");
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
