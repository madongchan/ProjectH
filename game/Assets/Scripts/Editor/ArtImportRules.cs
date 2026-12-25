using UnityEditor;
using UnityEngine;

namespace Hamster.EditorTools
{
    // Assets/Sprites와 Assets/Models 아래 그림과 모델이 도트를 뭉개지 않게 가져온다
    public sealed class ArtImportRules : AssetPostprocessor
    {
        private const string SpriteFolder = "Assets/Sprites/";
        private const string ModelFolder = "Assets/Models/";
        private const float PixelsPerUnit = 60f;

        public override uint GetVersion()
        {
            return 2;
        }

        private bool IsArt()
        {
            return assetPath.StartsWith(SpriteFolder) || assetPath.StartsWith(ModelFolder);
        }

        private void OnPreprocessTexture()
        {
            if (!IsArt())
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            // 압축과 자르기 방식은 처음 가져올 때만 정한다. 나중에 동작 띠를 자르거나 압축해도 되돌리지 않는다
            bool first = importer.importSettingsMissing;
            if (first)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = PixelsPerUnit;

            // 팔레트는 색 표, 나머지는 그림
            if (assetPath.EndsWith("palette.png"))
            {
                importer.textureType = TextureImporterType.Default;
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (first)
            {
                settings.spriteMode = (int)SpriteImportMode.Single;
            }
            // 동전과 판 그림은 가운데가 기준점이어야 물리의 원과 겹친다
            bool centered = assetPath.StartsWith(SpriteFolder + "Coins/") || assetPath.StartsWith(SpriteFolder + "Board/");
            settings.spriteAlignment = (int)(centered ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        private void OnPreprocessModel()
        {
            if (!IsArt())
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
