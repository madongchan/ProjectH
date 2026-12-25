using UnityEditor;
using UnityEngine;

namespace Hamster.EditorTools
{
    // Assets/Art 아래 그림과 모델이 도트를 뭉개지 않게 가져온다
    public sealed class ArtImportRules : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/Art/";
        private const float PixelsPerUnit = 60f;

        public override uint GetVersion()
        {
            return 1;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = PixelsPerUnit;

            // 팔레트는 색 표, 나머지는 발 밑이 기준점인 그림
            if (assetPath.EndsWith("palette.png"))
            {
                importer.textureType = TextureImporterType.Default;
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ArtFolder))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Off;
        }
    }
}
