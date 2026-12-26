using System.Linq;
using Hamster.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Hamster.EditorTools
{
    // 만들고 있는 방 장면의 조각들
    internal readonly struct RoomStage
    {
        public RoomStage(GameObject room, PixelRoomCamera camera, Camera screenCamera, PathWalker hamster,
            BillboardSprite billboard, Material lit, Material sprite)
        {
            Room = room;
            Camera = camera;
            ScreenCamera = screenCamera;
            Hamster = hamster;
            Billboard = billboard;
            Lit = lit;
            Sprite = sprite;
        }

        public GameObject Room { get; }
        public PixelRoomCamera Camera { get; }
        public Camera ScreenCamera { get; }
        public PathWalker Hamster { get; }
        public BillboardSprite Billboard { get; }
        public Material Lit { get; }
        public Material Sprite { get; }
    }

    // RoomTest 장면과 거기에 필요한 재질, 렌더러를 처음부터 다시 만든다
    public static class RoomSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/RoomTest.unity";
        private const string ModelFolder = "Assets/Models/Room/";
        private const string MaterialFolder = "Assets/Materials/";
        private const string HamsterFolder = "Assets/Sprites/Hamster/";
        private const string RendererPath = "Assets/Settings/Room_Renderer.asset";
        private const int RoomRendererIndex = 1;
        private const int UiLayer = 5;

        private static readonly string[] Pieces =
        {
            "floor", "walls", "wall_trim", "window", "bed", "lamp", "plant", "tv_table", "picture", "rug", "coins",
            "mailbox", "seed_bowl",
        };

        // Blender의 (x, y, z)는 Unity의 (-x, z, -y)
        private static readonly Vector3 Focus = new Vector3(-1.27f, 0f, -1.27f);
        private static readonly Vector3 Front = new Vector3(-4.2f, 0.082f, -4.1f);
        // 햄스터 그림은 반 폭 0.55가 바닥의 x, z로 0.39씩 펼쳐진다. 벽과, 벽에서 튀어나온 것에서 이만큼은 떨어진다
        private const float WallClearance = 0.39f;
        private const float SillDepth = 0.36f;
        private const float BesideWindow = -(WallClearance + SillDepth);

        // 러그를 벗어나는 곳과, 침대와 동전 사이를 지나 창턱 앞으로 도는 모퉁이
        private static readonly Vector3 RugEdge = new Vector3(-2.5f, 0.082f, -3.95f);
        private static readonly Vector3 Corner = new Vector3(BesideWindow, 0f, -3.95f);
        public static readonly Vector3 Behind = new Vector3(BesideWindow, 0f, -2.6f);

        [MenuItem("Hamster/Rebuild Room Test")]
        public static void Build()
        {
            RoomStage stage = BuildStage(Pieces);
            LampLight(null).transform.position = new Vector3(-0.85f, 2.62f, -0.85f);
            Finish(stage, ScenePath);
            UiKit.AddToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("ROOM built");
        }

        // 방과 카메라와 햄스터까지. 방 시험 장면과 하숙집 장면이 함께 쓴다
        internal static RoomStage BuildStage(string[] pieces)
        {
            AssetDatabase.Refresh();
            Material lit = MaterialAt(MaterialFolder + "PixelLit.mat", "Hamster/PixelLit");
            lit.SetTexture("_Palette", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelFolder + "palette.png"));
            Material outline = MaterialAt(MaterialFolder + "PixelOutline.mat", "Hamster/PixelOutline");
            Material blob = MaterialAt(MaterialFolder + "PixelBlob.mat", "Hamster/PixelBlob");
            Material sprite = MaterialAt(MaterialFolder + "HamsterSprite.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            BuildRenderer(outline);
            AssetDatabase.SaveAssets();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var room = new GameObject("Room");
            foreach (string name in pieces)
            {
                GameObject piece = Piece(name, room.transform, lit);
                Bounds bounds = piece.GetComponentInChildren<MeshRenderer>().bounds;
                Debug.Log($"ROOM {name} min {bounds.min:F2} max {bounds.max:F2}");
            }

            Light key = NewLight("Key Light", LightType.Directional, new Color(1f, 0.9f, 0.76f), 1f);
            key.transform.rotation = Quaternion.LookRotation(new Vector3(0.82f, -0.95f, 0.42f));
            key.shadows = LightShadows.Hard;
            key.shadowStrength = 1f;

            Camera camera = NewCamera("Room Camera", RoomRendererIndex, Color.black);
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 40f;
            camera.cullingMask = ~(1 << UiLayer);

            var output = new GameObject("Output");
            Camera screenCamera = NewCamera("Screen Camera", 0, Color.black);
            screenCamera.transform.SetParent(output.transform);
            screenCamera.transform.position = new Vector3(0f, 100f, 0f);
            screenCamera.orthographic = true;
            screenCamera.cullingMask = 1 << UiLayer;
            screenCamera.depth = 1f;

            var canvasObject = new GameObject("Canvas", typeof(Canvas)) { layer = UiLayer };
            canvasObject.transform.SetParent(output.transform);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = screenCamera;
            canvas.planeDistance = 1f;
            var imageObject = new GameObject("Room Picture", typeof(RawImage)) { layer = UiLayer };
            imageObject.transform.SetParent(canvasObject.transform, false);
            var image = imageObject.GetComponent<RawImage>();
            image.raycastTarget = false;
            output.SetActive(false);

            var pixelCamera = camera.gameObject.AddComponent<PixelRoomCamera>();
            Assign(pixelCamera, ("_output", output), ("_screen", image));
            pixelCamera.Focus = Focus;
            pixelCamera.SnapPosition();

            var hamster = new GameObject("Hamster");
            hamster.transform.position = Front;
            var walker = hamster.AddComponent<PathWalker>();
            var serialized = new SerializedObject(walker);
            SerializedProperty points = serialized.FindProperty("_points");
            Vector3[] path = { Front, RugEdge, Corner, Behind };
            points.arraySize = path.Length;
            for (int i = 0; i < path.Length; i++)
            {
                points.GetArrayElementAtIndex(i).vector3Value = path[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var body = new GameObject("Sprite", typeof(SpriteRenderer));
            body.transform.SetParent(hamster.transform, false);
            var spriteRenderer = body.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = HamsterSprite("hamster");
            spriteRenderer.sharedMaterial = sprite;
            var billboard = body.AddComponent<BillboardSprite>();
            Assign(billboard, ("_camera", camera));
            var motion = body.AddComponent<HamsterAnimation>();
            Assign(motion, ("_camera", camera));
            AssignFace(motion, "_soft", "soft");
            AssignFace(motion, "_shy", "shy");
            AssignSprites(motion, "_eat", Frames("eat", 3, 37));
            // 다 먹고 웃는 부분만 앞뒤로 이어 튼다
            AssignSprites(motion, "_smile", Frames("eat", 28, 37).Concat(Frames("eat", 36, 28)).Concat(Frames("eat", 29, 37)).ToArray());

            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Foot Shadow";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(hamster.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            var shadowRenderer = shadow.GetComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = blob;
            shadowRenderer.shadowCastingMode = ShadowCastingMode.Off;

            return new RoomStage(room, pixelCamera, screenCamera, walker, billboard, lit, sprite);
        }

        internal static void Finish(RoomStage stage, string scenePath)
        {
            stage.Billboard.Place();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        }

        internal static GameObject Piece(string name, Transform parent, Material material)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + name + ".fbx");
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = material;
                renderer.gameObject.AddComponent<RoomPiece>();
            }
            return piece;
        }

        internal static Light LampLight(Transform parent)
        {
            Light lamp = NewLight("Lamp Light", LightType.Point, new Color(1f, 0.66f, 0.32f), 1.5f);
            lamp.transform.SetParent(parent, false);
            lamp.range = 5f;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        private static Sprite HamsterSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(HamsterFolder + name + ".png");
        }

        private static string[] Frames(string name, int first, int last)
        {
            int step = last < first ? -1 : 1;
            return Enumerable.Range(0, (last - first) * step + 1).Select(i => name + (first + i * step)).ToArray();
        }

        private static void AssignFace(HamsterAnimation motion, string field, string name)
        {
            var serialized = new SerializedObject(motion);
            SerializedProperty face = serialized.FindProperty(field);
            SetLook(face.FindPropertyRelative("Open"), name);
            SetLook(face.FindPropertyRelative("Closed"), name + "_blink");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLook(SerializedProperty look, string name)
        {
            SetSprites(look.FindPropertyRelative("Stand"), Frames("stand_" + name, 0, 1));
            SetSprites(look.FindPropertyRelative("Hold"), Frames("hold_" + name, 0, 1));
            SetSprites(look.FindPropertyRelative("Arms"), Frames("arms_" + name, 0, 1));
            SetSprites(look.FindPropertyRelative("Walk"), Frames("walk_" + name, 0, 11));
        }

        private static void AssignSprites(Object target, string field, params string[] names)
        {
            var serialized = new SerializedObject(target);
            SetSprites(serialized.FindProperty(field), names);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSprites(SerializedProperty sprites, string[] names)
        {
            sprites.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = HamsterSprite(names[i]);
            }
        }

        internal static Material MaterialAt(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find(shaderName);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 방 전용 렌더러를 따로 둬서 다른 장면에는 외곽선이 끼지 않는다
        private static void BuildRenderer(Material outline)
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath) == null)
            {
                AssetDatabase.CopyAsset("Assets/Settings/Mobile_Renderer.asset", RendererPath);
            }
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            data.name = "Room_Renderer";
            var feature = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name = "PixelOutline";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
                var serialized = new SerializedObject(data);
                SerializedProperty list = serialized.FindProperty("m_RendererFeatures");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                SerializedProperty map = serialized.FindProperty("m_RendererFeatureMap");
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.passMaterial = outline;
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            feature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
            feature.fetchColorBuffer = true;
            EditorUtility.SetDirty(feature);
            data.SetDirty();
            EditorUtility.SetDirty(data);

            foreach (string path in new[] { "Assets/Settings/Mobile_RPAsset.asset", "Assets/Settings/PC_RPAsset.asset" })
            {
                var asset = new SerializedObject(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path));
                SerializedProperty renderers = asset.FindProperty("m_RendererDataList");
                renderers.arraySize = Mathf.Max(renderers.arraySize, RoomRendererIndex + 1);
                renderers.GetArrayElementAtIndex(RoomRendererIndex).objectReferenceValue = data;
                asset.FindProperty("m_RenderScale").floatValue = 1f;
                asset.FindProperty("m_SupportsHDR").boolValue = false;
                asset.FindProperty("m_MSAA").intValue = 1;
                asset.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
                asset.FindProperty("m_ShadowDistance").floatValue = 30f;
                asset.FindProperty("m_ShadowCascadeCount").intValue = 1;
                asset.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Light NewLight(string name, LightType type, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private static Camera NewCamera(string name, int rendererIndex, Color background)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.SetRenderer(rendererIndex);
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            return camera;
        }

        private static void Assign(Object target, params (string Field, Object Value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in values)
            {
                serialized.FindProperty(field).objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
