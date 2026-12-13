using System.Collections.Generic;
using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using LoketNusantara.Voice;
using NUnit.Framework;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class LocalProgressAndOnboardingTests
    {
        private string _tempSavePath;

        [SetUp]
        public void SetUp()
        {
            _tempSavePath = Path.Combine(Path.GetTempPath(), $"loket_progress_test_{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempSavePath) && File.Exists(_tempSavePath))
            {
                File.Delete(_tempSavePath);
            }
        }

        [Test]
        public void LocalProgressStore_RoundTripSaveLoadAndHighWaterMarkRecords()
        {
            var calc = new ShiftScoreCalculator(guestsPerShift: 6);
            calc.RecordAttempt("Batak", "Batak", 88);
            calc.RecordAttempt("Jawa", "Jawa", 76);
            calc.RecordAttempt("Sunda", "Sunda", 91);
            calc.RecordAttempt("Minang", "Minang", 82);
            calc.RecordAttempt("Papua", "Papua", 85);
            calc.RecordAttempt("Bali", "Bali", 89);

            ShiftReport report1 = calc.BuildReport();
            Assert.AreEqual(6, report1.GuestEntries.Count);
            Assert.IsTrue(report1.GuestEntries[0].Passed);
            Assert.AreEqual("Batak", report1.GuestEntries[0].TribeId);
            StringAssert.Contains("DUTA LIDAH NUSANTARA", report1.SkHeadline);
            Assert.IsFalse(string.IsNullOrWhiteSpace(report1.EpilogueNarrative));

            var data = LocalProgressStore.Load(_tempSavePath);
            data.hasCompletedOnboarding = true;
            List<string> firstNewRecords = LocalProgressStore.RecordShiftReport(data, report1);
            Assert.AreEqual(6, firstNewRecords.Count);
            LocalProgressStore.Save(_tempSavePath, data);

            PlayerProgressData reloaded = LocalProgressStore.Load(_tempSavePath);
            Assert.IsTrue(reloaded.hasCompletedOnboarding);
            Assert.AreEqual(1, reloaded.totalShiftsCompleted);
            Assert.AreEqual(88, LocalProgressStore.GetBestScore(reloaded, "Batak"));
            Assert.AreEqual(1, LocalProgressStore.GetPassCount(reloaded, "Batak"));

            var calc2 = new ShiftScoreCalculator(guestsPerShift: 6);
            calc2.RecordAttempt("Batak", "Batak", 72);
            calc2.RecordAttempt("Jawa", "Jawa", 94);
            calc2.RecordAttempt("Sunda", "Sunda", 70);
            calc2.RecordAttempt("Minang", "Minang", 70);
            calc2.RecordAttempt("Papua", "Papua", 70);
            calc2.RecordAttempt("Bali", "Bali", 70);

            List<string> secondNewRecords = LocalProgressStore.RecordShiftReport(reloaded, calc2.BuildReport());
            Assert.AreEqual(1, secondNewRecords.Count);
            Assert.AreEqual("Jawa", secondNewRecords[0]);
            Assert.AreEqual(88, LocalProgressStore.GetBestScore(reloaded, "Batak"));
            Assert.AreEqual(94, LocalProgressStore.GetBestScore(reloaded, "Jawa"));
            Assert.AreEqual(2, LocalProgressStore.GetPassCount(reloaded, "Batak"));
        }

        [Test]
        public void LocalProgressStore_LoadCorruptedOrMissingFile_ReturnsCleanDefaultWithoutThrowing()
        {
            PlayerProgressData missing = LocalProgressStore.Load(_tempSavePath);
            Assert.IsNotNull(missing);
            Assert.IsFalse(missing.hasCompletedOnboarding);
            Assert.AreEqual(0, missing.totalShiftsCompleted);

            File.WriteAllText(_tempSavePath, "{corrupted json !!! not valid");
            PlayerProgressData corrupted = LocalProgressStore.Load(_tempSavePath);
            Assert.IsNotNull(corrupted);
            Assert.IsFalse(corrupted.hasCompletedOnboarding);
            Assert.AreEqual(0, corrupted.tribeRecords.Count);
        }

        [Test]
        public void StoryOnboardingController_ProgressesThroughThreeCardsToMicCheckAndEvaluatesSpeechOrSkip()
        {
            var ctrl = new StoryOnboardingController();
            Assert.AreEqual(OnboardingStage.Inactive, ctrl.CurrentStage);

            ctrl.BeginOnboarding();
            Assert.AreEqual(OnboardingStage.StoryCard1, ctrl.CurrentStage);
            Assert.IsFalse(string.IsNullOrWhiteSpace(ctrl.CurrentTitle));
            Assert.IsFalse(string.IsNullOrWhiteSpace(ctrl.CurrentBody));

            ctrl.NextCard();
            Assert.AreEqual(OnboardingStage.StoryCard2, ctrl.CurrentStage);

            ctrl.NextCard();
            Assert.AreEqual(OnboardingStage.StoryCard3, ctrl.CurrentStage);

            ctrl.NextCard();
            Assert.AreEqual(OnboardingStage.MicCheck, ctrl.CurrentStage);
            Assert.IsFalse(ctrl.IsMicCheckPassed);

            // Silence rejected
            Assert.IsFalse(ctrl.EvaluateMicCheckSample(new float[16000]));
            Assert.IsFalse(ctrl.IsMicCheckPassed);

            // Clear speech >= 0.35s passes mic check
            float[] voiceSample = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.75f, 140f, 190f, 155f, amplitude: 0.25f);
            Assert.IsTrue(ctrl.EvaluateMicCheckSample(voiceSample));
            Assert.IsTrue(ctrl.IsMicCheckPassed);

            ctrl.SkipOnboarding();
            Assert.AreEqual(OnboardingStage.Inactive, ctrl.CurrentStage);
        }

        [Test]
        public void LoketHudView_StoryOverlayRendersCardsMicCheckAndReplayButtonWithoutEmDashes()
        {
            var canvasGo = new GameObject("OnboardingHudCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                Assert.IsNotNull(hud.MainMenuReplayStoryButton);

                var ctrl = new StoryOnboardingController();
                ctrl.BeginOnboarding();
                hud.ShowStoryOnboarding(ctrl);
                Assert.IsTrue(hud.IsStoryOnboardingVisible);
                Assert.IsFalse(hud.IsMainMenuVisible);
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2014"));
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2013"));

                ctrl.NextCard();
                hud.ShowStoryOnboarding(ctrl);
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2014"));
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2013"));

                ctrl.NextCard();
                hud.ShowStoryOnboarding(ctrl);
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2014"));
                Assert.IsFalse(hud.StoryOnboardingBodyText.Contains("\u2013"));

                ctrl.NextCard();
                ctrl.SetMicAvailabilityStatus(hasMic: false, deviceName: "-");
                hud.ShowStoryOnboarding(ctrl);
                Assert.IsTrue(hud.IsOnboardingMicCheckUiVisible);
                StringAssert.Contains("tidak terdeteksi", hud.StoryOnboardingMicResultText.ToLowerInvariant());

                Transform skipTf = hud.transform.Find("StoryOnboardingOverlay/BtnStorySkip");
                Transform nextTf = hud.transform.Find("StoryOnboardingOverlay/BtnStoryNext");
                Assert.IsNotNull(skipTf);
                Assert.IsNotNull(nextTf);
                Assert.Less(skipTf.GetSiblingIndex(), nextTf.GetSiblingIndex(), "BtnStorySkip (left) must precede BtnStoryNext (right) for left-to-right Tab order");

                bool closeFired = false;
                hud.OnCloseDialectHandbookRequested += () => closeFired = true;
                hud.ShowDialectHandbook(Resources.LoadAll<TribeProfile>("Tribes"), new PlayerProgressData());
                Assert.IsTrue(hud.IsDialectHandbookVisible);
                Assert.IsFalse(hud.IsStoryOnboardingVisible);

                hud.CloseDialectHandbook();
                Assert.IsTrue(closeFired);
                Assert.IsFalse(hud.IsDialectHandbookVisible);
                Assert.IsTrue(hud.IsMainMenuVisible);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void ShiftSessionController_OnboardingRecheckMicSpaceGuardAndHandbookIntegration_WorksCleanly()
        {
            var root = new GameObject("V2SessionIntegrationRoot");
            try
            {
                var canvasGo = new GameObject("Canvas", typeof(Canvas));
                canvasGo.transform.SetParent(root.transform, false);
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                var session = root.AddComponent<ShiftSessionController>();
                session.SetProgressDataForTesting(new PlayerProgressData { hasCompletedOnboarding = false });
                session.BindSceneDependencies(null, null, null, hud, Resources.LoadAll<TribeProfile>("Tribes"));

                var mic = new LocalFakeMic(hasMicrophone: false);
                var transcriber = new LocalFakeTranscriber();
                session.Initialize(transcriber, mic);

                // First-run player routes through Story Onboarding instead of direct shift start
                session.HandleStartShiftMenuAction();
                Assert.IsTrue(hud.IsStoryOnboardingVisible);
                Assert.IsFalse(hud.IsMainMenuVisible);
                Assert.IsFalse(hud.IsGameplayHudVisible);
                Assert.AreEqual(OnboardingStage.StoryCard1, session.CurrentOnboardingStage);

                // Story Space fallback must not double-advance if an onboarding button already receives UI Submit
                Assert.IsFalse(ShiftSessionController.ShouldTriggerStorySpaceShortcut(isSpaceKeyDown: true, isOnboardingUiButtonSelected: true));
                Assert.IsTrue(ShiftSessionController.ShouldTriggerStorySpaceShortcut(isSpaceKeyDown: true, isOnboardingUiButtonSelected: false));

                // Step through Card 2 -> Card 3 -> MicCheck
                session.HandleOnboardingNext();
                Assert.AreEqual(OnboardingStage.StoryCard2, session.CurrentOnboardingStage);
                session.HandleOnboardingNext();
                Assert.AreEqual(OnboardingStage.StoryCard3, session.CurrentOnboardingStage);
                session.HandleOnboardingNext();
                Assert.AreEqual(OnboardingStage.MicCheck, session.CurrentOnboardingStage);

                // Missing mic recheck updates onboarding status feedback in UI
                session.HandleRecheckMicrophone();
                StringAssert.Contains("tidak terdeteksi", hud.StoryOnboardingMicResultText.ToLowerInvariant());

                // Plug in mic, recheck, and toggle mic test via keyboard path
                mic.SetMicrophoneAvailable(true);
                session.HandleRecheckMicrophone();
                StringAssert.Contains("terdeteksi", hud.StoryOnboardingMicResultText.ToLowerInvariant());

                mic.NextPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.75f, 140f, 190f, 155f, amplitude: 0.25f);
                hud.TriggerOnboardingMicTestKeyboardToggle();
                Assert.IsTrue(mic.IsRecording);
                hud.TriggerOnboardingMicTestKeyboardToggle();
                Assert.IsFalse(mic.IsRecording);
                StringAssert.Contains("siap", hud.StoryOnboardingMicResultText.ToLowerInvariant());

                // Finish onboarding -> starts shift
                session.HandleOnboardingNext();
                Assert.AreEqual(OnboardingStage.Inactive, session.CurrentOnboardingStage);
                Assert.IsTrue(hud.IsGameplayHudVisible);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SkEpilogueReportAndDialectHandbook_DisplayGuestBreakdownNewRecordsAndTribeVoiceStatus()
        {
            var canvasGo = new GameObject("SkAndHandbookCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                var calc = new ShiftScoreCalculator(6);
                calc.RecordAttempt("Bali", "Bali", 91);
                calc.RecordAttempt("Jawa", "Jawa", 86);
                calc.RecordAttempt("Sunda", "Sunda", 87);
                calc.RecordAttempt("Minang", "Minang", 85);
                calc.RecordAttempt("Papua", "Papua", 88);
                calc.RecordAttempt("Batak", "Batak", 86);
                ShiftReport report = calc.BuildReport();

                var progress = new PlayerProgressData();
                List<string> newRecords = LocalProgressStore.RecordShiftReport(progress, report);
                hud.ShowShiftReport(report, newRecords);

                Assert.IsTrue(hud.IsShiftReportVisible);
                StringAssert.Contains("SK PENGANGKATAN KHUSUS", hud.ShiftReportTitleText);
                StringAssert.Contains("Pak Kepala Balai", hud.ShiftReportDetailsText);
                StringAssert.Contains("REKOR BARU!", hud.ShiftReportDetailsText);
                StringAssert.Contains("Bali", hud.ShiftReportDetailsText);
                StringAssert.Contains("91%", hud.ShiftReportDetailsText);

                TribeProfile[] tribes = Resources.LoadAll<TribeProfile>("Tribes");
                hud.ShowDialectHandbook(tribes, progress);
                Assert.IsTrue(hud.IsDialectHandbookVisible);
                StringAssert.Contains("Suara Asli", hud.DialectHandbookSummaryText);
                StringAssert.Contains("91%", hud.DialectHandbookSummaryText);

                var syntheticSample = ScriptableObject.CreateInstance<TribeProfile>();
                try
                {
                    syntheticSample.tribeId = "Demo";
                    syntheticSample.tribeDisplayName = "Demo";
                    syntheticSample.regionName = "Nusantara";
                    syntheticSample.npcDisplayName = "Tamu Demo";
                    syntheticSample.challengePhrases = new List<PhraseEntry> { new PhraseEntry { isHumanRecorded = false } };
                    hud.ShowDialectHandbook(new[] { syntheticSample }, progress);
                    StringAssert.Contains("[CONTOH AWAL]", hud.DialectHandbookSummaryText);
                }
                finally
                {
                    Object.DestroyImmediate(syntheticSample);
                }

                TribeProfile previewed = null;
                hud.OnPreviewTribeGreetingRequested += t => previewed = t;
                hud.TriggerHandbookGreetingPreview(tribes[0]);
                Assert.AreEqual(tribes[0], previewed);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }
        private sealed class LocalFakeMic : IMicrophoneService
        {
            private readonly List<string> _devices = new List<string>();
            public float[] NextPcm = System.Array.Empty<float>();
            public System.Collections.Generic.IReadOnlyList<string> AvailableDevices => _devices;
            public string SelectedDevice { get; set; }
            public bool HasMicrophone => _devices.Count > 0 && !string.IsNullOrEmpty(SelectedDevice);
            public bool IsRecording { get; private set; }
            public bool AutoVadEnabled { get; set; }
            public event System.Action<float[]> OnAutoVadUtteranceCaptured;

            public LocalFakeMic(bool hasMicrophone)
            {
                SetMicrophoneAvailable(hasMicrophone);
            }

            public void SetMicrophoneAvailable(bool available)
            {
                _devices.Clear();
                if (available)
                {
                    _devices.Add("USB Mic Test");
                    SelectedDevice = _devices[0];
                }
                else
                {
                    SelectedDevice = null;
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
                if (!HasMicrophone)
                {
                    pcm = System.Array.Empty<float>();
                    errorMessage = "Mikrofon terputus.";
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

            public void FillLiveWaveformBars(float[] bars24) { }
            public void TriggerVadForTest(float[] pcm) => OnAutoVadUtteranceCaptured?.Invoke(pcm);
        }

        private sealed class LocalFakeTranscriber : ITranscriber
        {
            public bool IsReady => true;
            public System.Threading.Tasks.Task<string> TranscribeAsync(float[] pcm16kMono) =>
                System.Threading.Tasks.Task.FromResult(string.Empty);
        }
    }
}
