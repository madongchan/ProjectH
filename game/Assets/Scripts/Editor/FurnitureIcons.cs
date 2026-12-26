using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamster.EditorTools
{
    // 가구점에 쓸 가구 그림. 방 카메라로 가구가 있을 때와 없을 때를 찍어 달라진 점만 남긴다
    internal static class FurnitureIcons
    {
        private const string Folder = "Assets/Sprites/Furniture/";
        private const int Size = 480;

        public static Sprite LoadOrMake(string name, GameObject piece, RoomStage stage)
        {
            string path = Folder + name + ".png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(path, Draw(piece, stage).EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D Draw(GameObject piece, RoomStage stage)
        {
            var camera = stage.Camera.GetComponent<Camera>();
            bool compiling = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            // 햇살과 반짝임은 끄고 찍는다
            Shader.SetGlobalFloat("_RoomStill", 2f);
            float size = camera.orthographicSize;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.orthographicSize = Size * 0.5f / Hamster.Game.PixelRoomCamera.PixelsPerUnit;
            stage.Room.SetActive(false);
            stage.Hamster.gameObject.SetActive(false);
            piece.SetActive(false);
            Color32[] empty = Shoot(camera, target);
            piece.SetActive(true);
            Vector3 position = piece.transform.position;
            // 가구의 가운데가 카메라 앞에 오게 한다
            Bounds bounds = piece.GetComponentInChildren<MeshRenderer>().bounds;
            Vector3 away = bounds.center - camera.transform.position;
            piece.transform.position -= away - Vector3.Project(away, camera.transform.forward);
            Color32[] full = Shoot(camera, target);
            piece.transform.position = position;
            stage.Room.SetActive(true);
            stage.Hamster.gameObject.SetActive(true);
            camera.targetTexture = null;
            camera.orthographicSize = size;
            target.Release();
            Object.DestroyImmediate(target);
            Shader.SetGlobalFloat("_RoomStill", 0f);
            ShaderUtil.allowAsyncCompilation = compiling;
            return Cut(empty, full);
        }

        private static Color32[] Shoot(Camera camera, RenderTexture target)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = previous;
            Color32[] pixels = picture.GetPixels32();
            Object.DestroyImmediate(picture);
            return pixels;
        }

        private static Texture2D Cut(Color32[] empty, Color32[] full)
        {
            int left = Size, bottom = Size, right = -1, top = -1;
            for (int i = 0; i < full.Length; i++)
            {
                if (full[i].Equals(empty[i]))
                {
                    full[i] = new Color32(0, 0, 0, 0);
                    continue;
                }
                full[i].a = 255;
                left = Mathf.Min(left, i % Size);
                right = Mathf.Max(right, i % Size);
                bottom = Mathf.Min(bottom, i / Size);
                top = Mathf.Max(top, i / Size);
            }

            var icon = new Texture2D(right - left + 1, top - bottom + 1, TextureFormat.RGBA32, false);
            for (int y = 0; y < icon.height; y++)
            {
                for (int x = 0; x < icon.width; x++)
                {
                    icon.SetPixel(x, y, full[(bottom + y) * Size + left + x]);
                }
            }
            return icon;
        }
    }
}
