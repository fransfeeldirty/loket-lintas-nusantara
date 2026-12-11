using System.Collections;
using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public sealed class NpcActorController : MonoBehaviour
    {
        private GameObject _npcInstance;
        private Animator _animator;
        private AudioSource _voiceSource;
        private SkinnedMeshRenderer _skinnedMesh;
        private int _mouthOpenIndex = -1;
        private float _currentMouthWeight;
        private bool _wasVoicePlaying;
        private readonly float[] _audioSampleWindow = new float[256];

        public GameObject CurrentNpcInstance => _npcInstance;
        public bool IsSpeaking => _voiceSource != null && _voiceSource.isPlaying;
        public string LastPlayedAnimationState { get; private set; } = "SitIdle";

        public void BindNpcInstance(GameObject npcInstance)
        {
            _npcInstance = npcInstance;
            _currentMouthWeight = 0f;
            _wasVoicePlaying = false;
            LastPlayedAnimationState = "SitIdle";

            if (_npcInstance == null)
            {
                _animator = null;
                _voiceSource = null;
                _skinnedMesh = null;
                _mouthOpenIndex = -1;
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
            _mouthOpenIndex = (_skinnedMesh != null && _skinnedMesh.sharedMesh != null)
                ? _skinnedMesh.sharedMesh.GetBlendShapeIndex("MouthOpen")
                : -1;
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

        private void Update()
        {
            bool playing = _voiceSource != null && _voiceSource.isPlaying;
            CheckVoiceCompletionTransition(playing);

            if (_skinnedMesh == null || _mouthOpenIndex < 0)
            {
                return;
            }

            if (playing)
            {
                _voiceSource.GetOutputData(_audioSampleWindow, 0);
                _currentMouthWeight = ComputeMouthOpenWeight(_audioSampleWindow, _currentMouthWeight, Time.deltaTime);
            }
            else
            {
                _currentMouthWeight = ComputeMouthOpenWeight(null, _currentMouthWeight, Time.deltaTime);
            }

            _skinnedMesh.SetBlendShapeWeight(_mouthOpenIndex, _currentMouthWeight);
        }
    }
}
