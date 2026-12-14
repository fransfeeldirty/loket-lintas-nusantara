using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEngine;
using UnityEngine.Video;
using Whisper;

namespace LoketNusantara.Gameplay
{
    public sealed class ShiftSessionController : MonoBehaviour
    {
        public const int GuestsPerShift = 6;
        public const int DefaultPassThreshold = 65;

        [SerializeField] private RoomStageController roomStage;
        [SerializeField] private NpcActorController npcActor;
        [SerializeField] private DeskCameraRig cameraRig;
        [SerializeField] private LoketHudView hudView;
        [SerializeField] private WhisperManager whisperManager;
        [SerializeField] private MicrophoneCaptureService microphoneComponent;
        [SerializeField] private TribeProfile[] tribePool;

        private readonly ShiftDeckManager _deckManager = new ShiftDeckManager();
        private readonly StoryOnboardingController _onboarding = new StoryOnboardingController();
        private readonly PlayerVoiceReplayBuffer _voiceReplayBuffer = new PlayerVoiceReplayBuffer();
        private readonly float[] _waveformLevels = new float[24];

        private ITranscriber _transcriber;
        private IMicrophoneService _micService;
        private AccentEvaluator _evaluator;
        private ShiftScoreCalculator _scoreCalculator;
        private PlayerProgressData _progressData;
        private AudioSource _previewAudioSource;
        private AudioSource _playerReplayAudioSource;
        private VideoPlayer _introVideoPlayer;
        private AudioSource _introVideoAudioSource;
        private RenderTexture _introVideoRenderTexture;
        private bool _isPlayingIntroVideo;
        private int _introVideoStartFrame = -1;
        private Coroutine _compareRoutine;
        private List<ShiftGuestAssignment> _activeQueue = new List<ShiftGuestAssignment>();

        private int _currentGuestIndex = -1;
        private int _shiftGenerationId;
        private bool _isShiftActive;
        private bool _isEndlessMode;
        private bool _isTransitioningGuest;
        private bool _isEvaluating;
        private int _selectedDeviceIdx;
        private bool _hudEventsWired;

        public bool IsEndlessMode => _isEndlessMode;
        public int CurrentStreak => _scoreCalculator != null ? _scoreCalculator.CurrentStreak : 0;
        public int BestStreak => _scoreCalculator != null ? _scoreCalculator.BestStreak : 0;

        public TribeProfile CurrentTribe =>
            (_isShiftActive && _currentGuestIndex >= 0 && _currentGuestIndex < _activeQueue.Count)
                ? _activeQueue[_currentGuestIndex].Tribe
                : null;

        public PhraseEntry CurrentPhrase =>
            (_isShiftActive && _currentGuestIndex >= 0 && _currentGuestIndex < _activeQueue.Count)
                ? _activeQueue[_currentGuestIndex].Phrase
                : null;

        public int CurrentGuestPatience => _scoreCalculator != null ? _scoreCalculator.CurrentGuestPatience : 3;
        public int CurrentSpCount => _scoreCalculator != null ? _scoreCalculator.SpCount : 0;
        public OnboardingStage CurrentOnboardingStage => _onboarding.CurrentStage;
        public PlayerProgressData ProgressData => _progressData ?? (_progressData = LocalProgressStore.Load());

        public void BindSceneDependencies(
            RoomStageController stage,
            NpcActorController actor,
            DeskCameraRig cam,
            LoketHudView hud,
            TribeProfile[] tribes,
            WhisperManager whisper = null,
            MicrophoneCaptureService micComp = null)
        {
            roomStage = stage;
            npcActor = actor;
            cameraRig = cam;
            hudView = hud;
            tribePool = tribes;
            whisperManager = whisper;
            microphoneComponent = micComp;
        }

        public void Initialize(ITranscriber transcriber, IMicrophoneService micService)
        {
            if (_micService != null)
            {
                _micService.OnAutoVadUtteranceCaptured -= HandleAutoVadCaptured;
            }

            _transcriber = transcriber ?? throw new ArgumentNullException(nameof(transcriber));
            _micService = micService ?? throw new ArgumentNullException(nameof(micService));
            _evaluator = new AccentEvaluator(_transcriber);

            _micService.OnAutoVadUtteranceCaptured += HandleAutoVadCaptured;
            WireHudEvents();
            SyncSettingsToHud();
        }

        private async void Start()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (tribePool == null || tribePool.Length == 0)
            {
                tribePool = Resources.LoadAll<TribeProfile>("Tribes");
            }
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }

