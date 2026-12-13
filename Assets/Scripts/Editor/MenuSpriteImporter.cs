using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public static class MenuSpriteImporter
    {
        public const string DefaultSourceFolder = @"D:\LoketNusantara_Assets\LoketNusantara_MenuSprites";
        public const string TargetResourcesFolder = "Assets/Resources/UI/MainMenu";
        public const string DefaultGameplaySourceFolder = @"D:\LoketNusantara_Assets\LoketNusantara_GameplaySprites";
        public const string TargetGameplayResourcesFolder = "Assets/Resources/UI/GameplayHUD";
        public const string DefaultReportSourceFolder = @"D:\LoketNusantara_Assets\LoketNusantara_ReportSprites";
        public const string TargetReportResourcesFolder = "Assets/Resources/UI/ShiftReport";

        [MenuItem("Tools/Loket Nusantara/6. Import Custom Main Menu Sprites")]
        public static void RunMenuImport()
        {
            int count = ImportFromFolder(DefaultSourceFolder, TargetResourcesFolder);
            Debug.Log($"[MenuSpriteImporter] Imported {count} custom main menu sprites into {TargetResourcesFolder}");
        }

        [MenuItem("Tools/Loket Nusantara/7. Import Custom Gameplay HUD Sprites")]
        public static void RunGameplayMenuImport()
        {
            int count = ImportFromFolder(DefaultGameplaySourceFolder, TargetGameplayResourcesFolder);
            Debug.Log($"[MenuSpriteImporter] Imported {count} custom gameplay HUD sprites into {TargetGameplayResourcesFolder}");
        }

        [MenuItem("Tools/Loket Nusantara/8. Import Custom Shift Report Sprites")]
        public static void RunReportSpritesImport()
        {
            int count = ImportFromFolder(DefaultReportSourceFolder, TargetReportResourcesFolder);
            Debug.Log($"[MenuSpriteImporter] Imported {count} custom shift report sprites into {TargetReportResourcesFolder}");
        }

        public static void RunBatchImport()
        {
            int menuCount = ImportFromFolder(DefaultSourceFolder, TargetResourcesFolder);
            int hudCount = ImportFromFolder(DefaultGameplaySourceFolder, TargetGameplayResourcesFolder);
            int reportCount = ImportFromFolder(DefaultReportSourceFolder, TargetReportResourcesFolder);
            Debug.Log($"[MenuSpriteImporter] Batch imported {menuCount} menu sprites, {hudCount} gameplay HUD sprites, and {reportCount} shift report sprites.");
        }

        public static int ImportFromFolder(string sourceFolder, string targetResourcesFolder = TargetResourcesFolder)
        {
            if (string.IsNullOrWhiteSpace(sourceFolder) || !Directory.Exists(sourceFolder))
            {
                Debug.LogWarning($"[MenuSpriteImporter] Source folder not found: {sourceFolder}");
                return 0;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string targetAbsDir = Path.Combine(projectRoot, targetResourcesFolder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(targetAbsDir);

            string[] pngFiles = Directory.GetFiles(sourceFolder, "*.png", SearchOption.TopDirectoryOnly);
            int imported = 0;

            foreach (string srcPath in pngFiles)
            {
                string fileName = Path.GetFileName(srcPath);
                if (fileName.StartsWith("_Preview", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string dstAbsPath = Path.Combine(targetAbsDir, fileName);
                File.Copy(srcPath, dstAbsPath, overwrite: true);

                string assetPath = $"{targetResourcesFolder}/{fileName}";
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = 4096;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }

                imported++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return imported;
        }
    }
}
