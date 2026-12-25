using System;
using System.IO;
using System.Text.RegularExpressions;
using Hamster.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hamster.EditorTools
{
    // 창 없이 RoomTest를 찍어 기준 그림과 나란히 놓고, 도트와 떨림을 픽셀로 검사한다
    public static class RoomCapture
    {
        private const string Folder = "../docs/checks/room/";
        private const string Reference = "../docs/art/ref/room-pixel.png";
        private const string Light = "Assets/Shaders/RoomLight.hlsl";
        // 반짝임을 늘 같은 장(0.45초)에서 찍는다
        private const float Clock = 0.45f;

        private static PixelRoomCamera _room;
        private static BillboardSprite _billboard;
        private static Camera _roomCamera;
        private static Camera _screenCamera;

        public static void Run()
        {
            int quality = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Mobile"), true);
            ShaderUtil.allowAsyncCompilation = false;
            Shader.SetGlobalFloat("_RoomClock", Clock);
            EditorSceneManager.OpenScene(RoomSceneBuilder.ScenePath);
            _room = Object.FindAnyObjectByType<PixelRoomCamera>();
            _billboard = Object.FindAnyObjectByType<BillboardSprite>();
            _roomCamera = _room.GetComponent<Camera>();
            _screenCamera = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include).worldCamera;
            Directory.CreateDirectory(Folder);

            Transform hamster = _billboard.transform.parent;
            Vector3 front = hamster.position;
            Texture2D tall = Shoot(1080, 2400);
            Save(tall, "room-1080x2400.png");
            Texture2D wide = Shoot(1080, 1440);
            Save(wide, "room-1080x1440.png");
            CheckHamster(wide);
            CheckPalette();
            // 침대와 창턱 사이는 햄스터보다 좁아서, 이 그림에서는 침대를 벽에서 떼어 놓는다
            Transform bed = GameObject.Find("Room/bed").transform;
            bed.position += new Vector3(-0.55f, 0f, 0f);
            hamster.position = RoomSceneBuilder.Behind;
            Save(Shoot(1080, 1440), "hamster-behind.png");
            bed.position -= new Vector3(-0.55f, 0f, 0f);
            hamster.position = front;
            Save(Shoot(1080, 1440), "hamster-front.png");
            Compare(wide);
            CompareLamp(wide);
            CheckLeftover(1179, 2556);
            // 여기부터는 점을 비교하므로 지나가는 빛, 먼지, 별을 끈다
            Shader.SetGlobalFloat("_RoomStill", 1f);
            RoomPieceCapture.Run(_roomCamera, hamster.gameObject);

            CheckWalk(front, new Vector3(-2.5f, 0.082f, -3.95f));
            hamster.position = front;
            CheckPan();
            Shader.SetGlobalFloat("_RoomStill", 0f);
            Shader.SetGlobalFloat("_RoomClock", 0f);
            QualitySettings.SetQualityLevel(quality, true);
            Debug.Log("CAPTURE done");
        }

        private static Texture2D Shoot(int width, int height)
        {
            var final = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _screenCamera.targetTexture = final;
            _room.Apply(width, height);
            _billboard.Place();
            Canvas.ForceUpdateCanvases();
            Render(_roomCamera, _roomCamera.targetTexture);
            Render(_screenCamera, final);
            Texture2D picture = Read(final);
            _screenCamera.targetTexture = null;
            final.Release();
            Object.DestroyImmediate(final);
            return picture;
        }

        private static void Render(Camera camera, RenderTexture destination)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = destination };
            RenderPipeline.SubmitRenderRequest(camera, request);
        }

        private static Texture2D Read(RenderTexture source)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = source;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            return picture;
        }

        private static void Save(Texture2D picture, string name)
        {
            File.WriteAllBytes(Folder + name, picture.EncodeToPNG());
        }

        private static Texture2D Load(string path)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            picture.LoadImage(File.ReadAllBytes(path));
            return picture;
        }

        private static void Compare(Texture2D unity)
        {
            Texture2D reference = Load(Reference);
            var both = new Texture2D(reference.width + 24 + unity.width, unity.height, TextureFormat.RGBA32, false);
            var white = new Color32[both.width * both.height];
            Array.Fill(white, new Color32(255, 255, 255, 255));
            both.SetPixels32(white);
            both.SetPixels32(0, 0, reference.width, reference.height, reference.GetPixels32());
            both.SetPixels32(reference.width + 24, 0, unity.width, unity.height, unity.GetPixels32());
            Save(both, "compare-reference-unity.png");
        }

        private static void CompareLamp(Texture2D on)
        {
            var lamp = GameObject.Find("Lamp Light").GetComponent<Light>();
            lamp.enabled = false;
            Texture2D off = Shoot(on.width, on.height);
            lamp.enabled = true;
            var both = new Texture2D(on.width * 2 + 24, on.height, TextureFormat.RGBA32, false);
            var white = new Color32[both.width * both.height];
            Array.Fill(white, new Color32(255, 255, 255, 255));
            both.SetPixels32(white);
            both.SetPixels32(0, 0, on.width, on.height, on.GetPixels32());
            both.SetPixels32(on.width + 24, 0, off.width, off.height, off.GetPixels32());
            Save(both, "lamp.png");
        }

        // 정수 배로 나누어떨어지지 않는 화면에도 검은 픽셀이 남지 않아야 한다
        private static void CheckLeftover(int width, int height)
        {
            int black = 0;
            foreach (Color32 pixel in Shoot(width, height).GetPixels32())
            {
                black += pixel.r + pixel.g + pixel.b < 30 ? 1 : 0;
            }
            Debug.Log($"CHECK leftover {width}x{height}: black pixels = {black}, low {_roomCamera.targetTexture.width}x{_roomCamera.targetTexture.height}");
        }

        // 햄스터 그림의 불투명한 도트가 화면에 2배 크기로, 색 그대로 있는지 센다
        private static void CheckHamster(Texture2D screen)
        {
            Texture2D source = Load("Assets/Sprites/Hamster/hamster.png");
            Sprite sprite = _billboard.GetComponent<SpriteRenderer>().sprite;
            Transform view = _roomCamera.transform;
            Vector3 offset = _billboard.transform.position - view.position;
            RenderTexture low = _roomCamera.targetTexture;
            int scale = screen.width / low.width;
            int left = Mathf.RoundToInt(Vector3.Dot(offset, view.right) * 60f + low.width * 0.5f - sprite.pivot.x);
            int bottom = Mathf.RoundToInt(Vector3.Dot(offset, view.up) * 60f + low.height * 0.5f - sprite.pivot.y);

            Color32[] texels = source.GetPixels32();
            Color32[] pixels = screen.GetPixels32();
            int total = 0;
            int exact = 0;
            int worst = 0;
            for (int y = 0; y < source.height; y++)
            {
                for (int x = 0; x < source.width; x++)
                {
                    Color32 texel = texels[y * source.width + x];
                    if (texel.a < 255)
                    {
                        continue;
                    }
                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            Color32 pixel = pixels[((bottom + y) * scale + dy) * screen.width + (left + x) * scale + dx];
                            int difference = Difference(pixel, texel);
                            total++;
                            exact += difference <= 1 ? 1 : 0;
                            worst = Mathf.Max(worst, difference);
                        }
                    }
                }
            }
            Debug.Log($"CHECK hamster pixels {exact}/{total} within 1 level, worst {worst}, at {left},{bottom} scale {scale}");
        }

        // 작은 그림의 색이 32색 3단계를 밝힌 색, 외곽선, 배경 중 무엇인지 센다. 햇살과 반짝임은 끄고 찍는다
        private static void CheckPalette()
        {
            Texture2D palette = Load("Assets/Models/Room/palette.png");
            _billboard.gameObject.transform.parent.gameObject.SetActive(false);
            Shader.SetGlobalFloat("_RoomStill", 2f);
            Render(_roomCamera, _roomCamera.targetTexture);
            Texture2D low = Read(_roomCamera.targetTexture);
            Shader.SetGlobalFloat("_RoomStill", 0f);
            _billboard.gameObject.transform.parent.gameObject.SetActive(true);

            Color32[] colors = Brightened(palette.GetPixels32());
            int surface = 0;
            Color32[] pixels = low.GetPixels32();
            foreach (Color32 pixel in pixels)
            {
                foreach (Color32 color in colors)
                {
                    if (Difference(pixel, color) <= 1)
                    {
                        surface++;
                        break;
                    }
                }
            }
            Debug.Log($"CHECK palette surface pixels {surface}/{pixels.Length} (rest is backdrop and outline)");
        }

        // RoomLight.hlsl의 명도 식. 두 값은 그 파일에서 읽는다
        private static Color32[] Brightened(Color32[] colors)
        {
            string shader = File.ReadAllText(Light);
            float Value(string name) => float.Parse(Regex.Match(shader, name + @" = ([0-9.]+);").Groups[1].Value,
                System.Globalization.CultureInfo.InvariantCulture);
            float lift = Value("RoomLift");
            float saturation = Value("RoomSaturation");
            return Array.ConvertAll(colors, source =>
            {
                Color color = source;
                color += lift * color * (Color.white - color);
                float grey = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
                float Channel(float value) => Mathf.Min(Mathf.Clamp01(grey + (value - grey) * saturation), 254f / 255f);
                return (Color32)new Color(Channel(color.r), Channel(color.g), Channel(color.b));
            });
        }

        // 햄스터가 조금씩 움직일 때 햄스터 둘레 밖의 픽셀은 하나도 바뀌면 안 된다
        private static void CheckWalk(Vector3 from, Vector3 to)
        {
            Transform hamster = _billboard.transform.parent;
            hamster.position = from;
            Shoot(1080, 1440);
            Color32[] previous = Low();
            Vector2Int previousAt = OnScreen(from);
            int stray = 0;
            for (int frame = 1; frame <= 40; frame++)
            {
                Vector3 position = Vector3.MoveTowards(from, to, frame * 0.6f / 60f);
                hamster.position = position;
                _billboard.Place();
                Color32[] current = Low();
                Vector2Int at = OnScreen(position);
                stray += Changed(previous, current, previousAt, at);
                previous = current;
                previousAt = at;
            }
            Debug.Log($"CHECK walk 40 frames: changed pixels away from the hamster = {stray}");
        }

        private static Vector2Int OnScreen(Vector3 position)
        {
            Vector3 point = _roomCamera.WorldToViewportPoint(position);
            RenderTexture low = _roomCamera.targetTexture;
            return new Vector2Int((int)(point.x * low.width), (int)(point.y * low.height));
        }

        private static int Changed(Color32[] a, Color32[] b, Vector2Int first, Vector2Int second)
        {
            int width = _roomCamera.targetTexture.width;
            int count = 0;
            for (int i = 0; i < a.Length; i++)
            {
                var pixel = new Vector2Int(i % width, i / width);
                if (!Near(pixel, first) && !Near(pixel, second) && Difference(a[i], b[i]) > 0)
                {
                    count++;
                }
            }
            return count;
        }

        // 그림 66x93과 발 그림자(반지름 36x21)가 들어가는 상자
        private static bool Near(Vector2Int pixel, Vector2Int feet)
        {
            return Mathf.Abs(pixel.x - feet.x) <= 40 && pixel.y - feet.y >= -24 && pixel.y - feet.y <= 100;
        }

        // 카메라를 1픽셀보다 잘게 옮겨도 그림은 정수 픽셀만큼 밀리기만 해야 한다
        private static void CheckPan()
        {
            Transform hamster = _billboard.transform.parent;
            hamster.gameObject.SetActive(false);
            Vector3 focus = _room.Focus;
            Vector3 right = Quaternion.Euler(0f, 45f, 0f) * Vector3.right;
            _room.SnapPosition();
            Color32[] first = Low();
            Vector3 origin = _roomCamera.transform.position;
            int width = _roomCamera.targetTexture.width;
            int height = _roomCamera.targetTexture.height;
            int worst = 0;
            for (int frame = 1; frame <= 24; frame++)
            {
                _room.Focus = focus + right * (frame * 0.3f / 60f) + Vector3.forward * (frame * 0.2f / 60f);
                _room.SnapPosition();
                Color32[] current = Low();
                Vector3 moved = _roomCamera.transform.position - origin;
                int dx = Mathf.RoundToInt(Vector3.Dot(moved, _roomCamera.transform.right) * 60f);
                int dy = Mathf.RoundToInt(Vector3.Dot(moved, _roomCamera.transform.up) * 60f);
                int different = 0;
                // 화면 가장자리 1픽셀은 밖의 이웃이 없어 외곽선이 달라지므로 뺀다
                for (int y = Mathf.Max(1, 1 - dy); y < Mathf.Min(height - 1, height - 1 - dy); y++)
                {
                    for (int x = Mathf.Max(1, 1 - dx); x < Mathf.Min(width - 1, width - 1 - dx); x++)
                    {
                        // 배경 그러데이션은 화면에 붙어 있으므로 3단계까지는 같은 것으로 본다
                        if (Difference(current[y * width + x], first[(y + dy) * width + x + dx]) > 3)
                        {
                            different++;
                        }
                    }
                }
                worst = Mathf.Max(worst, different);
            }
            Debug.Log($"CHECK pan 24 frames: worst pixels that are not a plain shift = {worst}");
            _room.Focus = focus;
            _room.SnapPosition();
            hamster.gameObject.SetActive(true);
        }

        private static Color32[] Low()
        {
            Render(_roomCamera, _roomCamera.targetTexture);
            Texture2D low = Read(_roomCamera.targetTexture);
            Color32[] pixels = low.GetPixels32();
            Object.DestroyImmediate(low);
            return pixels;
        }

        private static int Difference(Color32 a, Color32 b)
        {
            return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        }
    }
}
