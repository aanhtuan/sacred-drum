using System;
using System.Linq;
using SacredDrum.Gameplay;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SacredDrum.EditorTools
{
    public static class FieldIconImporter
    {
        private const string Path = "Assets/Resources/" + FieldItemCatalog.IconResource + ".png";
        // Alpha bounds from the supplied atlas, padded to retain its original silhouette edges.
        private static readonly RectInt[] Source = {
            new(105, 91, 215, 269), new(479, 11, 262, 369), new(862, 30, 255, 347),
            new(1219, 103, 319, 257), new(1595, 30, 341, 349),
            new(42, 428, 335, 328), new(464, 420, 296, 337), new(860, 426, 246, 326),
            new(1216, 431, 322, 319), new(1608, 411, 343, 366),
        };

        [MenuItem("SacredDrum/LDtk Level 1/Slice inventory icons")]
        public static void Import()
        {
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(Path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Inventory atlas is missing.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 640;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != 1983 || height != 793) throw new InvalidOperationException("Unexpected inventory atlas dimensions.");

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects().ToDictionary(frame => frame.name);
            var sprites = FieldItemCatalog.Items.Select((item, index) =>
            {
                string name = item.Id.ToString();
                var box = Source[index];
                return new SpriteRect
                {
                    name = name,
                    rect = new Rect(box.x, height - box.yMax, box.width, box.height),
                    alignment = SpriteAlignment.Center,
                    spriteID = previous.TryGetValue(name, out var old) ? old.spriteID : GUID.Generate(),
                };
            }).ToArray();
            provider.SetSpriteRects(sprites);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(sprites.Select(sprite => new SpriteNameFileIdPair(sprite.name, sprite.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }
    }
}
