using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEngine;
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
        private readonly float[] _waveformLevels = new float[24];

        private ITranscriber _transcriber;
        private IMicrophoneService _micService;
        private AccentEvaluator _evaluator;
        private ShiftScoreCalculator _scoreCalculator;
        private List<ShiftGuestAssignment> _activeQueue = new List<ShiftGuestAssignment>();

        private int _currentGuestIndex = -1;
        private bool _isShiftActive;
        private bool _isTransitioningGuest;
        private bool _isEvaluating;
        private int _selectedDeviceIdx;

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

            if (_transcriber == null && whisperManager != null)
            {
                var whisperTranscriber = new WhisperUnityTranscriber(whisperManager);
                IMicrophoneService mic = microphoneComponent != null
                    ? (IMicrophoneService)microphoneComponent
                    : gameObject.AddComponent<MicrophoneCaptureService>();
                Initialize(whisperTranscriber, mic);
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.LoadingModel);
                }
                await whisperTranscriber.EnsureLoadedAsync();
                if (hudView != null)
                {
                    hudView.SetHudState(HudState.Ready);
                }
            }

            SyncSettingsToHud();
        }

        private void OnDestroy()
        {
            if (_micService != null)
            {
                _micService.OnAutoVadUtteranceCaptured -= HandleAutoVadCaptured;
            }
        }

        private bool _hudEventsWired;

        private void WireHudEvents()
        {
            if (hudView == null || _hudEventsWired)
            {
                return;
            }
            _hudEventsWired = true;

            hudView.OnStartShiftRequested += () => StartNewShift();
            hudView.OnReplayExampleRequested += ReplayReferenceExample;
            hudView.OnPushToTalkDown += HandlePushToTalkPressed;
            hudView.OnPushToTalkUp += () => _ = HandlePushToTalkReleasedAsync();
            hudView.OnRecheckMicRequested += HandleRecheckMicrophone;
            hudView.OnCycleMicDeviceRequested += HandleCycleMicrophone;
            hudView.OnToggleAutoVadRequested += HandleToggleAutoVad;
            hudView.OnToggleReducedMotionRequested += HandleToggleReducedMotion;
            hudView.OnReturnToMainMenuRequested += ReturnToMainMenu;
            hudView.OnQuitRequested += () => Application.Quit();
        }

        public void StartNewShift(int? seed = null)
        {
            if (tribePool == null || tribePool.Length == 0)
            {
                tribePool = Resources.LoadAll<TribeProfile>("Tribes");
            }

            _scoreCalculator = new ShiftScoreCalculator(GuestsPerShift);
            _activeQueue = _deckManager.BuildShiftQueue(tribePool, GuestsPerShift, seed);
            _currentGuestIndex = -1;
            _isShiftActive = true;
            _isEvaluating = false;

            if (hudView != null)
            {
                hudView.ShowGameplayHud();
            }

            AdvanceToNextGuest();
        }

        private void ReturnToMainMenu()
        {
            _isShiftActive = false;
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

        public void ReplayReferenceExample()
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating || (_micService != null && _micService.IsRecording))
            {
                return;
            }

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

        public void HandlePushToTalkPressed()
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating || _micService == null)
            {
                return;
            }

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

            float[] pcm = _micService.EndRecordingAndGetPcm16k();
            await ProcessAttemptPcmAsync(pcm);
        }

        private async void HandleAutoVadCaptured(float[] pcm)
        {
            if (!_isShiftActive || _isTransitioningGuest || _isEvaluating)
            {
                return;
            }
            await ProcessAttemptPcmAsync(pcm);
        }

        private async Task ProcessAttemptPcmAsync(float[] pcm)
        {
            PhraseEntry phrase = CurrentPhrase;
            TribeProfile tribe = CurrentTribe;
            if (phrase == null || tribe == null)
            {
                return;
            }

            _isEvaluating = true;
            if (hudView != null)
            {
                hudView.SetHudState(HudState.Evaluating);
            }

            AccentEvaluationResult result = await _evaluator.EvaluateAsync(pcm, phrase, DefaultPassThreshold);
            _isEvaluating = false;

            if (hudView != null)
            {
                hudView.ShowEvaluationStamp(result);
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
                tribe.tribeDisplayName,
                result.FinalScore,
                DefaultPassThreshold);

            if (hudView != null)
            {
                hudView.UpdatePatienceAndSp(_scoreCalculator.CurrentGuestPatience, _scoreCalculator.SpCount);
            }

            if (outcome == AttemptOutcome.GuestPassed)
            {
                if (roomStage != null)
                {
                    roomStage.SetLampState(LampIndicatorState.PassGreen);
                }
                if (npcActor != null)
                {
                    npcActor.PlayVoiceClip(tribe.passPraiseClip, "ReactPass");
                }
                if (hudView != null)
                {
                    hudView.SetNpcSubtitle(tribe.npcDisplayName, tribe.passSubtitle);
                }

                if (Application.isPlaying)
                {
                    StartCoroutine(CompleteGuestExitAfterDelayCoroutine(1.8f));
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
                }
                if (npcActor != null)
                {
                    npcActor.PlayVoiceClip(tribe.failTeaseClip, "ReactFail");
                }
                if (hudView != null)
                {
                    hudView.SetNpcSubtitle(tribe.npcDisplayName, $"{tribe.failSubtitle} (Kesabaran habis: SP +1)");
                }

                if (Application.isPlaying)
                {
                    StartCoroutine(CompleteGuestExitAfterDelayCoroutine(2.0f));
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

        private IEnumerator CompleteGuestExitAfterDelayCoroutine(float delaySeconds)
        {
            _isTransitioningGuest = true;
            yield return new WaitForSeconds(delaySeconds);

            if (cameraRig != null)
            {
                cameraRig.FocusOnDoor();
            }
            if (roomStage != null)
            {
                roomStage.SetDoorOpen(true);
            }
            if (npcActor != null && roomStage != null && roomStage.DoorSpawnTransform != null)
            {
                yield return npcActor.WalkOutDoorCoroutine(roomStage.DoorSpawnTransform.position + Vector3.forward * 0.4f);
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
                if (hudView != null)
                {
                    hudView.ShowGameOver(_scoreCalculator.BuildReport());
                }
                return;
            }

            if (_scoreCalculator.IsShiftOver)
            {
                _isShiftActive = false;
                if (hudView != null)
                {
                    hudView.ShowShiftReport(_scoreCalculator.BuildReport());
                }
                return;
            }

            AdvanceToNextGuest();
        }

        private void AdvanceToNextGuest()
        {
            _currentGuestIndex++;
            if (_currentGuestIndex >= _activeQueue.Count)
            {
                _isShiftActive = false;
                if (hudView != null)
                {
                    hudView.ShowShiftReport(_scoreCalculator.BuildReport());
                }
                return;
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
                StartCoroutine(SpawnAndWalkInNpcCoroutine(current.Tribe));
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
            if (roomStage != null && roomStage.NpcChairTransform != null)
            {
                npc.transform.position = roomStage.NpcChairTransform.position;
                npc.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            }
            npcActor.BindNpcInstance(npc);
        }

        private IEnumerator SpawnAndWalkInNpcCoroutine(TribeProfile tribe)
        {
            _isTransitioningGuest = true;
            if (npcActor != null)
            {
                npcActor.ClearCurrentNpc();
            }

            Vector3 doorPos = (roomStage != null && roomStage.DoorSpawnTransform != null)
                ? roomStage.DoorSpawnTransform.position + new Vector3(0.45f, 0f, 0.25f)
                : new Vector3(-0.9f, 0f, 2.3f);
            Vector3 seatPos = (roomStage != null && roomStage.NpcChairTransform != null)
                ? roomStage.NpcChairTransform.position
                : new Vector3(0f, 0f, 0.95f);
            Vector3 lookToPlayer = cameraRig != null
                ? (cameraRig.transform.position - seatPos)
                : Vector3.back;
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

        private void HandleRecheckMicrophone()
        {
            if (_micService == null)
            {
                return;
            }
            _micService.RefreshDevices();
            SyncSettingsToHud();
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
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && hudView != null)
            {
                hudView.ToggleSettingsModal();
                return;
            }

            if (_micService != null && hudView != null && _isShiftActive)
            {
                _micService.FillLiveWaveformBars(_waveformLevels);
                hudView.UpdateWaveformBars(_waveformLevels);
            }

            if (!_isShiftActive || (hudView != null && hudView.IsSettingsVisible))
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                ReplayReferenceExample();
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
