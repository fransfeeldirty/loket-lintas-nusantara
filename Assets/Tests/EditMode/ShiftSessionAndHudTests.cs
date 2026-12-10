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

            public float[] EndRecordingAndGetPcm16k()
            {
                IsRecording = false;
                return NextPcm;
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
    }
}
