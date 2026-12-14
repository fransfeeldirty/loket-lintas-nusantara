using System;
using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using LoketNusantara.Voice;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Whisper;

namespace LoketNusantara.Editor
{
    public static class LoketSceneAndBuildBuilder
    {
        public const string MainScenePath = "Assets/Scenes/LoketMain.unity";
        public const string Win64ExePath = "Builds/Win64/LoketLintasNusantara.exe";

        [MenuItem("Tools/Loket Nusantara/3. Build LoketMain Scene")]
        public static void BuildMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.48f, 0.40f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.30f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.12f, 0.09f);

            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxAssetPipelineSetup.RoomPrefabPath);
            if (roomPrefab == null)
            {
                throw new InvalidOperationException($"Missing room prefab at {FbxAssetPipelineSetup.RoomPrefabPath}");
            }

            GameObject roomGo = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            roomGo.name = "Room_LoketUtama";
            roomGo.transform.position = Vector3.zero;
            // Preserve roomPrefab.transform.rotation (-90 X from Blender FBX) so floor stays horizontal!
            RoomStageController roomStage = roomGo.AddComponent<RoomStageController>();
            roomStage.BindRoomHierarchy(roomGo.transform);

            Vector3 deskCenter = roomStage.DeskWorldCenter;
            Vector3 seatFloorPos = roomStage.SeatedNpcWorldPosition;
            Vector3 doorFloorPos = roomStage.DoorwayEntryWorldPosition;
            Vector3 toPlayerDir = roomStage.PlayerSideForwardDirection;
            float floorY = roomStage.FloorTopWorldY;

            CreateRoomPointLight(
                "MainKeyWarmLight",
                new Vector3(deskCenter.x + 0.85f, floorY + 2.35f, deskCenter.z) + toPlayerDir * 0.45f,
                new Color(1.0f, 0.92f, 0.80f),
                range: 9f,
                intensity: 1.95f,
                shadows: LightShadows.Soft);
            CreateRoomPointLight(
                "NpcFillSoftLight",
                new Vector3(deskCenter.x - 1.15f, floorY + 1.85f, deskCenter.z) + toPlayerDir * 0.55f,
                new Color(0.88f, 0.92f, 1.0f),
                range: 6.5f,
                intensity: 0.72f,
                shadows: LightShadows.None);
            CreateRoomPointLight(
                "NpcRimGoldLight",
                seatFloorPos - toPlayerDir * 0.65f + Vector3.up * 2.15f,
                new Color(1.0f, 0.84f, 0.56f),
                range: 4.8f,
                intensity: 1.35f,
                shadows: LightShadows.None);

            var probeGo = new GameObject("RoomReflectionProbe", typeof(ReflectionProbe));
            probeGo.transform.position = new Vector3(deskCenter.x, floorY + 1.45f, deskCenter.z);
            var probe = probeGo.GetComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.size = new Vector3(8f, 4.5f, 8f);
            probe.intensity = 0.85f;

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DeskCameraRig));
            camGo.tag = "MainCamera";
            Vector3 eyePos = new Vector3(deskCenter.x, floorY + 1.28f, deskCenter.z) + toPlayerDir * 0.95f;
            camGo.transform.position = eyePos;

            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.08f, 0.06f);
            cam.fieldOfView = 56f;
            cam.nearClipPlane = 0.08f;

            var camRig = camGo.GetComponent<DeskCameraRig>();
            camRig.ConfigureTargets(doorFloorPos + Vector3.up * 1.32f, seatFloorPos + Vector3.up * 1.24f);
            camGo.transform.rotation = camRig.TargetBaseRotation;

            var eventSysGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSysGo.transform.position = Vector3.zero;

            var canvasGo = new GameObject("LoketHudCanvas", typeof(RectTransform), typeof(Canvas));
            var hudView = canvasGo.AddComponent<LoketHudView>();

            var systemGo = new GameObject("LoketSessionSystem");
            var whisperMgr = systemGo.AddComponent<WhisperManager>();
            WhisperUnityTranscriber.ConfigureIndonesianOfflineDefaults(whisperMgr);

            var micService = systemGo.AddComponent<MicrophoneCaptureService>();
            var npcActor = systemGo.AddComponent<NpcActorController>();
            var session = systemGo.AddComponent<ShiftSessionController>();
            TribeProfile[] allTribes = Resources.LoadAll<TribeProfile>("Tribes");
            session.BindSceneDependencies(roomStage, npcActor, camRig, hudView, allTribes, whisperMgr, micService);

            if (allTribes != null && allTribes.Length > 0)
            {
                roomStage.ApplyTribeTheme(allTribes[0]);
            }

            EditorUtility.SetDirty(whisperMgr);
            EditorUtility.SetDirty(camRig);
            EditorUtility.SetDirty(session);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            PlayerSettings.companyName = "Nusantara Indie";
            PlayerSettings.productName = "Loket Lintas Nusantara";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            var appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/MainMenu/GameIcon_1024.png");
            if (appIcon != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, new[] { appIcon }, IconKind.Application);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[LoketNusantara] Built and saved {MainScenePath}");
        }

        [MenuItem("Tools/Loket Nusantara/4. Build Win64 Release")]
        public static void BuildWindows64Release()
        {
            if (!File.Exists(MainScenePath))
            {
                BuildMainScene();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Win64ExePath) ?? "Builds/Win64");

            var buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = Win64ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Win64 build failed: {report.summary.result} (errors={report.summary.totalErrors})");
            }

            Debug.Log($"[LoketNusantara] Win64 Standalone build succeeded at {Win64ExePath} ({report.summary.totalSize} bytes)");
        }

        public static void BuildMainSceneAndWin64()
        {
            BuildMainScene();
            BuildWindows64Release();
        }

        private static void CreateRoomPointLight(string name, Vector3 pos, Color color, float range, float intensity, LightShadows shadows)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = shadows;
        }
    }
}
