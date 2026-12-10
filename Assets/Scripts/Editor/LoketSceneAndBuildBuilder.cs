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
            RenderSettings.ambientLight = new Color(0.42f, 0.36f, 0.30f);

            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxAssetPipelineSetup.RoomPrefabPath);
            if (roomPrefab == null)
            {
                throw new InvalidOperationException($"Missing room prefab at {FbxAssetPipelineSetup.RoomPrefabPath}");
            }

            GameObject roomGo = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            roomGo.name = "Room_LoketUtama";
            roomGo.transform.position = Vector3.zero;
            roomGo.transform.rotation = Quaternion.identity;
            RoomStageController roomStage = roomGo.AddComponent<RoomStageController>();
            roomStage.BindRoomHierarchy(roomGo.transform);

            Transform chairTf = roomGo.transform.Find("NPC_Chair");
            Transform deskTf = roomGo.transform.Find("Service_Desk");
            Transform doorTf = roomGo.transform.Find("Door_Loket");

            Vector3 chairPos = chairTf != null ? chairTf.position : new Vector3(0f, 0f, 0.95f);
            Vector3 deskPos = deskTf != null ? deskTf.position : new Vector3(0f, 0f, 0.20f);
            Vector3 doorPos = doorTf != null ? doorTf.position : new Vector3(-0.9f, 0f, 2.5f);

            Vector3 chairToDesk = deskPos - chairPos;
            chairToDesk.y = 0f;
            if (chairToDesk.sqrMagnitude < 0.001f)
            {
                chairToDesk = Vector3.back;
            }
            chairToDesk.Normalize();

            CreateCeilingLight("MainCeilingWarmLight", deskPos + Vector3.up * 2.45f, new Color(1.0f, 0.93f, 0.82f), range: 8f, intensity: 1.85f);
            CreateCeilingLight("NpcFillLight", chairPos + chairToDesk * 0.6f + Vector3.up * 1.9f, new Color(1.0f, 0.95f, 0.88f), range: 5f, intensity: 1.05f);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DeskCameraRig));
            camGo.tag = "MainCamera";
            Vector3 eyePos = deskPos + chairToDesk * 0.92f + Vector3.up * 1.26f;
            camGo.transform.position = eyePos;

            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.08f, 0.06f);
            cam.fieldOfView = 56f;
            cam.nearClipPlane = 0.08f;

            var camRig = camGo.GetComponent<DeskCameraRig>();
            camRig.ConfigureTargets(doorPos + Vector3.up * 1.32f, chairPos + Vector3.up * 1.22f);
            camGo.transform.rotation = camRig.TargetBaseRotation;

            var eventSysGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSysGo.transform.position = Vector3.zero;

            var canvasGo = new GameObject("LoketHudCanvas", typeof(RectTransform), typeof(Canvas));
            var hudView = canvasGo.AddComponent<LoketHudView>();
            hudView.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

            var systemGo = new GameObject("LoketSessionSystem");
            var whisperMgr = systemGo.AddComponent<WhisperManager>();
            WhisperUnityTranscriber.ConfigureIndonesianOfflineDefaults(whisperMgr);

            var micService = systemGo.AddComponent<MicrophoneCaptureService>();
            var npcActor = systemGo.AddComponent<NpcActorController>();
            var session = systemGo.AddComponent<ShiftSessionController>();
            TribeProfile[] allTribes = Resources.LoadAll<TribeProfile>("Tribes");
            session.BindSceneDependencies(roomStage, npcActor, camRig, hudView, allTribes, whisperMgr, micService);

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
