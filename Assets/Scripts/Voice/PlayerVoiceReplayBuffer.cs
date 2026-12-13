using System;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public sealed class PlayerVoiceReplayBuffer : IDisposable
    {
        public const int SampleRate = 16000;

        private float[] _currentGuestPcm;
        private AudioClip _currentGuestClip;

        private float[] _highlightPcm;
        private AudioClip _highlightClip;
        private int _highlightScore;
        private bool _highlightIsFunnyFail;
        private string _highlightTribeName = string.Empty;

        public bool HasCurrentGuestClip => _currentGuestPcm != null && _currentGuestPcm.Length > 0;
        public bool HasHighlightClip => _highlightPcm != null && _highlightPcm.Length > 0;

        public string HighlightCaption
        {
            get
            {
                if (!HasHighlightClip)
                {
                    return string.Empty;
                }
                return _highlightIsFunnyFail
                    ? $"Putar Momen Terkocak ({_highlightTribeName} {_highlightScore}%)"
                    : $"Putar Momen Paling Fasih ({_highlightTribeName} {_highlightScore}%)";
            }
        }

        public void RecordAttempt(float[] rawPcm16k, string tribeDisplayName, int score, bool passed)
        {
            if (rawPcm16k == null || rawPcm16k.Length == 0)
            {
                return;
            }

            TrimResult trimmed = VoiceActivityTrimmer.TrimAndPad(
                rawPcm16k,
                sampleRate: SampleRate,
                rmsSilenceThreshold: 0.015f,
                minSpeechSeconds: 0.15f);

            if (!trimmed.IsValidSpeech || trimmed.TrimmedSamples == null || trimmed.TrimmedSamples.Length == 0)
            {
                return;
            }

            float[] copy = new float[trimmed.TrimmedSamples.Length];
            Array.Copy(trimmed.TrimmedSamples, copy, trimmed.TrimmedSamples.Length);

            DestroyClipSafe(ref _currentGuestClip);
            _currentGuestPcm = copy;

            string safeTribe = string.IsNullOrWhiteSpace(tribeDisplayName) ? "Tamu" : tribeDisplayName;
            bool isFunnyCandidate = !passed || score < 70;

            bool shouldReplaceHighlight = false;
            if (!HasHighlightClip)
            {
                shouldReplaceHighlight = true;
            }
            else if (isFunnyCandidate)
            {
                if (!_highlightIsFunnyFail || score <= _highlightScore)
                {
                    shouldReplaceHighlight = true;
                }
            }
            else if (!_highlightIsFunnyFail && score >= _highlightScore)
            {
                shouldReplaceHighlight = true;
            }

            if (shouldReplaceHighlight)
            {
                DestroyClipSafe(ref _highlightClip);
                _highlightPcm = new float[copy.Length];
                Array.Copy(copy, _highlightPcm, copy.Length);
                _highlightScore = score;
                _highlightIsFunnyFail = isFunnyCandidate;
                _highlightTribeName = safeTribe;
            }
        }

        public AudioClip GetOrCreateCurrentGuestClip()
        {
            if (!HasCurrentGuestClip)
            {
                return null;
            }
            if (_currentGuestClip == null)
            {
                _currentGuestClip = CreateClipFromPcm16k(_currentGuestPcm, "PlayerAttemptReplay");
            }
            return _currentGuestClip;
        }

        public AudioClip GetOrCreateHighlightClip()
        {
            if (!HasHighlightClip)
            {
                return null;
            }
            if (_highlightClip == null)
            {
                _highlightClip = CreateClipFromPcm16k(_highlightPcm, "PlayerShiftHighlightReplay");
            }
            return _highlightClip;
        }

        public void ClearCurrentGuest()
        {
            DestroyClipSafe(ref _currentGuestClip);
            _currentGuestPcm = null;
        }

        public void ResetShift()
        {
            ClearCurrentGuest();
            DestroyClipSafe(ref _highlightClip);
            _highlightPcm = null;
            _highlightScore = 0;
            _highlightIsFunnyFail = false;
            _highlightTribeName = string.Empty;
        }

        public void Dispose()
        {
            ResetShift();
        }

        public static string BuildRoastComment(int finalScore, float textSim, float prosodySim, string tribeDisplayName, bool passed)
        {
            string tribe = string.IsNullOrWhiteSpace(tribeDisplayName) ? "daerah" : tribeDisplayName;

            if (passed)
            {
                if (finalScore >= 90)
                {
                    return $"Pak Kepala Balai: Waduh, ini mah asli warga {tribe}! Tamunya sampai tersenyum lebar.";
                }
                if (finalScore >= 78)
                {
                    return $"Pak Kepala Balai: Mantap, cengkok {tribe}-nya mulai masuk! Lanjut tamu berikutnya.";
                }
                return $"Pak Kepala Balai: Nyaris kena SP, untung tamu {tribe}-nya lagi baik hati hari ini!";
            }

            if (textSim >= 0.72f && prosodySim < 0.55f)
            {
                return $"Pak Kepala Balai: Katanya sudah pas, tapi logat {tribe}-nya masih kaku seperti baca pengumuman upacara!";
            }
            if (prosodySim >= 0.70f && textSim < 0.55f)
            {
                return $"Pak Kepala Balai: Gayanya sudah pede banget, tapi kalimat {tribe}-nya meleset ke mana-mana!";
            }
            if (finalScore >= 50)
            {
                return $"Pak Kepala Balai: Sedikit lagi dapat cengkok {tribe}-nya! Coba tekan [C] untuk dengar perbandingan suaramu.";
            }
            return $"Pak Kepala Balai: Wah, tamu {tribe}-nya sampai bengong! Coba putar suaramu sendiri pakai [R].";
        }

        private static AudioClip CreateClipFromPcm16k(float[] pcm, string clipName)
        {
            if (pcm == null || pcm.Length == 0)
            {
                return null;
            }

            AudioClip clip = AudioClip.Create(clipName, pcm.Length, 1, SampleRate, stream: false);
            clip.SetData(pcm, 0);
            return clip;
        }

        private static void DestroyClipSafe(ref AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(clip);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
            clip = null;
        }
    }
}
