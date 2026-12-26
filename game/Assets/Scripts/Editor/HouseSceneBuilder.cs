using System.IO;
using System.Linq;
using Hamster.Game;
using TMPro;
using UniCore.Save;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.U2D;
using UnityEngine.UI;
using static Hamster.EditorTools.UiKit;

namespace Hamster.EditorTools
{
    // 하숙집 장면과 가구 프리팹, 가구 목록을 만들어 저장한다
    public static class HouseSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/House.unity";
        private const string PrefabFolder = "Assets/Prefabs/Furniture/";
        private const string CatalogPath = "Assets/Data/FurnitureCatalog.asset";
        private const string AtlasPath = "Assets/Sprites/Ui.spriteatlasv2";
        private const int UiLayer = 5;

        // 처음부터 방에 있는 것
        private static readonly string[] Fixed =
        {
            "floor", "walls", "wall_trim", "window", "rug", "coins", "mailbox", "seed_bowl",
        };

        // 목록 자산을 처음 만들 때의 값. 그 뒤로는 자산에서 고친다
        private static readonly (string Id, string Name, long Price, bool OnWall, int Width, int Depth)[] Furniture =
        {
            ("chair", "의자", 800, false, 1, 1),
            ("plant", "화분", 900, false, 1, 1),
            ("picture", "액자", 1200, true, 2, 1),
            ("lamp", "스탠드", 1500, false, 1, 1),
            ("tv_table", "TV", 2200, false, 2, 1),
            ("bed", "침대", 3000, false, 2, 4),
        };

        [MenuItem("Hamster/Build House Scene")]
        public static void Build()
        {
            RoomStage stage = RoomSceneBuilder.BuildStage(Fixed);
            FurnitureCatalog catalog = Catalog(stage);
            BuildAtlas();

            var room = stage.Room.AddComponent<HouseRoom>();
            Set(room, "_catalog", catalog);
            Set(room, "_camera", stage.Camera);
            Set(room, "_hamster", stage.Hamster);

            var placer = new GameObject("Placer").AddComponent<HousePlacer>();
            Set(placer, "_room", room);
            Set(placer, "_markPrefab", Mark(stage.Sprite));
            Set(placer, "_normal", stage.Lit);
            Set(placer, "_good", Tinted(stage.Lit, "FurnitureGood", new Color(0.36f, 0.75f, 0.42f, 0.35f)));
            Set(placer, "_bad", Tinted(stage.Lit, "FurnitureBad", new Color(0.9f, 0.33f, 0.28f, 0.45f)));

            var boot = new GameObject("Boot").AddComponent<HouseSceneBoot>();
            Set(boot, "_runner", boot.gameObject.AddComponent<SaveRunner>());
            Set(boot, "_catalog", catalog);
            Set(boot, "_room", room);
            Set(boot, "_placer", placer);
            Set(boot, "_cover", SceneCover());
            HouseHud hud = Hud(stage.ScreenCamera, out RoomTouch touch);
            Set(boot, "_hud", hud);
            Set(boot, "_touch", touch);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            RoomSceneBuilder.Finish(stage, ScenePath);
            AddToBuild(ScenePath, true);
            AssetDatabase.SaveAssets();
            Debug.Log("HOUSE built");
        }

