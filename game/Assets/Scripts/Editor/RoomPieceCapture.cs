using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hamster.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Hamster.EditorTools
{
    // 물건을 돌리고 여러 개 놓아도 밝기 단계와 외곽선이 맞는지 찍는다
    public static class RoomPieceCapture
    {
        private const string Folder = "../docs/checks/room/";
        private const int Cell = 24;

        private static Camera _camera;

        public static void Run(Camera camera, GameObject hamster)
        {
            _camera = camera;
            hamster.SetActive(false);
            var lamp = GameObject.Find("Lamp Light").GetComponent<Light>();
            lamp.enabled = false;
            Turns();
            Copies();
            lamp.enabled = true;
            hamster.SetActive(true);
        }

        // 물건마다 한 줄: 0, 90, 180, 270도. 같은 자리에 하나씩만 놓는다
        private static void Turns()
        {
            RoomPiece[] pieces = Object.FindObjectsByType<RoomPiece>(FindObjectsInactive.Exclude)
                .OrderBy(piece => piece.transform.parent.name == "Room" ? piece.transform.GetSiblingIndex()
                    : piece.transform.parent.GetSiblingIndex())
                .ToArray();
            foreach (RoomPiece piece in pieces)
            {
                piece.gameObject.SetActive(false);
            }

            var rows = new List<Color32[][]>();
            var sizes = new List<Vector2Int>();
            foreach (RoomPiece piece in pieces)
            {
                piece.gameObject.SetActive(true);
                Transform transform = piece.transform;
                Vector3 position = transform.position;
                Quaternion rotation = transform.rotation;
                var cells = new Color32[4][];
                var size = Vector2Int.zero;
                var rects = new RectInt[4];
                for (int turn = 0; turn < 4; turn++)
                {
                    transform.SetPositionAndRotation(new Vector3(-2.9f, position.y, -2.9f),
                        Quaternion.Euler(0f, turn * 90f, 0f) * rotation);
                    rects[turn] = OnScreen(piece.GetComponent<Renderer>().bounds);
                    size = Vector2Int.Max(size, rects[turn].size);
                }
                for (int turn = 0; turn < 4; turn++)
                {
                    transform.SetPositionAndRotation(new Vector3(-2.9f, position.y, -2.9f),
                        Quaternion.Euler(0f, turn * 90f, 0f) * rotation);
                    Texture2D picture = Shoot();
                    var corner = new Vector2Int(
                        Mathf.Clamp(rects[turn].x, 0, picture.width - size.x),
                        Mathf.Clamp(rects[turn].y, 0, picture.height - size.y));
                    cells[turn] = picture.GetPixels(corner.x, corner.y, size.x, size.y).Select(c => (Color32)c).ToArray();
                    Object.DestroyImmediate(picture);
                }
                transform.SetPositionAndRotation(position, rotation);
                piece.gameObject.SetActive(false);
                rows.Add(cells);
                sizes.Add(size);
            }
            foreach (RoomPiece piece in pieces)
            {
                piece.gameObject.SetActive(true);
            }

            int width = sizes.Max(s => s.x) * 4 + Cell * 3;
            int height = sizes.Sum(s => s.y + Cell);
            var sheet = Blank(width, height);
            int y = height;
            for (int row = 0; row < rows.Count; row++)
            {
                y -= sizes[row].y + Cell;
                for (int turn = 0; turn < 4; turn++)
                {
                    sheet.SetPixels32(turn * (sizes.Max(s => s.x) + Cell), y, sizes[row].x, sizes[row].y, rows[row][turn]);
                }
            }
            File.WriteAllBytes(Folder + "rotations.png", sheet.EncodeToPNG());
        }

        // 같은 물건 두 개를 겹쳐 놓은 것과 60개를 놓은 것. 번호를 모두 같게 했을 때와 달라야 선이 생긴 것이다
        private static void Copies()
        {
            Transform room = GameObject.Find("Room").transform;
            GameObject bowl = GameObject.Find("Room/seed_bowl");
            GameObject box = GameObject.Find("Room/mailbox");
            var others = new List<GameObject>();
            foreach (Transform child in room)
            {
                if (child.name != "floor" && child.gameObject.activeSelf)
                {
                    others.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            }

            var two = new List<GameObject>
            {
                Put(box, new Vector3(-3.0f, 0f, -3.0f)), Put(box, new Vector3(-2.75f, 0f, -3.25f)),
                Put(bowl, new Vector3(-4.0f, 0f, -2.4f)), Put(bowl, new Vector3(-3.5f, 0f, -2.9f)),
            };
            Save("two-copies.png", Shoot());
            Measure("2 copies", two);

            var many = new List<GameObject>();
            for (int i = 0; i < 60; i++)
            {
                // 그릇 지름 0.9보다 좁게 놓아 모두 옆 그릇과 닿게 한다
                many.Add(Put(bowl, new Vector3(-0.9f - (i % 8) * 0.62f, 0f, -0.9f - (i / 8) * 0.62f)));
            }
            Save("sixty-copies.png", Shoot());
            Measure("60 copies", many);

            foreach (GameObject other in others)
            {
                other.SetActive(true);
            }
        }

        private static GameObject Put(GameObject source, Vector3 position)
        {
            source.SetActive(true);
            GameObject copy = Object.Instantiate(source, position, source.transform.rotation);
            source.SetActive(false);
            return copy;
        }

        private static void Measure(string name, List<GameObject> copies)
        {
            Color32[] separate = Shoot().GetPixels32();
            int ids = copies.Select(c => c.GetComponentInChildren<RoomPiece>().Id).Distinct().Count();
            foreach (GameObject copy in copies)
            {
                copy.GetComponentInChildren<MeshRenderer>().SetShaderUserValue(1u);
            }
            Color32[] same = Shoot().GetPixels32();
            int lines = separate.Where((pixel, i) => !pixel.Equals(same[i])).Count();
            Debug.Log($"CHECK {name}: distinct ids {ids}/{copies.Count}, line pixels that exist only because ids differ = {lines}");
            foreach (GameObject copy in copies)
            {
                Object.DestroyImmediate(copy);
            }
        }

        private static RectInt OnScreen(Bounds bounds)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            RenderTexture target = _camera.targetTexture;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector3 view = _camera.WorldToViewportPoint(corner);
                var pixel = new Vector2(view.x * target.width, view.y * target.height);
                min = Vector2.Min(min, pixel);
                max = Vector2.Max(max, pixel);
            }
            int x = Mathf.Max(0, Mathf.FloorToInt(min.x) - 2);
            int y = Mathf.Max(0, Mathf.FloorToInt(min.y) - 2);
            return new RectInt(x, y, Math.Min(target.width, Mathf.CeilToInt(max.x) + 2) - x,
                Math.Min(target.height, Mathf.CeilToInt(max.y) + 2) - y);
        }

        private static Texture2D Shoot()
        {
            RenderTexture target = _camera.targetTexture;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(_camera, request);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            return picture;
        }

        private static Texture2D Blank(int width, int height)
        {
            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var white = new Color32[width * height];
            Array.Fill(white, new Color32(255, 255, 255, 255));
            sheet.SetPixels32(white);
            return sheet;
        }

        // 작은 그림은 2배로 키워 저장해야 선이 보인다
        private static void Save(string name, Texture2D low)
        {
            var big = new Texture2D(low.width * 2, low.height * 2, TextureFormat.RGBA32, false);
            Color32[] source = low.GetPixels32();
            var pixels = new Color32[big.width * big.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = source[i / big.width / 2 * low.width + i % big.width / 2];
            }
            big.SetPixels32(pixels);
            File.WriteAllBytes(Folder + name, big.EncodeToPNG());
        }
    }
}
