using System.Collections;
using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public enum NpcExpression
    {
        Neutral,
        Smile,
        Frown,
        Surprised
    }

    public sealed class NpcActorController : MonoBehaviour
    {
        private const float BlinkCloseSeconds = 0.06f;
        private const float BlinkOpenSeconds = 0.08f;
        private const float BlinkTotalSeconds = BlinkCloseSeconds + BlinkOpenSeconds;

        private GameObject _npcInstance;
        private Animator _animator;
        private AudioSource _voiceSource;
        private SkinnedMeshRenderer _skinnedMesh;

        private int _mouthOpenIndex = -1;
        private int _blinkIndex = -1;
        private int _smileIndex = -1;
        private int _frownIndex = -1;
        private int _surprisedIndex = -1;

        private float _currentMouthWeight;
        private float _currentBlinkWeight;
        private float _currentSmileWeight;
        private float _currentFrownWeight;
        private float _currentSurprisedWeight;

        private NpcExpression _targetExpression = NpcExpression.Neutral;
        private float _expressionHoldRemaining;
        private NpcExpression _followUpExpression = NpcExpression.Neutral;
        private float _followUpHoldSeconds;

        private float _nextBlinkCountdown = 3.2f;
        private float _blinkElapsed = -1f;

        private bool _wasVoicePlaying;
        private readonly float[] _audioSampleWindow = new float[256];

        public GameObject CurrentNpcInstance => _npcInstance;
        public bool IsSpeaking => _voiceSource != null && _voiceSource.isPlaying;
        public string LastPlayedAnimationState { get; private set; } = "SitIdle";
        public NpcExpression CurrentExpression => _targetExpression;
        public bool HasExpressionBlendShapes => _blinkIndex >= 0 || _smileIndex >= 0 || _frownIndex >= 0 || _surprisedIndex >= 0;
        public float CurrentBlinkWeight => _currentBlinkWeight;
        public float CurrentSmileWeight => _currentSmileWeight;
        public float CurrentFrownWeight => _currentFrownWeight;
        public float CurrentSurprisedWeight => _currentSurprisedWeight;

        public void BindNpcInstance(GameObject npcInstance)
        {
            _npcInstance = npcInstance;
            _currentMouthWeight = 0f;
            _currentBlinkWeight = 0f;
            _currentSmileWeight = 0f;
            _currentFrownWeight = 0f;
            _currentSurprisedWeight = 0f;
            _targetExpression = NpcExpression.Neutral;
            _expressionHoldRemaining = 0f;
            _followUpExpression = NpcExpression.Neutral;
            _followUpHoldSeconds = 0f;
            _nextBlinkCountdown = Random.Range(2.8f, 5.0f);
            _blinkElapsed = -1f;
            _wasVoicePlaying = false;
            LastPlayedAnimationState = "SitIdle";

            if (_npcInstance == null)
            {
                _animator = null;
                _voiceSource = null;
                _skinnedMesh = null;
                _mouthOpenIndex = -1;
                _blinkIndex = -1;
                _smileIndex = -1;
                _frownIndex = -1;
                _surprisedIndex = -1;
                return;
            }

            _animator = _npcInstance.GetComponent<Animator>();
            _voiceSource = _npcInstance.GetComponent<AudioSource>();
            if (_voiceSource == null)
            {
                _voiceSource = _npcInstance.AddComponent<AudioSource>();
                _voiceSource.playOnAwake = false;
            }

            _skinnedMesh = _npcInstance.GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh mesh = _skinnedMesh != null ? _skinnedMesh.sharedMesh : null;
            _mouthOpenIndex = mesh != null ? mesh.GetBlendShapeIndex("MouthOpen") : -1;
            _blinkIndex = mesh != null ? mesh.GetBlendShapeIndex("Blink") : -1;
            _smileIndex = mesh != null ? mesh.GetBlendShapeIndex("Smile") : -1;
            _frownIndex = mesh != null ? mesh.GetBlendShapeIndex("Frown") : -1;
            _surprisedIndex = mesh != null ? mesh.GetBlendShapeIndex("Surprised") : -1;

            ApplyAllFacialBlendShapes();
        }

        public void ClearCurrentNpc()
        {
            if (_npcInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_npcInstance);
                }
                else
                {
                    DestroyImmediate(_npcInstance);
                }
            }
            BindNpcInstance(null);
        }

        public void SetExpression(
            NpcExpression expression,
            float holdSeconds = 2.5f,
            NpcExpression followUp = NpcExpression.Neutral,
            float followUpHoldSeconds = 2.0f)
        {
            _targetExpression = expression;
            _expressionHoldRemaining = expression == NpcExpression.Neutral ? 0f : Mathf.Max(0.1f, holdSeconds);
            _followUpExpression = expression == NpcExpression.Neutral ? NpcExpression.Neutral : followUp;
            _followUpHoldSeconds = followUp == NpcExpression.Neutral ? 0f : Mathf.Max(0.1f, followUpHoldSeconds);
        }

        public void SetReactionForEvaluation(int finalScore, bool passed, bool spIssued)
        {
            if (passed)
            {
                if (finalScore >= 92)
                {
                    SetExpression(NpcExpression.Surprised, 0.40f, NpcExpression.Smile, 2.6f);
                }
                else
                {
                    SetExpression(NpcExpression.Smile, 2.5f);
                }
                return;
            }

            if (spIssued || finalScore < 40)
            {
                SetExpression(NpcExpression.Surprised, 0.35f, NpcExpression.Frown, 2.6f);
            }
            else
            {
                SetExpression(NpcExpression.Frown, 2.2f);
            }
        }

        public void PlayAnimationState(string stateName)
        {
            if (!string.IsNullOrEmpty(stateName))
            {
                LastPlayedAnimationState = stateName;
                if (_animator != null)
                {
                    _animator.CrossFadeInFixedTime(stateName, 0.18f);
                }
            }
        }

        public void PlayVoiceClip(AudioClip clip, string animStateName = "TalkGesture")
        {
            PlayAnimationState(animStateName);
            if (_voiceSource != null && clip != null)
            {
                _voiceSource.Stop();
                _voiceSource.clip = clip;
                if (Application.isPlaying)
                {
                    _voiceSource.Play();
                    _wasVoicePlaying = true;
                }
            }
        }

        public void StopVoiceAndReturnToIdle()
        {
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }
            _wasVoicePlaying = false;
            if (LastPlayedAnimationState == "TalkGesture")
            {
                PlayAnimationState("SitIdle");
            }
            if (_skinnedMesh != null && _mouthOpenIndex >= 0)
            {
                _currentMouthWeight = 0f;
                _skinnedMesh.SetBlendShapeWeight(_mouthOpenIndex, 0f);
            }
        }

        public void SimulateSpeakingFinishedWhileInTalkGesture()
        {
            LastPlayedAnimationState = "TalkGesture";
            _wasVoicePlaying = true;
            CheckVoiceCompletionTransition(currentlyPlaying: false);
        }

        private void CheckVoiceCompletionTransition(bool currentlyPlaying)
        {
            if (_wasVoicePlaying && !currentlyPlaying)
            {
                _wasVoicePlaying = false;
                if (LastPlayedAnimationState == "TalkGesture")
                {
                    PlayAnimationState("SitIdle");
                }
            }
            else if (currentlyPlaying)
            {
                _wasVoicePlaying = true;
            }
        }

        public IEnumerator WalkToSeatCoroutine(Vector3 doorEntryPos, Vector3 seatPos, Quaternion seatFacingRot, float walkSeconds = 1.15f)
        {
            if (_npcInstance == null)
            {
                yield break;
            }

            _npcInstance.transform.position = doorEntryPos;
            Vector3 flatDir = seatPos - doorEntryPos;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.001f)
            {
                _npcInstance.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            }

            PlayAnimationState("Walk");
            float elapsed = 0f;
            while (elapsed < walkSeconds && _npcInstance != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, walkSeconds));
                _npcInstance.transform.position = Vector3.Lerp(doorEntryPos, seatPos, Mathf.SmoothStep(0f, 1f, u));
                yield return null;
            }

            if (_npcInstance != null)
            {
                _npcInstance.transform.position = seatPos;
                _npcInstance.transform.rotation = seatFacingRot;
                PlayAnimationState("SitDown");
                yield return new WaitForSeconds(0.55f);
            }
        }

        public IEnumerator WalkOutDoorCoroutine(Vector3 exitPos, float walkSeconds = 0.95f)
        {
            if (_npcInstance == null)
            {
                yield break;
            }

            Vector3 startPos = _npcInstance.transform.position;
            Vector3 flatDir = exitPos - startPos;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.001f)
            {
                _npcInstance.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            }

            PlayAnimationState("Walk");
            float elapsed = 0f;
            while (elapsed < walkSeconds && _npcInstance != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, walkSeconds));
                _npcInstance.transform.position = Vector3.Lerp(startPos, exitPos, u);
                yield return null;
            }
        }

        public static float ComputeMouthOpenWeight(float[] audioWindow, float currentWeight, float dt)
        {
            float rms = 0f;
            if (audioWindow != null && audioWindow.Length > 0)
            {
                float sumSq = 0f;
                for (int i = 0; i < audioWindow.Length; i++)
                {
                    float s = audioWindow[i];
                    sumSq += s * s;
                }
                rms = Mathf.Sqrt(sumSq / audioWindow.Length);
            }

            float target = rms > 0.008f ? Mathf.Clamp(rms * 380f, 0f, 100f) : 0f;
            float speed = target > currentWeight ? 26f : 12f;
            return Mathf.Lerp(currentWeight, target, 1f - Mathf.Exp(-speed * Mathf.Max(0f, dt)));
        }

        public void StepFacialAnimation(float dt)
        {
            float safeDt = Mathf.Max(0f, dt);

            if (_targetExpression != NpcExpression.Neutral && _expressionHoldRemaining > 0f)
            {
                _expressionHoldRemaining -= safeDt;
                if (_expressionHoldRemaining <= 0f)
                {
                    if (_followUpExpression != NpcExpression.Neutral)
                    {
                        _targetExpression = _followUpExpression;
                        _expressionHoldRemaining = _followUpHoldSeconds;
                        _followUpExpression = NpcExpression.Neutral;
                        _followUpHoldSeconds = 0f;
                    }
                    else
                    {
                        _targetExpression = NpcExpression.Neutral;
                        _expressionHoldRemaining = 0f;
                    }
                }
            }

            float smileTarget = _targetExpression == NpcExpression.Smile ? 100f : 0f;
            float frownTarget = _targetExpression == NpcExpression.Frown ? 100f : 0f;
            float surprisedTarget = _targetExpression == NpcExpression.Surprised ? 100f : 0f;
            float blendFactor = 1f - Mathf.Exp(-10f * safeDt);

            _currentSmileWeight = Mathf.Lerp(_currentSmileWeight, smileTarget, blendFactor);
            _currentFrownWeight = Mathf.Lerp(_currentFrownWeight, frownTarget, blendFactor);
            _currentSurprisedWeight = Mathf.Lerp(_currentSurprisedWeight, surprisedTarget, blendFactor);

            if (_targetExpression == NpcExpression.Surprised)
            {
                _blinkElapsed = -1f;
                _currentBlinkWeight = Mathf.Lerp(_currentBlinkWeight, 0f, blendFactor);
            }
            else if (_blinkElapsed >= 0f)
            {
                _blinkElapsed += safeDt;
                if (_blinkElapsed >= BlinkTotalSeconds)
                {
                    _blinkElapsed = -1f;
                    _currentBlinkWeight = 0f;
                    _nextBlinkCountdown = Random.Range(2.8f, 5.5f);
                }
                else if (_blinkElapsed < BlinkCloseSeconds)
                {
                    _currentBlinkWeight = Mathf.Lerp(0f, 100f, _blinkElapsed / BlinkCloseSeconds);
                }
                else
                {
                    float openT = (_blinkElapsed - BlinkCloseSeconds) / BlinkOpenSeconds;
                    _currentBlinkWeight = Mathf.Lerp(100f, 0f, openT);
                }
            }
            else
            {
                _nextBlinkCountdown -= safeDt;
                if (_nextBlinkCountdown <= 0f)
                {
                    _blinkElapsed = 0f;
                }
                _currentBlinkWeight = 0f;
            }

            ApplyAllFacialBlendShapes();
        }

        private void ApplyAllFacialBlendShapes()
        {
            if (_skinnedMesh == null)
            {
                return;
            }
            if (_mouthOpenIndex >= 0)
            {
                _skinnedMesh.SetBlendShapeWeight(_mouthOpenIndex, _currentMouthWeight);
            }
            if (_blinkIndex >= 0)
            {
                _skinnedMesh.SetBlendShapeWeight(_blinkIndex, _currentBlinkWeight);
            }
            if (_smileIndex >= 0)
            {
                _skinnedMesh.SetBlendShapeWeight(_smileIndex, _currentSmileWeight);
            }
            if (_frownIndex >= 0)
            {
                _skinnedMesh.SetBlendShapeWeight(_frownIndex, _currentFrownWeight);
            }
            if (_surprisedIndex >= 0)
            {
                _skinnedMesh.SetBlendShapeWeight(_surprisedIndex, _currentSurprisedWeight);
            }
        }

        private void Update()
        {
            bool playing = _voiceSource != null && _voiceSource.isPlaying;
            CheckVoiceCompletionTransition(playing);

            if (_skinnedMesh == null)
            {
                return;
            }

            if (_mouthOpenIndex >= 0)
            {
                if (playing)
                {
                    _voiceSource.GetOutputData(_audioSampleWindow, 0);
                    _currentMouthWeight = ComputeMouthOpenWeight(_audioSampleWindow, _currentMouthWeight, Time.deltaTime);
                }
                else
                {
                    _currentMouthWeight = ComputeMouthOpenWeight(null, _currentMouthWeight, Time.deltaTime);
                }
            }

            StepFacialAnimation(Time.deltaTime);
        }
    }
}