        private static FurnitureCatalog Catalog(RoomStage stage)
        {
            Directory.CreateDirectory(PrefabFolder);
            var prefabs = new GameObject[Furniture.Length];
            var icons = new Sprite[Furniture.Length];
            for (int i = 0; i < Furniture.Length; i++)
            {
                GameObject piece = FurniturePiece(Furniture[i].Id, Furniture[i].OnWall, stage.Lit);
                icons[i] = FurnitureIcons.LoadOrMake(Furniture[i].Id, piece, stage);
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(piece, PrefabFolder + Furniture[i].Id + ".prefab");
                Object.DestroyImmediate(piece);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
            if (catalog != null)
            {
                return catalog;
            }

            catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
            var serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("_entries");
            entries.arraySize = Furniture.Length;
            for (int i = 0; i < Furniture.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Id").stringValue = Furniture[i].Id;
                entry.FindPropertyRelative("Name").stringValue = Furniture[i].Name;
                entry.FindPropertyRelative("Price").longValue = Furniture[i].Price;
                entry.FindPropertyRelative("OnWall").boolValue = Furniture[i].OnWall;
                entry.FindPropertyRelative("Width").intValue = Furniture[i].Width;
                entry.FindPropertyRelative("Depth").intValue = Furniture[i].Depth;
                entry.FindPropertyRelative("Prefab").objectReferenceValue = prefabs[i];
                entry.FindPropertyRelative("Icon").objectReferenceValue = icons[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            return catalog;
        }

        // 놓는 자리의 가운데가 원점이 되게 모형을 옮겨 담는다. 벽 장식은 높이도 가운데, 뒷면은 벽에 붙인다
        private static GameObject FurniturePiece(string id, bool onWall, Material lit)
        {
            var root = new GameObject(id);
            GameObject model = RoomSceneBuilder.Piece(id, root.transform, lit);
            Vector3 center = model.GetComponentInChildren<MeshRenderer>().bounds.center;
            model.transform.position -= onWall ? new Vector3(center.x, center.y, 0f) : new Vector3(center.x, 0f, center.z);
            if (id == "lamp")
            {
                RoomSceneBuilder.LampLight(root.transform).transform.localPosition = new Vector3(-0.37f, 2.62f, -0.37f);
            }
            return root;
        }

        private static Material Tinted(Material lit, string name, Color tint)
        {
            Material material = RoomSceneBuilder.MaterialAt($"Assets/Materials/{name}.mat", lit.shader.name);
            material.CopyPropertiesFromMaterial(lit);
            material.SetColor("_Tint", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static SpriteRenderer Mark(Material material)
        {
            var mark = new GameObject("Cell Mark").AddComponent<SpriteRenderer>();
            mark.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Board/cell.png");
            mark.sharedMaterial = material;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(mark.gameObject, "Assets/Prefabs/CellMark.prefab");
            Object.DestroyImmediate(mark.gameObject);
            return saved.GetComponent<SpriteRenderer>();
        }

        // 화면 그림이 한 장에 모여 있어야 한 번에 그려진다
        private static void BuildAtlas()
        {
            if (File.Exists(AtlasPath))
            {
                return;
            }

            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            var atlas = new SpriteAtlasAsset();
            atlas.Add(new Object[]
            {
                AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Sprites/Furniture"),
                AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Sprites/Board"),
            });
            SpriteAtlasAsset.Save(atlas, AtlasPath);
            AssetDatabase.ImportAsset(AtlasPath);
            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 };
            importer.textureSettings = new SpriteAtlasTextureSettings { filterMode = FilterMode.Point, sRGB = true };
            TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();
        }

        private static HouseHud Hud(Camera camera, out RoomTouch touch)
        {
            GameObject root = Screen(camera);
            var hud = root.AddComponent<HouseHud>();

            Image area = Panel("Touch Area", root.transform, Color.clear, Vector2.zero, Vector2.zero);
            area.sprite = null;
            area.raycastTarget = true;
            Stretch(area.rectTransform);
            // 투명한 판은 그리지 않고 손가락만 받는다
            area.canvasRenderer.cullTransparentMesh = true;
            touch = area.gameObject.AddComponent<RoomTouch>();
            RectTransform safe = Safe(root.transform);

            RectTransform top = At(Rect("Top", safe, Vector2.zero, Vector2.zero), 1f);
            Transform money = Card("Money", top, new Vector2(0f, -100f), new Vector2(520f, 130f));
            Label("Unit", money, "톨", 60f, new Vector2(-195f, 0f), new Vector2(90f, 90f)).color = Hex(0xbc8967);
            TMP_Text amount = Label("Amount", money, "0", 76f, new Vector2(40f, 0f), new Vector2(380f, 100f));
            Transform warning = Card("Save Warning", top, new Vector2(0f, -240f), new Vector2(980f, 110f));
            Label("Text", warning, "지금은 저장되지 않아요. 남은 공간을 확인해 주세요", 44f, Vector2.zero, new Vector2(920f, 80f));

            RectTransform menu = At(Rect("Menu", safe, Vector2.zero, Vector2.zero), 0f);
            Button openShop = Press("Open Shop", menu, "가구점", 64f, 0xbc8967, new Vector2(-280f, 150f), new Vector2(400f, 170f));
            Button merge = Press("Merge", menu, "동전 합치기", 64f, 0xd97b61, new Vector2(210f, 150f), new Vector2(540f, 170f));

            RectTransform placing = At(Rect("Placing", safe, Vector2.zero, Vector2.zero), 0f);
            Transform hintCard = Card("Hint", placing, new Vector2(0f, 480f), new Vector2(760f, 100f));
            TMP_Text hint = Label("Text", hintCard, "", 48f, Vector2.zero, new Vector2(700f, 80f));
            Button put = Press("Put", placing, " ", 60f, 0xd97b61, new Vector2(0f, 330f), new Vector2(760f, 160f));
            RectTransform others = Rect("Others", placing, new Vector2(0f, 150f), new Vector2(760f, 140f));
            var line = others.gameObject.AddComponent<HorizontalLayoutGroup>();
            line.spacing = 40f;
            line.childControlWidth = line.childControlHeight = true;
            Button cancel = Press("Cancel", others, "그만두기", 52f, 0xbc8967, Vector2.zero, new Vector2(360f, 140f));
            Button putAway = Press("Put Away", others, "보관함에 넣기", 52f, 0xbc8967, Vector2.zero, new Vector2(360f, 140f));

            GameObject shop = Rect("Shop", root.transform, Vector2.zero, Vector2.zero).gameObject;
            Stretch((RectTransform)shop.transform);
            Dim(shop.transform);
            RectTransform shopSafe = Safe(shop.transform);
            Transform window = Card("Window", shopSafe, Vector2.zero, new Vector2(1000f, 1560f));
            window.GetComponent<Image>().raycastTarget = true;
            Label("Title", window, "가구점", 72f, new Vector2(0f, 690f), new Vector2(800f, 100f));
            RectTransform grid = Rect("Cards", window, new Vector2(0f, 45f), new Vector2(920f, 1170f));
            var cells = grid.gameObject.AddComponent<GridLayoutGroup>();
            cells.cellSize = new Vector2(450f, 376f);
            cells.spacing = new Vector2(20f, 20f);
            FurnitureCard card = ShopCard(grid);
            Button close = Press("Close", window, "닫기", 60f, 0xbc8967, new Vector2(0f, -665f), new Vector2(420f, 140f));

            shop.SetActive(false);
            placing.gameObject.SetActive(false);
            warning.gameObject.SetActive(false);
            SaveLetters("0123456789,끌어서 자리를 골라요초록 칸으로 옮겨요사서 놓기여기에보관함에개톨"
                + string.Concat(Furniture.Select(item => item.Name)));

            Set(hud, "_money", amount);
            Set(hud, "_saveWarning", warning.gameObject);
            Set(hud, "_menu", menu.gameObject);
            Set(hud, "_openShop", openShop);
            Set(hud, "_merge", merge);
            Set(hud, "_shop", shop);
            Set(hud, "_closeShop", close);
            Set(hud, "_card", card);
            Set(hud, "_placing", placing.gameObject);
            Set(hud, "_hint", hint);
            Set(hud, "_put", put);
            Set(hud, "_putText", put.GetComponentInChildren<TMP_Text>());
            Set(hud, "_putAway", putAway);
            Set(hud, "_cancel", cancel);
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = UiLayer;
            }
            return hud;
        }

        private static FurnitureCard ShopCard(Transform parent)
        {
            Image face = Panel("Card", parent, Hex(0xfceed7), Vector2.zero, new Vector2(450f, 376f));
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            RectTransform room = Rect("Icon Room", face.transform, new Vector2(0f, 48f), new Vector2(420f, 250f));
            Image icon = Panel("Icon", room, Color.white, Vector2.zero, new Vector2(200f, 200f));
            icon.sprite = null;
            icon.type = Image.Type.Simple;
            TMP_Text name = Label("Name", face.transform, "", 50f, new Vector2(-105f, -135f), new Vector2(200f, 70f));
            TMP_Text price = Label("Price", face.transform, "", 46f, new Vector2(105f, -135f), new Vector2(220f, 70f));
            var card = face.gameObject.AddComponent<FurnitureCard>();
            Set(card, "_button", button);
            Set(card, "_icon", icon);
            Set(card, "_iconRoom", room);
            Set(card, "_name", name);
            Set(card, "_price", price);
            return card;
        }

        // 안전 영역의 윗변(1)이나 아랫변(0) 가운데에 매단다
        private static RectTransform At(RectTransform rect, float y)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, y);
            return rect;
        }
    }
}
