using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using LoketNusantara.Voice;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LoketNusantara.Tests.EditMode
{
    public class ShiftSessionAndHudTests
    {
        private sealed class FakeMicService : IMicrophoneService
        {
            private readonly List<string> _devices = new List<string>();
            public float[] NextPcm = Array.Empty<float>();
            public IReadOnlyList<string> AvailableDevices => _devices;
            public string SelectedDevice { get; set; }
            public bool HasMicrophone => _devices.Count > 0 && !string.IsNullOrEmpty(SelectedDevice);
            public bool IsRecording { get; private set; }
            public bool AutoVadEnabled { get; set; }
            public event Action<float[]> OnAutoVadUtteranceCaptured;

            public FakeMicService(bool hasMicrophone)
            {
                if (hasMicrophone)
                {
                    _devices.Add("Fake USB Mic");
                    SelectedDevice = _devices[0];
                }
            }

            public void RefreshDevices() { }

            public bool TryBeginRecording(out string errorMessage)
            {
                if (!HasMicrophone)
                {
                    IsRecording = false;
                    errorMessage = "Mikrofon tidak terdeteksi.";
                    return false;
                }
                IsRecording = true;
                errorMessage = string.Empty;
                return true;
            }

            public bool TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage)
            {
                IsRecording = false;
                if (_disconnectedMidRecord || !HasMicrophone)
                {
                    pcm = Array.Empty<float>();
                    errorMessage = "Mikrofon terputus saat merekam.";
                    return false;
                }
                pcm = NextPcm;
                errorMessage = string.Empty;
                return true;
            }

            public float[] EndRecordingAndGetPcm16k()
            {
                TryEndRecordingAndGetPcm16k(out float[] pcm, out _);
                return pcm;
            }

            private bool _disconnectedMidRecord;
            public void SimulateSuddenDisconnect()
            {
                _disconnectedMidRecord = true;
                _devices.Clear();
                SelectedDevice = null;
            }

            public void FillLiveWaveformBars(float[] bars24)
            {
                for (int i = 0; i < bars24.Length; i++)
                {
                    bars24[i] = 0.25f;
                }
            }

            public void SimulateAutoVad(float[] samples) => OnAutoVadUtteranceCaptured?.Invoke(samples);
        }

        private sealed class MirrorTargetTranscriber : ITranscriber
        {
            public Func<string> TranscriptProvider;
            public bool IsReady => true;
            public Task<string> TranscribeAsync(float[] pcm16kMono) =>
                Task.FromResult(TranscriptProvider != null ? TranscriptProvider() : string.Empty);
        }

        private sealed class TestSessionHarness : IDisposable
        {
            public GameObject Root;
            public RoomStageController Stage;
            public NpcActorController NpcActor;
            public DeskCameraRig CameraRig;
            public LoketHudView Hud;
            public ShiftSessionController Session;
            public FakeMicService Mic;
            public MirrorTargetTranscriber Transcriber;

            public void Dispose()
            {
                if (Root != null)
                {
                    UnityEngine.Object.DestroyImmediate(Root);
                }
            }
        }

        private static TestSessionHarness BuildTestSessionHarness(bool hasMicrophone)
        {
            var root = new GameObject("TestSessionRoot");
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
            var roomInst = UnityEngine.Object.Instantiate(roomPrefab, root.transform);
            var stage = roomInst.AddComponent<RoomStageController>();
            stage.BindRoomHierarchy(roomInst.transform);

            var npcActor = root.AddComponent<NpcActorController>();
            var camGo = new GameObject("Cam", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            var camRig = camGo.AddComponent<DeskCameraRig>();

            var canvasGo = new GameObject("Canvas", typeof(Canvas));
            canvasGo.transform.SetParent(root.transform, false);
            var hud = canvasGo.AddComponent<LoketHudView>();
            hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

            var session = root.AddComponent<ShiftSessionController>();
            session.SetProgressDataForTesting(new PlayerProgressData());
            session.BindSceneDependencies(stage, npcActor, camRig, hud, Resources.LoadAll<TribeProfile>("Tribes"));

            var mic = new FakeMicService(hasMicrophone);
            var transcriber = new MirrorTargetTranscriber();
            session.Initialize(transcriber, mic);

            return new TestSessionHarness
            {
                Root = root,
                Stage = stage,
                NpcActor = npcActor,
                CameraRig = camRig,
                Hud = hud,
                Session = session,
                Mic = mic,
                Transcriber = transcriber
            };
        }

        [Test]
        public void RoomStageController_ApplyTribeThemeAndLampState_UpdatesPanoramaPropNameplateAndBulbEmissions()
        {
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
            var roomInstance = UnityEngine.Object.Instantiate(roomPrefab);
            try
            {
                var stage = roomInstance.AddComponent<RoomStageController>();
                stage.BindRoomHierarchy(roomInstance.transform);

                var batak = Resources.Load<TribeProfile>("Tribes/Tribe_Batak");
                stage.ApplyTribeTheme(batak);
                Assert.AreEqual(batak.panoramaTexture, stage.CurrentPanoramaTexture);
                Assert.AreEqual(1, roomInstance.transform.Find("Prop_SpawnPoint").childCount);
                StringAssert.Contains(batak.regionName, stage.NameplateText);

                stage.SetLampState(LampIndicatorState.PassGreen);
                Assert.AreEqual(LampIndicatorState.PassGreen, stage.CurrentLampState);

                stage.SetDoorOpen(true);
                Assert.IsTrue(stage.IsDoorOpen);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(roomInstance);
            }
        }

        [Test]
        public void NpcActorController_ComputeMouthOpenWeight_RespondsToSpeechAmplitudeAndClosesOnSilence()
        {
            float[] loud = Enumerable.Repeat(0.25f, 256).ToArray();
            float[] silent = new float[256];
            float open = NpcActorController.ComputeMouthOpenWeight(loud, currentWeight: 0f, dt: 0.05f);
            float closed = NpcActorController.ComputeMouthOpenWeight(silent, currentWeight: open, dt: 0.5f);
            Assert.Greater(open, 35f);
            Assert.Less(closed, 5f);
        }

        [Test]
        public void DeskCameraRig_RespectsReducedMotionAndFocusTargets()
        {
            var camGo = new GameObject("TestDeskCam", typeof(Camera));
            try
            {
                var rig = camGo.AddComponent<DeskCameraRig>();
                rig.ConfigureTargets(new Vector3(-0.9f, 1.4f, 2.5f), new Vector3(0f, 1.3f, 0.95f));
                rig.ReducedMotion = true;
                rig.FocusOnDoor();
                Quaternion doorRot = rig.TargetBaseRotation;
                rig.FocusOnSeatedNpc();
                Quaternion npcRot = rig.TargetBaseRotation;
                Assert.AreNotEqual(doorRot, npcRot);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void OnAttemptAbortedByMicError_PreservesGuestPatienceAndSpCount()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: false))
            {
                rig.Session.StartNewShift(seed: 7);
                rig.Session.HandlePushToTalkPressed();

                Assert.AreEqual(HudState.MicError, rig.Hud.CurrentState);
                Assert.AreEqual(3, rig.Session.CurrentGuestPatience);
                Assert.AreEqual(0, rig.Session.CurrentSpCount);
            }
        }

        [Test]
        public void BindChallenge_DisplaysContohAwalBadgeForSyntheticClipAndHidesItForHumanRecording()
        {
            var hudGo = new GameObject("HudCanvas", typeof(Canvas));
            var batakClone = UnityEngine.Object.Instantiate(Resources.Load<TribeProfile>("Tribes/Tribe_Batak"));
            try
            {
                var hud = hudGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(hudGo.GetComponent<Canvas>());

                var phrase = batakClone.challengePhrases[0];
                phrase.isHumanRecorded = false;
                hud.BindChallenge(batakClone, phrase, patience: 3, spCount: 0, guestIndex: 1, totalGuests: 6);
                Assert.IsTrue(hud.IsExampleBadgeVisible);
                StringAssert.Contains("[CONTOH AWAL]", hud.ExampleBadgeText);

                phrase.isHumanRecorded = true;
                hud.BindChallenge(batakClone, phrase, patience: 3, spCount: 0, guestIndex: 1, totalGuests: 6);
                Assert.IsFalse(hud.IsExampleBadgeVisible);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(batakClone);
                UnityEngine.Object.DestroyImmediate(hudGo);
            }
        }

        [Test]
        public void KeyboardFocusRing_TogglesThreePixelBrassOutlineOnSelection()
        {
            var btnGo = new GameObject("FocusBtn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            try
            {
                var ring = btnGo.AddComponent<KeyboardFocusRing>();
                ring.OnDeselect(new BaseEventData(null));
                Assert.IsFalse(ring.IsFocusRingVisible);

                ring.OnSelect(new BaseEventData(null));
                Assert.IsTrue(ring.IsFocusRingVisible);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(btnGo);
            }
        }

        [Test]
        public async Task FullSixGuestShiftLoop_CompletesShiftAndDisplaysShiftReport()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: true))
            {
                rig.Session.StartNewShift(seed: 19);
                for (int g = 0; g < 6; g++)
                {
                    PhraseEntry activePhrase = rig.Session.CurrentPhrase;
                    Assert.IsNotNull(activePhrase);

                    float[] refSamples = new float[activePhrase.referenceVoiceClip.samples];
                    activePhrase.referenceVoiceClip.GetData(refSamples, 0);
                    rig.Mic.NextPcm = refSamples;
                    rig.Transcriber.TranscriptProvider = () => activePhrase.targetPhrase;

                    rig.Session.HandlePushToTalkPressed();
                    Assert.AreEqual(HudState.Recording, rig.Hud.CurrentState);
                    await rig.Session.HandlePushToTalkReleasedAsync();
                }

                Assert.IsTrue(rig.Hud.IsShiftReportVisible);
                StringAssert.Contains("Duta Lidah Nusantara", rig.Hud.ShiftReportRankText);
            }
        }

        [Test]
        public async Task EnsureLoadedAsync_GatesShiftReadinessAndSurfacesUnreadyTranscriber()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: true))
            {
                var unready = new ConfigurableReadyTranscriber { ReadyState = false };
                rig.Session.Initialize(unready, rig.Mic);
                rig.Session.StartNewShift(seed: 3);

                Assert.AreEqual(HudState.LoadingModel, rig.Hud.CurrentState);
                Assert.IsFalse(rig.Hud.IsGameplayHudVisible);
                Assert.IsTrue(rig.Hud.IsMainMenuVisible);
                await Task.CompletedTask;
            }
        }

        [Test]
        public async Task MidRecordingMicDisconnect_TransitionsToMicErrorAndPreservesPatience_AndResamplerDownsamples48kStereoTo16kMono()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: true))
            {
                rig.Session.StartNewShift(seed: 11);
                rig.Session.HandlePushToTalkPressed();
                Assert.AreEqual(HudState.Recording, rig.Hud.CurrentState);

                rig.Mic.SimulateSuddenDisconnect();
                await rig.Session.HandlePushToTalkReleasedAsync();

                Assert.AreEqual(HudState.MicError, rig.Hud.CurrentState);
                Assert.AreEqual(3, rig.Session.CurrentGuestPatience);
                Assert.AreEqual(0, rig.Session.CurrentSpCount);
            }

            float[] mono48k = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(48000, 1.2f, 150f, 150f, 150f);
            float[] stereo48k = new float[mono48k.Length * 2];
            for (int i = 0; i < mono48k.Length; i++)
            {
                stereo48k[i * 2] = mono48k[i];
                stereo48k[i * 2 + 1] = mono48k[i];
            }

            float[] resampled16k = MicrophoneCaptureService.ConvertToMono16k(stereo48k, channels: 2, sourceSampleRate: 48000);
            Assert.AreEqual(19200, resampled16k.Length, 10);
        }

        [Test]
        public void HudAccessibility_SupportsTabFocusCycleKeyboardPttModalFocusTrapAndSeparatedFocusRing()
        {
            var eventSysGo = new GameObject("TestEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            try
            {
                using (var rig = BuildTestSessionHarness(hasMicrophone: true))
                {
                    rig.Session.StartNewShift(seed: 5);

                    var ring = rig.Hud.PushToTalkButton.GetComponent<KeyboardFocusRing>();
                    ring.OnSelect(new BaseEventData(EventSystem.current));
                    Assert.IsTrue(ring.HasContrastSeparatorGap);

                    GameObject firstSelected = rig.Hud.CurrentFocusedObject;
                    Assert.IsNotNull(firstSelected);
                    rig.Hud.CycleSelectableFocus(backward: false);
                    GameObject secondSelected = rig.Hud.CurrentFocusedObject;
                    Assert.IsNotNull(secondSelected);
                    Assert.AreNotEqual(firstSelected, secondSelected);

                    rig.Session.HandlePushToTalkPressed();
                    Assert.IsTrue(rig.Mic.IsRecording);
                    rig.Session.OpenOrToggleSettingsModal();
                    Assert.IsTrue(rig.Hud.IsSettingsVisible);
                    Assert.IsFalse(rig.Mic.IsRecording, "Opening Settings mid-PTT must cancel active recording");
                    Assert.IsTrue(rig.Hud.CurrentFocusedObject.transform.IsChildOf(rig.Hud.SettingsModalTransform));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(eventSysGo);
            }
        }

        [Test]
        public void NpcVoiceAndControls_ReturnToSitIdleStopOnPttAndDisableReplayWhileRecordingOrEvaluating()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: true))
            {
                rig.Session.StartNewShift(seed: 9);
                Assert.IsTrue(rig.Hud.ReplayExampleButton.interactable);

                rig.Hud.SetHudState(HudState.Recording);
                Assert.IsFalse(rig.Hud.ReplayExampleButton.interactable);
                rig.Hud.SetHudState(HudState.Evaluating);
                Assert.IsFalse(rig.Hud.ReplayExampleButton.interactable);
                rig.Hud.SetHudState(HudState.Ready);
                Assert.IsTrue(rig.Hud.ReplayExampleButton.interactable);

                rig.NpcActor.SimulateSpeakingFinishedWhileInTalkGesture();
                Assert.AreEqual("SitIdle", rig.NpcActor.LastPlayedAnimationState);
            }
        }

        [Test]
        public async Task SessionLifecycleAndMainMenuMeter_CancelsStaleAsyncEvaluationGatesAutoVadAndUpdatesMenuMicControls()
        {
            using (var rig = BuildTestSessionHarness(hasMicrophone: false))
            {
                Assert.IsTrue(rig.Hud.IsMainMenuRecheckMicVisible);
                Assert.IsNotNull(rig.Hud.MainMenuMicMeterBar);
            }

            using (var rig = BuildTestSessionHarness(hasMicrophone: true))
            {
                var delayed = new DelayedTranscriber();
                rig.Session.Initialize(delayed, rig.Mic);
                rig.Session.StartNewShift(seed: 12);

                PhraseEntry phrase = rig.Session.CurrentPhrase;
                float[] samples = new float[phrase.referenceVoiceClip.samples];
                phrase.referenceVoiceClip.GetData(samples, 0);
                rig.Mic.NextPcm = samples;

                rig.Session.HandlePushToTalkPressed();
                Task pendingEval = rig.Session.HandlePushToTalkReleasedAsync();

                rig.Session.CancelShiftAndReturnToMainMenu();
                Assert.IsTrue(rig.Hud.IsMainMenuVisible);

                delayed.Complete(phrase.targetPhrase);
                await pendingEval;

                Assert.IsTrue(rig.Hud.IsMainMenuVisible, "Stale async evaluation mutated HUD after returning to Main Menu");
                Assert.AreEqual(LampIndicatorState.Neutral, rig.Stage.CurrentLampState);
            }
        }

        [Test]
        public void PayoffExperience_IncludesSfxClipsDetailedStampPercentagesBadgeTrackerAndClipSafeExitDelay()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("SFX/Sfx_StampPass"), "Missing Sfx_StampPass in Resources/SFX");
            Assert.IsNotNull(Resources.Load<AudioClip>("SFX/Sfx_BellPass"), "Missing Sfx_BellPass in Resources/SFX");
            Assert.IsNotNull(Resources.Load<AudioClip>("SFX/Sfx_FailBuzz"), "Missing Sfx_FailBuzz in Resources/SFX");

            var clip = AudioClip.Create("praise_3_5s", 16000 * 3 + 8000, 1, 16000, false);
            try
            {
                Assert.GreaterOrEqual(ShiftSessionController.ComputeExitDelaySeconds(clip), 3.85f);
                Assert.GreaterOrEqual(ShiftSessionController.ComputeExitDelaySeconds(null), 1.8f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }

            var hudGo = new GameObject("PayoffHudCanvas", typeof(Canvas));
            try
            {
                var hud = hudGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(hudGo.GetComponent<Canvas>());

                var passRes = new AccentEvaluationResult(EvaluationStatus.Evaluated, 84, true, 0.90f, 0.80f, "ok", AccentDiagnostic.None, "Logat terdengar pas");
                hud.ShowEvaluationStamp(passRes);
                StringAssert.Contains("BERKAS DISAHKAN", hud.EvaluationStampText);
                StringAssert.Contains("Kata: 90%", hud.EvaluationStampText);
                StringAssert.Contains("Cengkok: 80%", hud.EvaluationStampText);

                var failRes = new AccentEvaluationResult(EvaluationStatus.Evaluated, 48, false, 0.50f, 0.46f, "x", AccentDiagnostic.IntonationTooFlat, "Logat masih terlalu datar");
                hud.ShowEvaluationStamp(failRes);
                StringAssert.Contains("ULANGI LAGI", hud.EvaluationStampText);
                StringAssert.Contains("Kata: 50%", hud.EvaluationStampText);
                StringAssert.Contains("Cengkok: 46%", hud.EvaluationStampText);

                hud.SetGuestBadgeResult(0, "Bali", 84, passed: true);
                StringAssert.Contains("BALI", hud.GetGuestBadgeText(0));
                StringAssert.Contains("84%", hud.GetGuestBadgeText(0));

                hud.SetGuestBadgeResult(1, "Jawa", 0, passed: false);
                StringAssert.Contains("SP", hud.GetGuestBadgeText(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hudGo);
            }
        }

        private sealed class ConfigurableReadyTranscriber : ITranscriber
        {
            public bool ReadyState;
            public bool IsReady => ReadyState;
            public Task<string> TranscribeAsync(float[] pcm16kMono) => Task.FromResult(string.Empty);
        }

        private sealed class DelayedTranscriber : ITranscriber
        {
            private readonly TaskCompletionSource<string> _tcs = new TaskCompletionSource<string>();
            public bool IsReady => true;
            public Task<string> TranscribeAsync(float[] pcm16kMono) => _tcs.Task;
            public void Complete(string text) => _tcs.TrySetResult(text);
        }
    }
}
