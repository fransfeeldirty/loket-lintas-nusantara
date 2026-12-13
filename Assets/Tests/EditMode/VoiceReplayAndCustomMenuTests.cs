using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using LoketNusantara.Voice;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace LoketNusantara.Tests.EditMode
{
    public class VoiceReplayAndCustomMenuTests
    {
        private static readonly string[] ExpectedMenuSpriteNames =
        {
            "Panel_LoketCenter_2x",
            "Logo_LoketLintasNusantara",
            "BtnStartShift_Normal", "BtnStartShift_Hover", "BtnStartShift_Pressed",
            "BtnMainMenuHandbook_Normal", "BtnMainMenuHandbook_Hover", "BtnMainMenuHandbook_Pressed",
            "BtnReplayStory_Normal", "BtnReplayStory_Hover", "BtnReplayStory_Pressed",
            "BtnMenuSettings_Normal", "BtnMenuSettings_Hover", "BtnMenuSettings_Pressed",
            "BtnQuit_Normal", "BtnQuit_Hover", "BtnQuit_Pressed",
            "BtnMainMenuRecheckMic_Normal", "BtnMainMenuRecheckMic_Hover", "BtnMainMenuRecheckMic_Pressed"
        };

        [Test]
        public void MenuSpriteImporter_ImportsTwentyCrispSprites_AndLoketHudViewAppliesSpriteSwapWithAccessibleContrast()
        {
            foreach (string spriteName in ExpectedMenuSpriteNames)
            {
                Sprite s = Resources.Load<Sprite>($"UI/MainMenu/{spriteName}");
                Assert.IsNotNull(s, $"Expected custom menu sprite at Resources/UI/MainMenu/{spriteName}");
            }

            var canvasGo = new GameObject("CustomMenuCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                Assert.IsTrue(hud.HasCustomMainMenuSprites);

                Button startBtn = hud.transform.Find("MainMenuOverlay/BtnStartShift")?.GetComponent<Button>();
                Assert.IsNotNull(startBtn);
                Assert.AreEqual(Selectable.Transition.SpriteSwap, startBtn.transition);
                Assert.IsNotNull(startBtn.spriteState.highlightedSprite);
                Assert.IsNotNull(startBtn.spriteState.pressedSprite);

                Color startLabel = hud.GetMainMenuButtonLabelColor("BtnStartShift");
                Color handbookLabel = hud.GetMainMenuButtonLabelColor("BtnMainMenuHandbook");
                Color replayLabel = hud.GetMainMenuButtonLabelColor("BtnReplayStory");
                Color recheckLabel = hud.GetMainMenuButtonLabelColor("BtnMainMenuRecheckMic");
                Color settingsLabel = hud.GetMainMenuButtonLabelColor("BtnMenuSettings");
                Color quitLabel = hud.GetMainMenuButtonLabelColor("BtnQuit");

                Assert.LessOrEqual(startLabel.grayscale, 0.2f, "Brass gold button must use dark ink text");
                Assert.LessOrEqual(handbookLabel.grayscale, 0.2f, "Cream folder button must use dark ink text");
                Assert.LessOrEqual(replayLabel.grayscale, 0.2f, "Warm parchment button must use dark ink text");
                Assert.Greater(recheckLabel.r, 0.4f, "Recheck alert button must use deep crimson text");
                Assert.Less(recheckLabel.g, 0.2f, "Recheck alert button must use deep crimson text");
                Assert.GreaterOrEqual(settingsLabel.grayscale, 0.85f, "Deep forest green button must use warm ivory text");
                Assert.GreaterOrEqual(quitLabel.grayscale, 0.85f, "Dark espresso wood button must use warm ivory text");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void PlayerVoiceReplayBuffer_StoresTrimmedClipTracksFunniestAndBestHighlightsAndDisposesCleanly()
        {
            using (var buffer = new PlayerVoiceReplayBuffer())
            {
                // Silence or null never sets HasCurrentGuestClip and never throws
                buffer.RecordAttempt(null, "Bali", 20, passed: false);
                buffer.RecordAttempt(new float[16000], "Bali", 20, passed: false);
                Assert.IsFalse(buffer.HasCurrentGuestClip);
                Assert.IsNull(buffer.GetOrCreateCurrentGuestClip());

                // Valid voice recording creates 16 kHz mono AudioClip
                float[] failPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.70f, 150f, 175f, 160f, amplitude: 0.25f);
                buffer.RecordAttempt(failPcm, "Minang", 38, passed: false);
                Assert.IsTrue(buffer.HasCurrentGuestClip);
                Assert.IsTrue(buffer.HasHighlightClip);
                StringAssert.Contains("Terkocak", buffer.HighlightCaption);
                StringAssert.Contains("Minang", buffer.HighlightCaption);

                AudioClip clip1 = buffer.GetOrCreateCurrentGuestClip();
                Assert.IsNotNull(clip1);
                Assert.AreEqual(16000, clip1.frequency);
                Assert.AreEqual(1, clip1.channels);
                Assert.Greater(clip1.length, 0.2f);

                // Higher passing attempt updates current guest clip while preserving funnier (< 70%) shift highlight
                float[] passPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.65f, 140f, 200f, 160f, amplitude: 0.25f);
                buffer.RecordAttempt(passPcm, "Bali", 91, passed: true);
                StringAssert.Contains("Minang", buffer.HighlightCaption);

                AudioClip highlightClip = buffer.GetOrCreateHighlightClip();
                Assert.IsNotNull(highlightClip);
                Assert.AreEqual(16000, highlightClip.frequency);

                buffer.ClearCurrentGuest();
                Assert.IsFalse(buffer.HasCurrentGuestClip);
                Assert.IsTrue(buffer.HasHighlightClip);

                buffer.ResetShift();
                Assert.IsFalse(buffer.HasHighlightClip);
                Assert.IsNull(buffer.GetOrCreateHighlightClip());
            }
        }

        [Test]
        public void PlayerVoiceReplayBuffer_BuildRoastComment_CoversScoreAndKataVsCengkokGapsWithoutEmDashes()
        {
            string highPass = PlayerVoiceReplayBuffer.BuildRoastComment(92, 0.94f, 0.89f, "Bali", passed: true);
            string tightPass = PlayerVoiceReplayBuffer.BuildRoastComment(72, 0.74f, 0.69f, "Jawa", passed: true);
            string stiffAccent = PlayerVoiceReplayBuffer.BuildRoastComment(62, 0.85f, 0.35f, "Sunda", passed: false);
            string wrongWords = PlayerVoiceReplayBuffer.BuildRoastComment(58, 0.35f, 0.82f, "Papua", passed: false);
            string lowFail = PlayerVoiceReplayBuffer.BuildRoastComment(35, 0.30f, 0.32f, "Minang", passed: false);

            string[] all = { highPass, tightPass, stiffAccent, wrongWords, lowFail };
            foreach (string c in all)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(c));
                Assert.IsFalse(c.Contains("\u2014"), $"Em dash found in roast: {c}");
                Assert.IsFalse(c.Contains("\u2013"), $"En dash found in roast: {c}");
            }

            Assert.AreNotEqual(highPass, tightPass);
            Assert.AreNotEqual(stiffAccent, wrongWords);
            Assert.AreNotEqual(stiffAccent, lowFail);
        }

        [Test]
        public async Task ShiftSessionController_SelfReplayAndCompareControls_EnableAfterAttemptAndCancelOnPttOrGuestSwitch()
        {
            var root = new GameObject("SelfReplaySessionRoot");
            try
            {
                var canvasGo = new GameObject("Canvas", typeof(Canvas));
                canvasGo.transform.SetParent(root.transform, false);
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                var session = root.AddComponent<ShiftSessionController>();
                session.SetProgressDataForTesting(new PlayerProgressData { hasCompletedOnboarding = true });
                session.BindSceneDependencies(null, null, null, hud, Resources.LoadAll<TribeProfile>("Tribes"));

                var mic = new TestMicForReplay();
                var transcriber = new TestTranscriberForReplay();
                session.Initialize(transcriber, mic);
                session.StartNewShift(seed: 11);

                // Before first attempt, self-replay and compare buttons must be disabled
                Assert.IsFalse(hud.IsSelfReplayButtonInteractable);
                Assert.IsFalse(hud.IsCompareVoicesButtonInteractable);

                // Silence attempt (TooQuietOrShort) must keep self-replay disabled
                mic.NextPcm = new float[16000];
                session.HandlePushToTalkPressed();
                await session.HandlePushToTalkReleasedAsync();
                Assert.IsFalse(hud.IsSelfReplayButtonInteractable);

                // Record a failing attempt on guest 1 (patience 3 -> 2, stays on same guest)
                mic.NextPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 0.70f, 150f, 175f, 160f, amplitude: 0.25f);
                transcriber.NextTranscript = "kata asal salah semua";
                session.HandlePushToTalkPressed();
                await session.HandlePushToTalkReleasedAsync();

                Assert.IsTrue(hud.IsSelfReplayButtonInteractable);
                Assert.IsTrue(hud.IsCompareVoicesButtonInteractable);
                StringAssert.Contains("Pak Kepala Balai:", hud.EvaluationStampText);

                // Triggering replay then PTT disables replay during Recording cleanly
                session.ReplaySelfRecording();
                session.CompareReferenceAndSelf();
                session.HandlePushToTalkPressed();
                Assert.AreEqual(HudState.Recording, hud.CurrentState);
                Assert.IsFalse(hud.IsSelfReplayButtonInteractable);

                // Passing guest 1 advances to guest 2 and resets self-replay button to disabled
                PhraseEntry guest1Phrase = session.CurrentPhrase;
                float[] g1Ref = new float[guest1Phrase.referenceVoiceClip.samples];
                guest1Phrase.referenceVoiceClip.GetData(g1Ref, 0);
                mic.NextPcm = g1Ref;
                transcriber.NextTranscript = guest1Phrase.targetPhrase;
                await session.HandlePushToTalkReleasedAsync();
                Assert.IsFalse(hud.IsSelfReplayButtonInteractable, "Advancing to next guest must disable self-replay until new attempt");

                // Finish all 6 guests to verify ShiftReport highlight button appears
                session.StartNewShift(seed: 19);
                for (int g = 0; g < 6; g++)
                {
                    PhraseEntry activePhrase = session.CurrentPhrase;
                    float[] refSamples = new float[activePhrase.referenceVoiceClip.samples];
                    activePhrase.referenceVoiceClip.GetData(refSamples, 0);
                    mic.NextPcm = refSamples;
                    transcriber.NextTranscript = activePhrase.targetPhrase;
                    session.HandlePushToTalkPressed();
                    await session.HandlePushToTalkReleasedAsync();
                }

                Assert.IsTrue(hud.IsShiftReportVisible);
                Assert.IsTrue(hud.IsReportHighlightButtonVisible);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void IntroVideoHook_FallsBackToStoryCardsWhenVideoAbsent_AndResolvesPathWhenPresent()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"loket_video_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);
            try
            {
                Assert.IsNull(ShiftSessionController.ResolveIntroVideoPath(tempDir));

                string videoDir = Path.Combine(tempDir, "Video");
                Directory.CreateDirectory(videoDir);
                string dummyMp4 = Path.Combine(videoDir, "LoketIntro.mp4");
                File.WriteAllBytes(dummyMp4, new byte[] { 0x00, 0x00, 0x00, 0x18 });

                Assert.AreEqual(dummyMp4, ShiftSessionController.ResolveIntroVideoPath(tempDir));
                Assert.IsNotNull(
                    ShiftSessionController.ResolveIntroVideoPath(Application.streamingAssetsPath),
                    "Expected real Blender intro video at Assets/StreamingAssets/Video/LoketIntro.mp4");

                var onboarding = new StoryOnboardingController();
                onboarding.BeginMicCheckOnly();
                Assert.AreEqual(OnboardingStage.MicCheck, onboarding.CurrentStage);

                var canvasGo = new GameObject("IntroVideoHudCanvas", typeof(Canvas));
                try
                {
                    var hud = canvasGo.AddComponent<LoketHudView>();
                    hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                    bool skipped = false;
                    hud.OnSkipIntroVideoRequested += () => skipped = true;
                    hud.ShowIntroVideoOverlay(null);
                    Assert.IsTrue(hud.IsIntroVideoVisible);
                    Assert.IsFalse(hud.IsMainMenuVisible);

                    Button skipBtn = hud.transform.Find("IntroVideoOverlay/BtnSkipIntroVideo")?.GetComponent<Button>();
                    Assert.IsNotNull(skipBtn);
                    skipBtn.onClick.Invoke();
                    Assert.IsTrue(skipped);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(canvasGo);
                }
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        private static readonly string[] ExpectedGameplayHudSpriteNames =
        {
            "TopStatusStrip", "NpcSubtitleStrip", "ChallengeDeskCard", "ExampleHonestyBadge",
            "EvaluationStampBanner", "EvaluationStampBanner_Pass", "EvaluationStampBanner_Fail",
            "BtnOpenSettings_Normal", "BtnOpenSettings_Hover", "BtnOpenSettings_Pressed",
            "BtnPushToTalk_Normal", "BtnPushToTalk_Hover", "BtnPushToTalk_Pressed", "BtnPushToTalk_Disabled", "BtnPushToTalk_Recording",
            "BtnReplayExample_Normal", "BtnReplayExample_Hover", "BtnReplayExample_Pressed", "BtnReplayExample_Disabled",
            "BtnReplaySelf_Normal", "BtnReplaySelf_Hover", "BtnReplaySelf_Pressed", "BtnReplaySelf_Disabled",
            "BtnCompareVoices_Normal", "BtnCompareVoices_Hover", "BtnCompareVoices_Pressed", "BtnCompareVoices_Disabled"
        };

        [Test]
        public void GameplayHudSprites_AllTwentySevenLoadAndApplyWithRecordingAndStampSwaps()
        {
            foreach (string spriteName in ExpectedGameplayHudSpriteNames)
            {
                Sprite s = Resources.Load<Sprite>($"UI/GameplayHUD/{spriteName}");
                Assert.IsNotNull(s, $"Expected gameplay HUD sprite at Resources/UI/GameplayHUD/{spriteName}");
            }

            var canvasGo = new GameObject("CustomGameplayHudCanvas", typeof(Canvas));
            try
            {
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                Assert.IsTrue(hud.HasCustomGameplayHudSprites);

                hud.SetHudState(HudState.Recording);
                Assert.AreEqual("BtnPushToTalk_Recording", hud.PushToTalkButton.GetComponent<Image>().sprite.name);

                hud.SetHudState(HudState.Ready);
                Assert.AreEqual("BtnPushToTalk_Normal", hud.PushToTalkButton.GetComponent<Image>().sprite.name);

                hud.ShowEvaluationStamp(new AccentEvaluationResult(
                    EvaluationStatus.Evaluated, 88, true, 0.9f, 0.85f, "teks", AccentDiagnostic.None, string.Empty));
                Assert.AreEqual("EvaluationStampBanner_Pass", hud.transform.Find("HudPlayLayer/EvaluationStampBanner").GetComponent<Image>().sprite.name);

                hud.ShowEvaluationStamp(new AccentEvaluationResult(
                    EvaluationStatus.Evaluated, 45, false, 0.4f, 0.5f, "teks", AccentDiagnostic.WordsInaccurate, "Kurang pas"));
                Assert.AreEqual("EvaluationStampBanner_Fail", hud.transform.Find("HudPlayLayer/EvaluationStampBanner").GetComponent<Image>().sprite.name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void ShiftSessionController_AllowsSelfReplayAndCompareEvenDuringGuestExitTransition()
        {
            var root = new GameObject("PostEvalReplayRoot");
            try
            {
                var canvasGo = new GameObject("Canvas", typeof(Canvas));
                canvasGo.transform.SetParent(root.transform, false);
                var hud = canvasGo.AddComponent<LoketHudView>();
                hud.BuildRuntimeUi(canvasGo.GetComponent<Canvas>());

                var session = root.AddComponent<ShiftSessionController>();
                session.SetProgressDataForTesting(new PlayerProgressData { hasCompletedOnboarding = true });
                session.BindSceneDependencies(null, null, null, hud, Resources.LoadAll<TribeProfile>("Tribes"));

                var mic = new TestMicForReplay();
                var transcriber = new TestTranscriberForReplay();
                session.Initialize(transcriber, mic);
                session.StartNewShift(seed: 11);

                Assert.IsTrue(session.CanTriggerSelfReplayAfterEvaluation(
                    isShiftActive: true,
                    isEvaluating: false,
                    isMicRecording: false,
                    hasCurrentGuestClip: true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private sealed class TestMicForReplay : IMicrophoneService
        {
            private readonly List<string> _devices = new List<string> { "Replay Test Mic" };
            public float[] NextPcm = Array.Empty<float>();
            public IReadOnlyList<string> AvailableDevices => _devices;
            public string SelectedDevice { get; set; } = "Replay Test Mic";
            public bool HasMicrophone => true;
            public bool IsRecording { get; private set; }
            public bool AutoVadEnabled { get; set; }
            public event Action<float[]> OnAutoVadUtteranceCaptured;

            public void RefreshDevices() { }
            public bool TryBeginRecording(out string errorMessage) { IsRecording = true; errorMessage = string.Empty; return true; }
            public bool TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage) { IsRecording = false; pcm = NextPcm; errorMessage = string.Empty; return true; }
            public float[] EndRecordingAndGetPcm16k() { IsRecording = false; return NextPcm; }
            public void FillLiveWaveformBars(float[] bars24) { }
            public void TriggerVad(float[] pcm) => OnAutoVadUtteranceCaptured?.Invoke(pcm);
        }

        private sealed class TestTranscriberForReplay : ITranscriber
        {
            public string NextTranscript = string.Empty;
            public bool IsReady => true;
            public Task<string> TranscribeAsync(float[] pcm16kMono) => Task.FromResult(NextTranscript);
        }
    }
}
