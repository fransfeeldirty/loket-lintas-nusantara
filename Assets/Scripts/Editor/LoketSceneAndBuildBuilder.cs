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
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.39f, 0.33f);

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

            CreateCeilingLight("MainCeilingWarmLight", new Vector3(deskCenter.x, floorY + 2.45f, deskCenter.z), new Color(1.0f, 0.93f, 0.82f), range: 9f, intensity: 1.85f);
            CreateCeilingLight("NpcFillLight", seatFloorPos + toPlayerDir * 0.45f + Vector3.up * 1.85f, new Color(1.0f, 0.95f, 0.88f), range: 5.5f, intensity: 1.10f);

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

        private static void CreateCeilingLight(string name, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
        }
    }
}