            if (_transcriber == null && whisperManager != null)
            {
                var whisperTranscriber = new WhisperUnityTranscriber(whisperManager);
                IMicrophoneService mic = microphoneComponent != null
                    ? (IMicrophoneService)microphoneComponent
                    : gameObject.AddComponent<MicrophoneCaptureService>();
                Initialize(whisperTranscriber, mic);
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.LoadingModel, "Memuat model suara Bahasa Indonesia...");
                }

                string firstLaunchVideo = ResolveIntroVideoPath(Application.streamingAssetsPath);
                if (ShouldPlayFirstLaunchIntroOnStart(Application.isPlaying, _progressData.hasCompletedOnboarding, firstLaunchVideo) && hudView != null)
                {
                    BeginIntroVideoPlayback(firstLaunchVideo);
                }

                await whisperTranscriber.EnsureLoadedAsync();
                if (hudView != null)
                {
                    if (whisperTranscriber.IsReady)
                    {
                        hudView.SetHudState(HudState.Ready);
                    }
                    else
                    {
                        hudView.SetHudState(HudState.LoadingModel, "Gagal memuat model suara lokal (ggml-tiny.bin tidak ditemukan).");
                    }
                }
            }

            SyncSettingsToHud();
        }

        private void OnDestroy()
        {
            StopIntroVideoPlayback();
            StopVoiceComparisonAndReplay();
            _voiceReplayBuffer.Dispose();
            if (_micService != null)
            {
                _micService.OnAutoVadUtteranceCaptured -= HandleAutoVadCaptured;
            }
        }

        private void WireHudEvents()
        {
            if (hudView == null || _hudEventsWired)
            {
                return;
            }
            _hudEventsWired = true;

            hudView.OnStartShiftRequested += HandleStartShiftMenuAction;
            hudView.OnStartEndlessRequested += () => StartEndlessShift();
            hudView.OnReplayStoryRequested += StartStoryOnboarding;
            hudView.OnSkipIntroVideoRequested += HandleSkipOrCompleteIntroVideo;
            hudView.OnOpenDialectHandbookRequested += OpenDialectHandbook;
            hudView.OnCloseDialectHandbookRequested += StopPreviewAudio;
            hudView.OnPreviewTribeGreetingRequested += PreviewTribeGreetingAudio;
            hudView.OnOnboardingNextRequested += HandleOnboardingNext;
            hudView.OnOnboardingSkipRequested += HandleOnboardingSkip;
            hudView.OnOnboardingMicTestDown += HandleOnboardingMicTestDown;
            hudView.OnOnboardingMicTestUp += HandleOnboardingMicTestUp;
            hudView.OnKeyboardToggleOnboardingMicTestRequested += HandleKeyboardToggleOnboardingMicTest;
            hudView.OnReplayExampleRequested += ReplayReferenceExample;
            hudView.OnReplaySelfRequested += ReplaySelfRecording;
            hudView.OnCompareVoicesRequested += CompareReferenceAndSelf;
            hudView.OnReportPlayHighlightRequested += PlayShiftHighlight;
            hudView.OnPushToTalkDown += HandlePushToTalkPressed;
            hudView.OnPushToTalkUp += () => _ = HandlePushToTalkReleasedAsync();
            hudView.OnKeyboardTogglePushToTalkRequested += HandleKeyboardTogglePushToTalk;
            hudView.OnOpenSettingsRequested += OpenOrToggleSettingsModal;
            hudView.OnRecheckMicRequested += HandleRecheckMicrophone;
            hudView.OnCycleMicDeviceRequested += HandleCycleMicrophone;
            hudView.OnToggleAutoVadRequested += HandleToggleAutoVad;
            hudView.OnToggleReducedMotionRequested += HandleToggleReducedMotion;
            hudView.OnReturnToMainMenuRequested += CancelShiftAndReturnToMainMenu;
            hudView.OnQuitRequested += () => Application.Quit();
        }

        public void HandleStartShiftMenuAction()
        {
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }

            if (!_progressData.hasCompletedOnboarding && !_isShiftActive && hudView != null && hudView.IsMainMenuVisible)
            {
                StartStoryOnboarding();
                return;
            }

            StartNewShift();
        }

        public static bool ShouldPlayFirstLaunchIntroOnStart(
            bool isPlaying,
            bool hasCompletedOnboarding,
            string introVideoPath)
        {
            return isPlaying && !hasCompletedOnboarding && !string.IsNullOrEmpty(introVideoPath);
        }

        public static string ResolveIntroVideoPath(string streamingAssetsRoot)
        {
            if (string.IsNullOrWhiteSpace(streamingAssetsRoot))
            {
                return null;
            }

            string mp4Path = Path.Combine(streamingAssetsRoot, "Video", "LoketIntro.mp4");
            if (File.Exists(mp4Path))
            {
                return mp4Path;
            }

            string webmPath = Path.Combine(streamingAssetsRoot, "Video", "LoketIntro.webm");
            if (File.Exists(webmPath))
            {
                return webmPath;
            }

            return null;
        }

        public void StartStoryOnboarding()
        {
            StopPreviewAudio();
            StopVoiceComparisonAndReplay();
            StopIntroVideoPlayback();

            if (Application.isPlaying && hudView != null)
            {
                string videoPath = ResolveIntroVideoPath(Application.streamingAssetsPath);
                if (!string.IsNullOrEmpty(videoPath))
                {
                    BeginIntroVideoPlayback(videoPath);
                    return;
                }
            }

            _onboarding.BeginOnboarding();
            if (hudView != null)
            {
                hudView.ShowStoryOnboarding(_onboarding);
            }
        }

        private void BeginIntroVideoPlayback(string videoPath)
        {
            if (_introVideoPlayer == null)
            {
                _introVideoPlayer = gameObject.AddComponent<VideoPlayer>();
                _introVideoPlayer.playOnAwake = false;
                _introVideoPlayer.isLooping = false;
                _introVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
                _introVideoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            }

            if (_introVideoAudioSource == null)
            {
                _introVideoAudioSource = gameObject.AddComponent<AudioSource>();
                _introVideoAudioSource.playOnAwake = false;
                _introVideoAudioSource.spatialBlend = 0f;
            }

            if (_introVideoRenderTexture == null)
            {
                _introVideoRenderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
                _introVideoRenderTexture.Create();
            }

            _introVideoPlayer.targetTexture = _introVideoRenderTexture;
            _introVideoPlayer.SetTargetAudioSource(0, _introVideoAudioSource);
            _introVideoPlayer.source = VideoSource.Url;
            _introVideoPlayer.url = new Uri(videoPath).AbsoluteUri;
            _introVideoPlayer.loopPointReached -= HandleIntroVideoFinished;
            _introVideoPlayer.loopPointReached += HandleIntroVideoFinished;
            _introVideoPlayer.errorReceived -= HandleIntroVideoError;
            _introVideoPlayer.errorReceived += HandleIntroVideoError;

            _isPlayingIntroVideo = true;
            _introVideoStartFrame = Time.frameCount;
            hudView.ShowIntroVideoOverlay(_introVideoRenderTexture);
            _introVideoPlayer.Play();
        }

        private void HandleIntroVideoFinished(VideoPlayer _)
        {
            HandleSkipOrCompleteIntroVideo();
        }

        private void HandleIntroVideoError(VideoPlayer _, string message)
        {
            Debug.LogWarning($"[ShiftSessionController] Gagal memutar video prolog: {message}. Beralih ke kartu cerita.");
            StopIntroVideoPlayback();
            _onboarding.BeginOnboarding();
            if (hudView != null)
            {
                hudView.ShowStoryOnboarding(_onboarding);
            }
        }

        private void HandleSkipOrCompleteIntroVideo()
        {
            if (!_isPlayingIntroVideo && (hudView == null || !hudView.IsIntroVideoVisible))
            {
                return;
            }

            StopIntroVideoPlayback();
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }
            _progressData.hasCompletedOnboarding = true;
            if (Application.isPlaying)
            {
                LocalProgressStore.Save(null, _progressData);
            }

            _onboarding.BeginMicCheckOnly();
            if (hudView != null)
            {
                hudView.ShowStoryOnboarding(_onboarding);
            }
        }

        private void StopIntroVideoPlayback()
        {
            _isPlayingIntroVideo = false;
            if (_introVideoPlayer != null)
            {
                _introVideoPlayer.loopPointReached -= HandleIntroVideoFinished;
                _introVideoPlayer.errorReceived -= HandleIntroVideoError;
                if (_introVideoPlayer.isPlaying)
                {
                    _introVideoPlayer.Stop();
                }
                _introVideoPlayer.targetTexture = null;
            }
            if (_introVideoAudioSource != null && _introVideoAudioSource.isPlaying)
            {
                _introVideoAudioSource.Stop();
            }
            if (_introVideoRenderTexture != null)
            {
                _introVideoRenderTexture.Release();
                if (Application.isPlaying)
                {
                    Destroy(_introVideoRenderTexture);
                }
                else
                {
                    DestroyImmediate(_introVideoRenderTexture);
                }
                _introVideoRenderTexture = null;
            }
        }

        public void SetProgressDataForTesting(PlayerProgressData data)
        {
            _progressData = data ?? new PlayerProgressData();
        }

        public static bool ShouldTriggerStorySpaceShortcut(bool isSpaceKeyDown, bool isOnboardingUiButtonSelected)
        {
            return isSpaceKeyDown && !isOnboardingUiButtonSelected;
        }

        public void HandleOnboardingNext()
        {
            if (_onboarding.CurrentStage == OnboardingStage.MicCheck)
            {
                CompleteOnboardingAndStartShift();
                return;
            }

            _onboarding.NextCard();
            if (hudView != null)
            {
                hudView.ShowStoryOnboarding(_onboarding);
            }
        }

        private void HandleOnboardingSkip()
        {
            CancelMicrophoneRecordingCleanly();
            CompleteOnboardingAndStartShift();
        }

        private void CompleteOnboardingAndStartShift()
        {
            _onboarding.SkipOnboarding();
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }
            _progressData.hasCompletedOnboarding = true;
            if (Application.isPlaying)
            {
                LocalProgressStore.Save(null, _progressData);
            }
            StartNewShift();
        }

        private void HandleKeyboardToggleOnboardingMicTest()
        {
            if (_micService != null && _micService.IsRecording)
            {
                HandleOnboardingMicTestUp();
            }
            else
            {
                HandleOnboardingMicTestDown();
            }
        }

        private void HandleOnboardingMicTestDown()
        {
            if (!_onboarding.IsActive || _onboarding.CurrentStage != OnboardingStage.MicCheck || _micService == null)
            {
                return;
            }
            if (!_micService.TryBeginRecording(out string errorMessage))
            {
                _micService.RefreshDevices();
                SyncSettingsToHud();
                _onboarding.SetMicAvailabilityStatus(_micService.HasMicrophone, _micService.SelectedDevice, errorMessage);
                if (hudView != null)
                {
                    hudView.ShowStoryOnboarding(_onboarding);
                }
            }
        }

        private void HandleOnboardingMicTestUp()
        {
            if (!_onboarding.IsActive || _onboarding.CurrentStage != OnboardingStage.MicCheck || _micService == null || !_micService.IsRecording)
            {
                return;
            }
            if (_micService.TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage))
            {
                _onboarding.EvaluateMicCheckSample(pcm);
                if (hudView != null)
                {
                    hudView.ShowStoryOnboarding(_onboarding);
                }
            }
            else
            {
                _micService.RefreshDevices();
                SyncSettingsToHud();
                _onboarding.SetMicAvailabilityStatus(_micService.HasMicrophone, _micService.SelectedDevice, errorMessage);
                if (hudView != null)
                {
                    hudView.ShowStoryOnboarding(_onboarding);
                }
            }
        }

        public void OpenDialectHandbook()
        {
            StopPreviewAudio();
            StopVoiceComparisonAndReplay();
            if (tribePool == null || tribePool.Length == 0)
            {
                tribePool = Resources.LoadAll<TribeProfile>("Tribes");
            }
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }
            if (hudView != null)
            {
                hudView.ShowDialectHandbook(tribePool, _progressData);
            }
        }

        private void PreviewTribeGreetingAudio(TribeProfile tribe)
        {
            if (tribe == null || tribe.greetingClip == null || !Application.isPlaying)
            {
                return;
            }
            StopVoiceComparisonAndReplay();
            if (_previewAudioSource == null)
            {
                _previewAudioSource = gameObject.AddComponent<AudioSource>();
                _previewAudioSource.playOnAwake = false;
                _previewAudioSource.spatialBlend = 0f;
            }
            _previewAudioSource.Stop();
            _previewAudioSource.clip = tribe.greetingClip;
            _previewAudioSource.Play();
        }

        private void StopPreviewAudio()
        {
            if (_previewAudioSource != null && _previewAudioSource.isPlaying)
            {
                _previewAudioSource.Stop();
            }
        }

        public void StartNewShift(int? seed = null)
        {
            StartShiftInternal(isEndlessMode: false, seed: seed);
        }

        public void StartEndlessShift(int? seed = null)
        {
            StartShiftInternal(isEndlessMode: true, seed: seed);
        }

        private void StartShiftInternal(bool isEndlessMode, int? seed)
        {
            StopAllCoroutines();
            StopPreviewAudio();
            StopIntroVideoPlayback();
            StopVoiceComparisonAndReplay();
            _voiceReplayBuffer.ResetShift();
            _shiftGenerationId++;
            _isEndlessMode = isEndlessMode;
            _isTransitioningGuest = false;
            _isEvaluating = false;
            CancelMicrophoneRecordingCleanly();

            if (tribePool == null || tribePool.Length == 0)
            {
                tribePool = Resources.LoadAll<TribeProfile>("Tribes");
            }

            if (_transcriber != null && !_transcriber.IsReady)
            {
                _isShiftActive = false;
                if (hudView != null)
                {
                    if (!hudView.IsMainMenuVisible)
                    {
                        hudView.ShowMainMenu();
                    }
                    hudView.SetHudState(HudState.LoadingModel, "Model suara Bahasa Indonesia belum siap dimuat.");
                }
                return;
            }

            if (hudView != null)
            {
                hudView.ResetShiftBadges();
                hudView.SetEndlessMode(isEndlessMode, 0);
                hudView.ShowGameplayHud();
            }

            _scoreCalculator = new ShiftScoreCalculator(GuestsPerShift, isEndlessMode: isEndlessMode);
            _activeQueue = _deckManager.BuildShiftQueue(tribePool, GuestsPerShift, seed);
            _currentGuestIndex = -1;
            _isShiftActive = true;

            AdvanceToNextGuest();
        }

        public static float ComputeExitDelaySeconds(AudioClip clip)
        {
            float clipLen = clip != null ? clip.length : 0f;
            return Mathf.Max(1.8f, clipLen + 0.35f);
        }

        public void CancelShiftAndReturnToMainMenu()
        {
            StopAllCoroutines();
            StopPreviewAudio();
            StopIntroVideoPlayback();
            StopVoiceComparisonAndReplay();
            _shiftGenerationId++;
            _isShiftActive = false;
            _isTransitioningGuest = false;
            _isEvaluating = false;
            CancelMicrophoneRecordingCleanly();

            if (npcActor != null)
            {
                npcActor.ClearCurrentNpc();
            }
            if (roomStage != null)
            {
                roomStage.SetLampState(LampIndicatorState.Neutral);
                roomStage.SetDoorOpen(false);
            }
            if (hudView != null)
            {
                SyncSettingsToHud();
                hudView.ShowMainMenu();
            }
        }

        public void OpenOrToggleSettingsModal()
        {
            if (hudView == null)
            {
                return;
            }

            if (!hudView.IsSettingsVisible)
            {
                bool interruptedReplay = IsSelfReplayPlaying;
                StopVoiceComparisonAndReplay();
                if (interruptedReplay)
                {
                    if (npcActor != null)
                    {
                        npcActor.StopVoiceAndReturnToIdle();
                    }
                    if (_isShiftActive && !_isEvaluating)
                    {
                        hudView.SetHudState(HudState.Ready);
                    }
                }
            }

            if (!hudView.IsSettingsVisible && _micService != null && _micService.IsRecording)
            {
                CancelMicrophoneRecordingCleanly();
                if (_isShiftActive)
                {
                    hudView.SetHudState(HudState.Ready);
                }
            }

            hudView.ToggleSettingsModal();
        }

        private void CancelMicrophoneRecordingCleanly()
        {
            if (_micService is MicrophoneCaptureService concrete)
            {
                concrete.CancelActiveRecording();
            }
            else if (_micService != null && _micService.IsRecording)
            {
                _micService.EndRecordingAndGetPcm16k();
            }
        }

        private void HandleKeyboardTogglePushToTalk()
        {
            if (_micService != null && _micService.IsRecording)
            {
                _ = HandlePushToTalkReleasedAsync();
            }
            else
            {
                HandlePushToTalkPressed();
            }
        }

        public void ReplayReferenceExample()
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating || (_micService != null && _micService.IsRecording))
            {
                return;
            }

            StopVoiceComparisonAndReplay();

            PhraseEntry phrase = CurrentPhrase;
            if (phrase != null && phrase.referenceVoiceClip != null && npcActor != null)
            {
                npcActor.PlayVoiceClip(phrase.referenceVoiceClip, "TalkGesture");
                if (hudView != null && CurrentTribe != null)
                {
                    hudView.SetNpcSubtitle(CurrentTribe.npcDisplayName, phrase.targetPhrase);
                }
            }
        }

        public bool IsSelfReplayPlaying =>
            _compareRoutine != null || (_playerReplayAudioSource != null && _playerReplayAudioSource.isPlaying);

        public bool CanTriggerSelfReplayAfterEvaluation(
            bool isShiftActive,
            bool isEvaluating,
            bool isMicRecording,
            bool hasCurrentGuestClip)
        {
            return isShiftActive && !isEvaluating && !isMicRecording && hasCurrentGuestClip;
        }

        public void ReplaySelfRecording()
        {
            if (!CanTriggerSelfReplayAfterEvaluation(
                _isShiftActive,
                _isEvaluating,
                _micService != null && _micService.IsRecording,
                _voiceReplayBuffer.HasCurrentGuestClip))
            {
                return;
            }

            StopVoiceComparisonAndReplay();
            if (npcActor != null)
            {
                npcActor.StopVoiceAndReturnToIdle();
                npcActor.SetExpression(NpcExpression.Neutral, 0f);
            }

            AudioClip clip = _voiceReplayBuffer.GetOrCreateCurrentGuestClip();
            PlayReplayClip(clip);
            if (hudView != null)
            {
                hudView.SetHudState(HudState.Ready, "Memutar: Suaramu sendiri...");
            }
        }

        public void CompareReferenceAndSelf()
        {
            if (!CanTriggerSelfReplayAfterEvaluation(
                _isShiftActive,
                _isEvaluating,
                _micService != null && _micService.IsRecording,
                _voiceReplayBuffer.HasCurrentGuestClip))
            {
                return;
            }

            PhraseEntry phrase = CurrentPhrase;
            AudioClip selfClip = _voiceReplayBuffer.GetOrCreateCurrentGuestClip();
            if (phrase == null || phrase.referenceVoiceClip == null || selfClip == null)
            {
                return;
            }

            StopVoiceComparisonAndReplay();
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                _compareRoutine = StartCoroutine(CompareReferenceAndSelfCoroutine(phrase, selfClip, _shiftGenerationId));
            }
            else if (hudView != null)
            {
                hudView.SetHudState(HudState.Ready, "Memutar perbandingan: Suara Asli -> Suaramu");
            }
        }

        private IEnumerator CompareReferenceAndSelfCoroutine(PhraseEntry phrase, AudioClip selfClip, int generation)
        {
            if (hudView != null)
            {
                hudView.SetHudState(HudState.Ready, "Memutar: Suara Asli...");
            }
            if (npcActor != null)
            {
                npcActor.PlayVoiceClip(phrase.referenceVoiceClip, "TalkGesture");
            }
            else
            {
                PlayReplayClip(phrase.referenceVoiceClip);
            }

            yield return new WaitForSeconds(Mathf.Max(0.4f, phrase.referenceVoiceClip.length) + 0.35f);

            if (!_isShiftActive || generation != _shiftGenerationId)
            {
                _compareRoutine = null;
                yield break;
            }

            if (hudView != null)
            {
                hudView.SetHudState(HudState.Ready, "Memutar: Suaramu sendiri...");
            }
            PlayReplayClip(selfClip);

            yield return new WaitForSeconds(Mathf.Max(0.3f, selfClip.length) + 0.1f);
            if (_isShiftActive && generation == _shiftGenerationId && hudView != null && !_isEvaluating)
            {
                hudView.SetHudState(HudState.Ready);
            }
            _compareRoutine = null;
        }

        public void PlayShiftHighlight()
        {
            if (!_voiceReplayBuffer.HasHighlightClip)
            {
                return;
            }
            StopPreviewAudio();
            StopVoiceComparisonAndReplay();
            PlayReplayClip(_voiceReplayBuffer.GetOrCreateHighlightClip());
        }

        public void StopVoiceComparisonAndReplay()
        {
            if (_compareRoutine != null)
            {
                StopCoroutine(_compareRoutine);
                _compareRoutine = null;
            }
            if (_playerReplayAudioSource != null)
            {
                if (_playerReplayAudioSource.isPlaying)
                {
                    _playerReplayAudioSource.Stop();
                }
                _playerReplayAudioSource.clip = null;
            }
        }

        private void PlayReplayClip(AudioClip clip)
        {
            if (clip == null || !Application.isPlaying)
            {
                return;
            }
            if (_playerReplayAudioSource == null)
            {
                _playerReplayAudioSource = gameObject.AddComponent<AudioSource>();
                _playerReplayAudioSource.playOnAwake = false;
                _playerReplayAudioSource.spatialBlend = 0f;
            }
            _playerReplayAudioSource.Stop();
            _playerReplayAudioSource.clip = clip;
            _playerReplayAudioSource.Play();
        }

        public void HandlePushToTalkPressed()
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating || _micService == null)
            {
                return;
            }
            if (_transcriber != null && !_transcriber.IsReady)
            {
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.LoadingModel);
                }
                return;
            }

            if (npcActor != null)
            {
                npcActor.StopVoiceAndReturnToIdle();
                npcActor.SetExpression(NpcExpression.Neutral, 0f);
            }
            StopVoiceComparisonAndReplay();
            if (hudView != null)
            {
                hudView.HideEvaluationStamp();
            }

            if (!_micService.TryBeginRecording(out string errorMessage))
            {
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.MicError, errorMessage);
                }
                return;
            }

            if (hudView != null)
            {
                hudView.SetHudState(HudState.Recording);
            }
        }

        public async Task HandlePushToTalkReleasedAsync()
        {
            if (!_isShiftActive || _micService == null || !_micService.IsRecording || _isEvaluating)
            {
                return;
            }

            if (!_micService.TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage))
            {
                SyncSettingsToHud();
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.MicError, errorMessage);
                }
                return;
            }

            await ProcessAttemptPcmAsync(pcm);
        }

        private async void HandleAutoVadCaptured(float[] pcm)
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating || IsSelfReplayPlaying || (npcActor != null && npcActor.IsSpeaking))
            {
                return;
            }
            await ProcessAttemptPcmAsync(pcm);
        }

        private async Task ProcessAttemptPcmAsync(float[] pcm)
        {
            StopVoiceComparisonAndReplay();
            PhraseEntry phrase = CurrentPhrase;
            TribeProfile tribe = CurrentTribe;
            if (phrase == null || tribe == null)
            {
                return;
            }

            int capturedGeneration = _shiftGenerationId;
            _isEvaluating = true;
            if (hudView != null)
            {
                hudView.SetHudState(HudState.Evaluating);
            }

            AccentEvaluationResult result;
            try
            {
                result = await _evaluator.EvaluateAsync(pcm, phrase, DefaultPassThreshold);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ShiftSessionController] Evaluasi suara gagal: {ex.Message}");
                if (_isShiftActive && capturedGeneration == _shiftGenerationId)
                {
                    _isEvaluating = false;
                    if (hudView != null)
                    {
                        hudView.SetHudState(HudState.Ready, "Terjadi kendala saat menilai suara, silakan coba ulangi.");
                    }
                }
                return;
            }

            if (!_isShiftActive || capturedGeneration != _shiftGenerationId)
            {
                _isEvaluating = false;
                return;
            }

            _isEvaluating = false;

            string roastComment = null;
            if (result.Status != EvaluationStatus.TooQuietOrShort)
            {
                _voiceReplayBuffer.RecordAttempt(pcm, tribe.tribeDisplayName, result.FinalScore, result.Passed);
                roastComment = PlayerVoiceReplayBuffer.BuildRoastComment(
                    result.FinalScore,
                    result.TextSimilarity,
                    result.ProsodySimilarity,
                    tribe.tribeDisplayName,
                    result.Passed);
            }

            if (hudView != null)
            {
                hudView.ShowEvaluationStamp(result, roastComment);
                hudView.SetSelfReplayAvailable(_voiceReplayBuffer.HasCurrentGuestClip);
            }

            if (result.Status == EvaluationStatus.TooQuietOrShort)
            {
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.Ready, result.FeedbackMessageId);
                }
                return;
            }

            AttemptOutcome outcome = _scoreCalculator.RecordAttempt(
                tribe.tribeId,
                tribe.tribeDisplayName,
                result.FinalScore,
                DefaultPassThreshold);

            if (hudView != null)
            {
                hudView.UpdatePatienceAndSp(
                    _scoreCalculator.CurrentGuestPatience,
                    _scoreCalculator.SpCount,
                    _isEndlessMode ? _scoreCalculator.CurrentStreak : -1);
            }

            if (npcActor != null)
            {
                npcActor.SetReactionForEvaluation(
                    result.FinalScore,
                    result.Passed,
                    spIssued: outcome == AttemptOutcome.GuestWalkedOutSpIssued);
            }

            if (cameraRig != null)
            {
                if (outcome == AttemptOutcome.GuestPassed && result.FinalScore >= 90)
                {
                    cameraRig.TriggerReactionPunch(CameraReactionKind.PerfectPraise);
                }
                else if (outcome == AttemptOutcome.GuestWalkedOutSpIssued)
                {
                    cameraRig.TriggerReactionPunch(CameraReactionKind.WarningStamp);
                }
                else if (!result.Passed && result.FinalScore < 45)
                {
                    cameraRig.TriggerReactionPunch(CameraReactionKind.RoastShock);
                }
            }

            if (outcome == AttemptOutcome.GuestPassed)
            {
                if (roomStage != null)
                {
                    roomStage.SetLampState(LampIndicatorState.PassGreen);
                    roomStage.PlayPassPayoffSfx();
                }
                if (npcActor != null)
                {
                    npcActor.PlayVoiceClip(tribe.passPraiseClip, "ReactPass");
                }
                if (hudView != null)
                {
                    hudView.SetGuestBadgeResult(_currentGuestIndex, tribe.tribeId, result.FinalScore, passed: true);
                    hudView.SetNpcSubtitle(tribe.npcDisplayName, tribe.passSubtitle);
                    hudView.SetHudState(HudState.Ready, "Berkas disahkan! Tekan [R] / [C] untuk dengar suaramu.");
                }

                if (Application.isPlaying)
                {
                    StartCoroutine(CompleteGuestExitAfterDelayCoroutine(ComputeExitDelaySeconds(tribe.passPraiseClip), capturedGeneration));
                }
                else
                {
                    CompleteGuestTransitionImmediate();
                }
            }
            else if (outcome == AttemptOutcome.GuestWalkedOutSpIssued)
            {
                if (roomStage != null)
                {
                    roomStage.SetLampState(LampIndicatorState.FailRed);
                    roomStage.PlayFailBuzzSfx();
                }
                if (npcActor != null)
                {
                    npcActor.PlayVoiceClip(tribe.failTeaseClip, "ReactFail");
                }
                if (hudView != null)
                {
                    hudView.SetGuestBadgeResult(_currentGuestIndex, tribe.tribeId, 0, passed: false);
                    hudView.SetNpcSubtitle(tribe.npcDisplayName, $"{tribe.failSubtitle} (Kesabaran habis: SP +1)");
                    hudView.SetHudState(HudState.Ready, "Tamu keluar (SP +1). Tekan [R] / [C] untuk dengar suaramu.");
                }

                if (Application.isPlaying)
                {
                    StartCoroutine(CompleteGuestExitAfterDelayCoroutine(ComputeExitDelaySeconds(tribe.failTeaseClip), capturedGeneration));
                }
                else
                {
                    CompleteGuestTransitionImmediate();
                }
            }
            else
            {
                if (roomStage != null)
                {
                    roomStage.SetLampState(LampIndicatorState.FailRed);
                    roomStage.PlayFailBuzzSfx();
                }
                if (npcActor != null)
                {
                    npcActor.PlayVoiceClip(tribe.failTeaseClip, "ReactFail");
                }
                if (hudView != null)
                {
                    hudView.SetNpcSubtitle(tribe.npcDisplayName, tribe.failSubtitle);
                    hudView.SetHudState(HudState.Ready);
                }
            }
        }

        private IEnumerator CompleteGuestExitAfterDelayCoroutine(float delaySeconds, int generation)
        {
            _isTransitioningGuest = true;
            yield return new WaitForSeconds(delaySeconds);

            while (_isShiftActive && generation == _shiftGenerationId && IsSelfReplayPlaying)
            {
                yield return null;
            }

            if (_isShiftActive && generation == _shiftGenerationId && _playerReplayAudioSource != null && _playerReplayAudioSource.clip != null)
            {
                yield return new WaitForSeconds(0.45f);
            }

            if (!_isShiftActive || generation != _shiftGenerationId)
            {
                yield break;
            }

            if (cameraRig != null)
            {
                cameraRig.FocusOnDoor();
            }
            if (roomStage != null)
            {
                roomStage.SetDoorOpen(true);
            }
            if (npcActor != null && roomStage != null)
            {
                Vector3 exitTarget = roomStage.DoorwayEntryWorldPosition - roomStage.PlayerSideForwardDirection * 0.35f;
                yield return npcActor.WalkOutDoorCoroutine(exitTarget);
                npcActor.ClearCurrentNpc();
            }
            if (roomStage != null)
            {
                roomStage.SetDoorOpen(false);
            }

            _isTransitioningGuest = false;
            CompleteGuestTransitionImmediate();
        }

        private void CompleteGuestTransitionImmediate()
        {
            if (_scoreCalculator.IsFired)
            {
                _isShiftActive = false;
                ShiftReport report = _scoreCalculator.BuildReport();
                if (_isEndlessMode)
                {
                    if (_progressData == null)
                    {
                        _progressData = LocalProgressStore.Load();
                    }
                    bool isNewEndlessRecord = LocalProgressStore.RecordEndlessSession(
                        _progressData,
                        _scoreCalculator.PassedGuestCount,
                        _scoreCalculator.BestStreak,
                        report.AverageScore);
                    RecordAndPersistShiftProgress(report);
                    if (hudView != null)
                    {
                        hudView.UpdateEndlessRecordSummary(_progressData);
                        hudView.ShowEndlessReport(report, _scoreCalculator.PassedGuestCount, _scoreCalculator.BestStreak, isNewEndlessRecord);
                        hudView.SetReportHighlightAvailable(_voiceReplayBuffer.HasHighlightClip, _voiceReplayBuffer.HighlightCaption);
                    }
                }
                else
                {
                    RecordAndPersistShiftProgress(report);
                    if (hudView != null)
                    {
                        hudView.ShowGameOver(report);
                        hudView.SetReportHighlightAvailable(_voiceReplayBuffer.HasHighlightClip, _voiceReplayBuffer.HighlightCaption);
                    }
                }
                return;
            }

            if (_scoreCalculator.IsShiftOver)
            {
                _isShiftActive = false;
                ShiftReport report = _scoreCalculator.BuildReport();
                List<string> newRecords = RecordAndPersistShiftProgress(report);
                if (hudView != null)
                {
                    hudView.ShowShiftReport(report, newRecords);
                    hudView.SetReportHighlightAvailable(_voiceReplayBuffer.HasHighlightClip, _voiceReplayBuffer.HighlightCaption);
                }
                return;
            }

            AdvanceToNextGuest();
        }

        private List<string> RecordAndPersistShiftProgress(ShiftReport report)
        {
            if (_progressData == null)
            {
                _progressData = LocalProgressStore.Load();
            }
            _progressData.hasCompletedOnboarding = true;
            List<string> newRecords = LocalProgressStore.RecordShiftReport(_progressData, report);
            if (Application.isPlaying)
            {
                LocalProgressStore.Save(null, _progressData);
            }
            return newRecords;
        }

        private void AdvanceToNextGuest()
        {
            _currentGuestIndex++;
            if (_isEndlessMode && _currentGuestIndex >= _activeQueue.Count && tribePool != null && tribePool.Length > 0)
            {
                _deckManager.AppendNextCycle(_activeQueue, tribePool);
            }

            if (_currentGuestIndex >= _activeQueue.Count)
            {
                _isShiftActive = false;
                ShiftReport report = _scoreCalculator.BuildReport();
                List<string> newRecords = RecordAndPersistShiftProgress(report);
                if (hudView != null)
                {
                    hudView.ShowShiftReport(report, newRecords);
                    hudView.SetReportHighlightAvailable(_voiceReplayBuffer.HasHighlightClip, _voiceReplayBuffer.HighlightCaption);
                }
                return;
            }

            StopVoiceComparisonAndReplay();
            _voiceReplayBuffer.ClearCurrentGuest();
            if (npcActor != null)
            {
                npcActor.SetExpression(NpcExpression.Neutral, 0f);
            }

            ShiftGuestAssignment current = _activeQueue[_currentGuestIndex];
            if (roomStage != null)
            {
                roomStage.SetLampState(LampIndicatorState.Neutral);
                roomStage.ApplyTribeTheme(current.Tribe);
            }

            if (hudView != null)
            {
                hudView.HideEvaluationStamp();
                hudView.SetSelfReplayAvailable(false);
                hudView.BindChallenge(
                    current.Tribe,
                    current.Phrase,
                    _scoreCalculator.CurrentGuestPatience,
                    _scoreCalculator.SpCount,
                    _currentGuestIndex + 1,
                    GuestsPerShift);
                hudView.SetNpcSubtitle(current.Tribe.npcDisplayName, current.Tribe.greetingSubtitle);
                hudView.SetHudState(HudState.Ready);
            }

            if (Application.isPlaying)
            {
                StartCoroutine(SpawnAndWalkInNpcCoroutine(current.Tribe, _shiftGenerationId));
            }
            else
            {
                SpawnNpcAtChairImmediate(current.Tribe);
            }
        }

        private void SpawnNpcAtChairImmediate(TribeProfile tribe)
        {
            if (npcActor == null || tribe == null || tribe.npcPrefab == null)
            {
                return;
            }
            npcActor.ClearCurrentNpc();
            GameObject npc = Instantiate(tribe.npcPrefab, transform);
            Vector3 seatPos = roomStage != null ? roomStage.SeatedNpcWorldPosition : new Vector3(0f, 0f, 0.95f);
            Vector3 facing = roomStage != null ? roomStage.PlayerSideForwardDirection : Vector3.back;
            npc.transform.position = seatPos;
            npc.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
            npcActor.BindNpcInstance(npc);
        }

        private IEnumerator SpawnAndWalkInNpcCoroutine(TribeProfile tribe, int generation)
        {
            _isTransitioningGuest = true;
            if (npcActor != null)
            {
                npcActor.ClearCurrentNpc();
            }

            Vector3 doorPos = roomStage != null
                ? roomStage.DoorwayEntryWorldPosition - roomStage.PlayerSideForwardDirection * 0.25f
                : new Vector3(-0.9f, 0f, 2.3f);
            Vector3 seatPos = roomStage != null
                ? roomStage.SeatedNpcWorldPosition
                : new Vector3(0f, 0f, 0.95f);
            Vector3 lookToPlayer = cameraRig != null
                ? (cameraRig.transform.position - seatPos)
                : (roomStage != null ? roomStage.PlayerSideForwardDirection : Vector3.back);
            lookToPlayer.y = 0f;
            Quaternion seatRot = lookToPlayer.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(lookToPlayer.normalized, Vector3.up)
                : Quaternion.LookRotation(Vector3.back, Vector3.up);

            if (cameraRig != null)
            {
                cameraRig.FocusOnDoor();
            }
            if (roomStage != null)
            {
                roomStage.SetDoorOpen(true);
            }

            if (npcActor != null && tribe.npcPrefab != null)
            {
                GameObject npc = Instantiate(tribe.npcPrefab, transform);
                npcActor.BindNpcInstance(npc);
                yield return npcActor.WalkToSeatCoroutine(doorPos, seatPos, seatRot);
            }

            if (!_isShiftActive || generation != _shiftGenerationId)
            {
                yield break;
            }

            if (roomStage != null)
            {
                roomStage.SetDoorOpen(false);
            }
            if (cameraRig != null)
            {
                cameraRig.FocusOnSeatedNpc();
            }

            if (npcActor != null && tribe.greetingClip != null)
            {
                npcActor.PlayVoiceClip(tribe.greetingClip, "TalkGesture");
            }

            _isTransitioningGuest = false;
        }

        public void HandleRecheckMicrophone()
        {
            if (_micService == null)
            {
                return;
            }
            _micService.RefreshDevices();
            SyncSettingsToHud();

            if (_onboarding.IsActive && _onboarding.CurrentStage == OnboardingStage.MicCheck)
            {
                _onboarding.SetMicAvailabilityStatus(_micService.HasMicrophone, _micService.SelectedDevice);
                if (hudView != null)
                {
                    hudView.ShowStoryOnboarding(_onboarding);
                }
            }

            if (hudView != null && _isShiftActive)
            {
                if (_micService.HasMicrophone)
                {
                    hudView.SetHudState(HudState.Ready);
                }
                else
                {
                    hudView.SetHudState(HudState.MicError, "Mikrofon masih belum terdeteksi.");
                }
            }
        }

        private void HandleCycleMicrophone()
        {
            if (_micService == null)
            {
                return;
            }
            _micService.RefreshDevices();
            if (_micService.AvailableDevices.Count > 0)
            {
                _selectedDeviceIdx = (_selectedDeviceIdx + 1) % _micService.AvailableDevices.Count;
                _micService.SelectedDevice = _micService.AvailableDevices[_selectedDeviceIdx];
            }
            SyncSettingsToHud();
        }

        private void HandleToggleAutoVad()
        {
            if (_micService == null)
            {
                return;
            }
            _micService.AutoVadEnabled = !_micService.AutoVadEnabled;
            SyncSettingsToHud();
        }

        private void HandleToggleReducedMotion()
        {
            if (cameraRig == null)
            {
                return;
            }
            cameraRig.ReducedMotion = !cameraRig.ReducedMotion;
            SyncSettingsToHud();
        }

        private void SyncSettingsToHud()
        {
            if (hudView == null)
            {
                return;
            }
            bool hasMic = _micService != null && _micService.HasMicrophone;
            string dev = hasMic ? _micService.SelectedDevice : "-";
            bool vad = _micService != null && _micService.AutoVadEnabled;
            bool redMotion = cameraRig != null && cameraRig.ReducedMotion;
            hudView.UpdateMicrophoneSummary(dev, hasMic, vad, redMotion);
            hudView.UpdateEndlessRecordSummary(_progressData);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab) && hudView != null)
            {
                bool backward = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                hudView.CycleSelectableFocus(backward);
            }

            if (_isPlayingIntroVideo || (hudView != null && hudView.IsIntroVideoVisible))
            {
                if (Time.frameCount > _introVideoStartFrame && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space)))
                {
                    HandleSkipOrCompleteIntroVideo();
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (hudView != null && hudView.IsDialectHandbookVisible)
                {
                    StopPreviewAudio();
                    hudView.CloseDialectHandbook();
                    return;
                }
                OpenOrToggleSettingsModal();
                return;
            }

            if (_micService is MicrophoneCaptureService concreteMic)
            {
                bool onOnboardingMic = _onboarding.IsActive && _onboarding.CurrentStage == OnboardingStage.MicCheck;
                concreteMic.PassiveMonitorAllowed = hudView != null && (hudView.IsMainMenuVisible || onOnboardingMic || _isShiftActive);
                concreteMic.VadGateOpen = _isShiftActive
                    && !_isTransitioningGuest
                    && !_isEvaluating
                    && !IsSelfReplayPlaying
                    && (npcActor == null || !npcActor.IsSpeaking)
                    && (hudView == null || !hudView.IsSettingsVisible)
                    && (hudView == null || hudView.CurrentState == HudState.Ready);
            }

            if (_micService != null && hudView != null)
            {
                _micService.FillLiveWaveformBars(_waveformLevels);
                if (_isShiftActive)
                {
                    hudView.UpdateWaveformBars(_waveformLevels);
                }
                else if (hudView.IsStoryOnboardingVisible && _onboarding.CurrentStage == OnboardingStage.MicCheck)
                {
                    float avg = 0f;
                    for (int i = 0; i < _waveformLevels.Length; i++)
                    {
                        avg += _waveformLevels[i];
                    }
                    hudView.UpdateOnboardingMicMeter(avg / _waveformLevels.Length, _micService.IsRecording);
                }
                else if (hudView.IsMainMenuVisible)
                {
                    float avg = 0f;
                    for (int i = 0; i < _waveformLevels.Length; i++)
                    {
                        avg += _waveformLevels[i];
                    }
                    hudView.UpdateMainMenuMicMeter(avg / _waveformLevels.Length);
                }
            }

            if (hudView != null && hudView.IsStoryOnboardingVisible && !hudView.IsSettingsVisible)
            {
                if (_onboarding.CurrentStage != OnboardingStage.MicCheck &&
                    ShouldTriggerStorySpaceShortcut(Input.GetKeyDown(KeyCode.Space), hudView.IsAnyOnboardingButtonSelected()))
                {
                    HandleOnboardingNext();
                }
                else if (_onboarding.CurrentStage == OnboardingStage.MicCheck)
                {
                    if (Input.GetKeyDown(KeyCode.V))
                    {
                        HandleOnboardingMicTestDown();
                    }
                    else if (Input.GetKeyUp(KeyCode.V))
                    {
                        HandleOnboardingMicTestUp();
                    }
                }
                return;
            }

            if (!_isShiftActive || (hudView != null && hudView.IsSettingsVisible))
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                ReplayReferenceExample();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                ReplaySelfRecording();
            }
            else if (Input.GetKeyDown(KeyCode.C))
            {
                CompareReferenceAndSelf();
            }

            if (Input.GetKeyDown(KeyCode.V))
            {
                HandlePushToTalkPressed();
            }
            else if (Input.GetKeyUp(KeyCode.V))
            {
                _ = HandlePushToTalkReleasedAsync();
            }
        }
    }
}
