using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public static class FbxAssetPipelineSetup
    {
        public const string DefaultSourceFbxDir = @"D:\LoketNusantara_Assets\FBX";
        public const string TargetFbxDir = "Assets/Art/FBX";
        public const string TargetMaterialsDir = "Assets/Art/Materials";
        public const string RoomPrefabPath = "Assets/Prefabs/Room/Room_LoketUtama.prefab";

        private static readonly string[] TribeNames = { "Batak", "Jawa", "Sunda", "Minang", "Papua", "Bali" };

        private static readonly string[] PropNames =
        {
            "Prop_Batak_KopiUlos",
            "Prop_Jawa_BlangkonWedang",
            "Prop_Sunda_Angklung",
            "Prop_Minang_MiniGadang",
            "Prop_Papua_Tifa",
            "Prop_Bali_UkiranCanang"
        };

        private static readonly (string BoneName, string HumanName)[] MecanimBonePairs =
        {
            ("Hips", "Hips"),
            ("Spine", "Spine"),
            ("Chest", "Chest"),
            ("UpperChest", "UpperChest"),
            ("Neck", "Neck"),
            ("Head", "Head"),
            ("LeftShoulder", "LeftShoulder"),
            ("LeftUpperArm", "LeftUpperArm"),
            ("LeftLowerArm", "LeftLowerArm"),
            ("LeftHand", "LeftHand"),
            ("RightShoulder", "RightShoulder"),
            ("RightUpperArm", "RightUpperArm"),
            ("RightLowerArm", "RightLowerArm"),
            ("RightHand", "RightHand"),
            ("LeftUpperLeg", "LeftUpperLeg"),
            ("LeftLowerLeg", "LeftLowerLeg"),
            ("LeftFoot", "LeftFoot"),
            ("LeftToes", "LeftToes"),
            ("RightUpperLeg", "RightUpperLeg"),
            ("RightLowerLeg", "RightLowerLeg"),
            ("RightFoot", "RightFoot"),
            ("RightToes", "RightToes")
        };

        [MenuItem("Tools/Loket Nusantara/1. Import & Configure 3D Assets")]
        public static void RunBatchSetup()
        {
            ImportAndConfigureAllFbx(DefaultSourceFbxDir);
        }

        public static void ImportAndConfigureAllFbx(string sourceDir = DefaultSourceFbxDir)
        {
            if (!Directory.Exists(sourceDir))
            {
                throw new DirectoryNotFoundException($"Source FBX directory not found: {sourceDir}");
            }

            EnsureFolder("Assets/Art");
            EnsureFolder(TargetFbxDir);
            EnsureFolder(TargetMaterialsDir);
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Prefabs/Room");
            EnsureFolder("Assets/Prefabs/NPCs");
            EnsureFolder("Assets/Prefabs/Props");

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".fbx" || ext == ".png")
                {
                    string dest = Path.Combine(TargetFbxDir, Path.GetFileName(file));
                    File.Copy(file, dest, overwrite: true);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureTextures();
            ConfigureRoomModelImporter();
            foreach (string tribe in TribeNames)
            {
                ConfigureNpcHumanoidImporter($"{TargetFbxDir}/NPC_{tribe}.fbx");
            }
            foreach (string prop in PropNames)
            {
                ConfigureStaticModelImporter($"{TargetFbxDir}/{prop}.fbx");
            }

            AnimatorController sharedController = NpcAnimationGenerator.GenerateSharedControllerAndClips();

            BuildRoomPrefab();
            foreach (string tribe in TribeNames)
            {
                BuildNpcPrefab(tribe, sharedController);
            }
            foreach (string prop in PropNames)
            {
                BuildPropPrefab(prop);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[LoketNusantara] All 13 FBX assets, materials, Humanoid rigs, animations, and prefabs configured.");
        }

        private static void ConfigureTextures()
        {
            foreach (string pngPath in Directory.GetFiles(TargetFbxDir, "*.png"))
            {
                string assetPath = pngPath.Replace('\\', '/');
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter texImporter)
                {
                    bool isNormal = assetPath.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase);
                    bool isAo = assetPath.EndsWith("_AO.png", StringComparison.OrdinalIgnoreCase);

                    if (isNormal)
                    {
                        texImporter.textureType = TextureImporterType.NormalMap;
                        texImporter.sRGBTexture = false;
                    }
                    else
                    {
                        texImporter.textureType = TextureImporterType.Default;
                        texImporter.sRGBTexture = !isAo;
                    }

                    texImporter.maxTextureSize = 2048;
                    texImporter.SaveAndReimport();
                }
            }
        }

        private static void ConfigureRoomModelImporter()
        {
            ConfigureStaticModelImporter($"{TargetFbxDir}/Room_LoketUtama.fbx");
        }

        private static void ConfigureStaticModelImporter(string fbxPath)
        {
            if (AssetImporter.GetAtPath(fbxPath) is ModelImporter importer)
            {
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureNpcHumanoidImporter(string fbxPath)
        {
            if (!(AssetImporter.GetAtPath(fbxPath) is ModelImporter importer))
            {
                throw new InvalidOperationException($"Missing ModelImporter at {fbxPath}");
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importBlendShapes = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();

            var loadedRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var anim = loadedRoot != null ? loadedRoot.GetComponent<Animator>() : null;
            if (anim != null && anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman)
            {
                return;
            }

            if (loadedRoot == null)
            {
                throw new InvalidOperationException($"Failed loading FBX root GameObject at {fbxPath}");
            }

            HumanDescription desc = BuildExplicitHumanDescription(loadedRoot);
            importer.humanDescription = desc;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }

        private static HumanDescription BuildExplicitHumanDescription(GameObject root)
        {
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            var skeletonList = new List<SkeletonBone>(allTransforms.Length);
            var transformByName = new Dictionary<string, Transform>(StringComparer.Ordinal);

            foreach (Transform t in allTransforms)
            {
                transformByName[t.name] = t;
                skeletonList.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale
                });
            }

            var humanList = new List<HumanBone>(MecanimBonePairs.Length);
            foreach (var pair in MecanimBonePairs)
            {
                if (transformByName.ContainsKey(pair.BoneName))
                {
                    var hb = new HumanBone
                    {
                        boneName = pair.BoneName,
                        humanName = pair.HumanName
                    };
                    hb.limit.useDefaultValues = true;
                    humanList.Add(hb);
                }
            }

            return new HumanDescription
            {
                human = humanList.ToArray(),
                skeleton = skeletonList.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };
        }

        private static void BuildRoomPrefab()
        {
            var sourceRoom = AssetDatabase.LoadAssetAtPath<GameObject>($"{TargetFbxDir}/Room_LoketUtama.fbx");
            if (sourceRoom == null)
            {
                throw new InvalidOperationException("Room_LoketUtama.fbx failed to import.");
            }

            var roomMaterials = new Dictionary<string, Material>(StringComparer.Ordinal)
            {
                ["M_Wood_Teak"] = CreateOrUpdateRoomPbrMaterial("M_Wood_Teak", new Color(0.46f, 0.27f, 0.14f), 0.35f, 0f),
                ["M_Wood_Dark"] = CreateOrUpdateRoomPbrMaterial("M_Wood_Dark", new Color(0.20f, 0.12f, 0.08f), 0.30f, 0f),
                ["M_Metal_Brass"] = CreateOrUpdateRoomPbrMaterial("M_Metal_Brass", new Color(0.82f, 0.66f, 0.28f), 0.72f, 0.85f),
                ["M_Metal_DarkSteel"] = CreateOrUpdateRoomPbrMaterial("M_Metal_DarkSteel", new Color(0.18f, 0.20f, 0.22f), 0.55f, 0.75f),
                ["M_Chair_Leather"] = CreateOrUpdateRoomPbrMaterial("M_Chair_Leather", new Color(0.24f, 0.15f, 0.12f), 0.40f, 0f),
                ["M_Room_Wall"] = CreateOrUpdateRoomPbrMaterial("M_Room_Wall", new Color(0.84f, 0.79f, 0.70f), 0.15f, 0f),
                ["M_Room_Wainscot"] = CreateOrUpdateRoomPbrMaterial("M_Room_Wainscot", new Color(0.35f, 0.22f, 0.13f), 0.28f, 0f),
                ["M_Room_Floor"] = CreateOrUpdateRoomPbrMaterial("M_Room_Floor", new Color(0.56f, 0.49f, 0.40f), 0.32f, 0f),
                ["M_Room_Ceiling"] = CreateOrUpdateRoomPbrMaterial("M_Room_Ceiling", new Color(0.90f, 0.88f, 0.83f), 0.10f, 0f),
                ["M_OfficeProps_Atlas"] = CreateOrUpdateRoomPbrMaterial("M_OfficeProps_Atlas", new Color(0.75f, 0.68f, 0.56f), 0.32f, 0f),
                ["M_Nameplate_Face"] = CreateOrUpdateRoomPbrMaterial("M_Nameplate_Face", new Color(0.12f, 0.09f, 0.07f), 0.45f, 0.2f),
                ["M_PanoramaDynamic"] = CreateOrUpdateSolidMaterial("M_PanoramaDynamic", Color.white, 0.12f, 0f),
                ["M_IndicatorBulb_Desk"] = CreateOrUpdateEmissiveMaterial("M_IndicatorBulb_Desk", new Color(0.98f, 0.93f, 0.80f), new Color(0.65f, 0.58f, 0.42f)),
                ["M_IndicatorBulb_Door"] = CreateOrUpdateEmissiveMaterial("M_IndicatorBulb_Door", new Color(0.98f, 0.93f, 0.80f), new Color(0.65f, 0.58f, 0.42f))
            };

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sourceRoom);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "Room_LoketUtama";

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string rawName = mats[i] != null ? mats[i].name : string.Empty;
                    foreach (var kv in roomMaterials)
                    {
                        if (rawName.StartsWith(kv.Key, StringComparison.Ordinal))
                        {
                            mats[i] = kv.Value;
                            break;
                        }
                    }
                }
                renderer.sharedMaterials = mats;
            }

            PrefabUtility.SaveAsPrefabAsset(instance, RoomPrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        private static void BuildNpcPrefab(string tribe, AnimatorController sharedController)
        {
            string fbxPath = $"{TargetFbxDir}/NPC_{tribe}.fbx";
            string texPath = $"{TargetFbxDir}/NPC_{tribe}_BaseColor.png";
            string normalPath = $"{TargetFbxDir}/NPC_{tribe}_Normal.png";
            string aoPath = $"{TargetFbxDir}/NPC_{tribe}_AO.png";
            string prefabPath = $"Assets/Prefabs/NPCs/NPC_{tribe}.prefab";

            GameObject sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Avatar modelAvatar = LoadSubAssetAvatar(fbxPath);
            Material mat = CreateOrUpdateTexturedMaterial($"M_NPC_{tribe}", texPath, smoothness: 0.22f, normalAssetPath: normalPath, aoAssetPath: aoPath);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sourceModel);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = $"NPC_{tribe}";

            Animator animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }
            if (modelAvatar != null)
            {
                animator.avatar = modelAvatar;
            }
            animator.runtimeAnimatorController = sharedController;
            animator.applyRootMotion = false;

            AudioSource voiceSource = instance.GetComponent<AudioSource>();
            if (voiceSource == null)
            {
                voiceSource = instance.AddComponent<AudioSource>();
            }
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0.25f;

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = mat;
                }
                r.sharedMaterials = slots;
            }

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        private static void BuildPropPrefab(string propName)
        {
            string fbxPath = $"{TargetFbxDir}/{propName}.fbx";
            string texPath = $"{TargetFbxDir}/{propName}_BaseColor.png";
            string prefabPath = $"Assets/Prefabs/Props/{propName}.prefab";

            GameObject sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Material mat = CreateOrUpdateTexturedMaterial($"M_{propName}", texPath, smoothness: 0.30f);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sourceModel);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = propName;

            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = mat;
                }
                r.sharedMaterials = slots;
            }

            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        private static Avatar LoadSubAssetAvatar(string fbxPath)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Avatar av)
                {
                    return av;
                }
            }
            return null;
        }

        public static Material CreateOrUpdateRoomPbrMaterial(string matName, Color fallbackColor, float smoothness, float metallic)
        {
            Material mat = CreateOrUpdateSolidMaterial(matName, fallbackColor, smoothness, metallic);
            string baseColorPath = $"{TargetFbxDir}/{matName}_BaseColor.png";
            string normalPath = $"{TargetFbxDir}/{matName}_Normal.png";
            string aoPath = $"{TargetFbxDir}/{matName}_AO.png";

            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            if (baseTex != null)
            {
                mat.color = Color.white;
                mat.mainTexture = baseTex;
            }
            else
            {
                mat.mainTexture = null;
                mat.color = fallbackColor;
            }

            ApplyOptionalNormalAndAo(mat, normalPath, aoPath);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTexturedMaterial(
            string matName,
            string texAssetPath,
            float smoothness,
            string normalAssetPath = null,
            string aoAssetPath = null)
        {
            string path = $"{TargetMaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
            mat.color = Color.white;
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", smoothness);
            ApplyOptionalNormalAndAo(mat, normalAssetPath, aoAssetPath);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyOptionalNormalAndAo(Material mat, string normalAssetPath, string aoAssetPath)
        {
            if (mat == null)
            {
                return;
            }

            Texture2D normalTex = !string.IsNullOrEmpty(normalAssetPath)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalAssetPath)
                : null;
            if (normalTex != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 1.0f);
            }
            else
            {
                mat.DisableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", null);
            }

            Texture2D aoTex = !string.IsNullOrEmpty(aoAssetPath)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(aoAssetPath)
                : null;
            mat.SetTexture("_OcclusionMap", aoTex);
            if (aoTex != null)
            {
                mat.SetFloat("_OcclusionStrength", 1.0f);
            }
        }

        private static Material CreateOrUpdateSolidMaterial(string matName, Color color, float smoothness, float metallic)
        {
            string path = $"{TargetMaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateEmissiveMaterial(string matName, Color albedo, Color emission)
        {
            Material mat = CreateOrUpdateSolidMaterial(matName, albedo, 0.75f, 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') ?? "Assets";
            string folderName = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
