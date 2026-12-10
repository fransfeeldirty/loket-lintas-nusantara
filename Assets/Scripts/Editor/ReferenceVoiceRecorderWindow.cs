using System;
using System.IO;
using System.Text;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public sealed class ReferenceVoiceRecorderWindow : EditorWindow
    {
        public const int RecordingSampleRate = 16000;
        public const int MaxRecordSeconds = 10;

        private TribeProfile[] _profiles = Array.Empty<TribeProfile>();
        private int _selectedProfileIndex;
        private int _selectedMicIndex;
        private Vector2 _scroll;
        private AudioClip _activeRecordingClip;
        private int _recordingPhraseIndex = -99;
        private string _activeMicDevice;

        [MenuItem("Tools/Loket Nusantara/Reference Voice Recorder")]
        public static void OpenWindow()
        {
            var win = GetWindow<ReferenceVoiceRecorderWindow>("Voice Recorder");
            win.minSize = new Vector2(560f, 460f);
            win.RefreshProfiles();
        }

        private void OnEnable()
        {
            RefreshProfiles();
        }

        private void RefreshProfiles()
        {
            _profiles = Resources.LoadAll<TribeProfile>("Tribes");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Loket Lintas Nusantara: Perekam Suara Patokan", EditorStyles.boldLabel);

            if (_profiles == null || _profiles.Length == 0)
            {
                EditorGUILayout.HelpBox("Belum ada TribeProfile di Assets/Resources/Tribes. Jalankan Starter Pack Generator terlebih dahulu.", MessageType.Info);
                if (GUILayout.Button("Muat Ulang Daftar Suku"))
                {
                    RefreshProfiles();
                }
                return;
            }

            string[] tribeLabels = new string[_profiles.Length];
            for (int i = 0; i < _profiles.Length; i++)
            {
                tribeLabels[i] = $"{_profiles[i].tribeDisplayName} ({_profiles[i].regionName})";
            }
            _selectedProfileIndex = Mathf.Clamp(_selectedProfileIndex, 0, _profiles.Length - 1);
            _selectedProfileIndex = EditorGUILayout.Popup("Pilih Suku", _selectedProfileIndex, tribeLabels);

            string[] mics = Microphone.devices;
            if (mics.Length == 0)
            {
                EditorGUILayout.HelpBox("Tidak ada mikrofon terdeteksi di komputer ini.", MessageType.Warning);
            }
            else
            {
                _selectedMicIndex = Mathf.Clamp(_selectedMicIndex, 0, mics.Length - 1);
                _selectedMicIndex = EditorGUILayout.Popup("Perangkat Mikrofon", _selectedMicIndex, mics);
            }

            EditorGUILayout.Space(8f);
            TribeProfile profile = _profiles[_selectedProfileIndex];
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            for (int i = 0; i < profile.challengePhrases.Count; i++)
            {
                PhraseEntry entry = profile.challengePhrases[i];
                EditorGUILayout.BeginVertical("box");
                string statusTag = entry.isHumanRecorded ? "[REKAMAN ASLI]" : "[CONTOH AWAL]";
                EditorGUILayout.LabelField($"Kalimat #{i + 1} {statusTag}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField(entry.targetPhrase, EditorStyles.wordWrappedLabel);

                EditorGUILayout.BeginHorizontal();
                GUI.enabled = mics.Length > 0 && _recordingPhraseIndex == -99;
                if (GUILayout.Button("Rekam", GUILayout.Width(90f)))
                {
                    BeginPhraseRecording(mics[_selectedMicIndex], i);
                }

                GUI.enabled = _recordingPhraseIndex == i;
                if (GUILayout.Button("Simpan", GUILayout.Width(90f)))
                {
                    FinishPhraseRecording(profile, i);
                }

                GUI.enabled = entry.referenceVoiceClip != null;
                if (GUILayout.Button("Buka Klip", GUILayout.Width(90f)))
                {
                    EditorGUIUtility.PingObject(entry.referenceVoiceClip);
                }
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();
        }

        private void BeginPhraseRecording(string micDevice, int phraseIndex)
        {
            _activeMicDevice = micDevice;
            _recordingPhraseIndex = phraseIndex;
            _activeRecordingClip = Microphone.Start(micDevice, false, MaxRecordSeconds, RecordingSampleRate);
        }

        private void FinishPhraseRecording(TribeProfile profile, int phraseIndex)
        {
            if (_activeRecordingClip == null)
            {
                _recordingPhraseIndex = -99;
                return;
            }

            int pos = Microphone.GetPosition(_activeMicDevice);
            Microphone.End(_activeMicDevice);
            if (pos <= 0)
            {
                pos = _activeRecordingClip.samples;
            }

            float[] buffer = new float[pos];
            _activeRecordingClip.GetData(buffer, 0);
            _activeRecordingClip = null;
            _recordingPhraseIndex = -99;

            SaveRecordedClipAndBakeProsody(profile, phraseIndex, buffer);
        }

        public static void SaveRecordedClipAndBakeProsody(
            TribeProfile profile,
            int phraseIndex,
            float[] pcm16kMono,
            string overrideAssetWavPath = null)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }
            if (phraseIndex < 0 || phraseIndex >= profile.challengePhrases.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(phraseIndex));
            }
            if (pcm16kMono == null || pcm16kMono.Length == 0)
            {
                throw new ArgumentException("Recorded PCM data cannot be empty.", nameof(pcm16kMono));
            }

            PhraseEntry entry = profile.challengePhrases[phraseIndex];
            TrimResult trim = VoiceActivityTrimmer.TrimAndPad(pcm16kMono, RecordingSampleRate);
            float[] cleanAudio = trim.IsValidSpeech ? trim.TrimmedSamples : pcm16kMono;

            string assetWavPath = string.IsNullOrWhiteSpace(overrideAssetWavPath)
                ? $"Assets/Audio/Voices/{profile.tribeId}/{entry.phraseId}_human.wav"
                : overrideAssetWavPath.Replace('\\', '/');

            EnsureDirectoryForAsset(assetWavPath);
            WriteWav16BitMono(assetWavPath, cleanAudio, RecordingSampleRate);
            AssetDatabase.ImportAsset(assetWavPath, ImportAssetOptions.ForceSynchronousImport);

            AudioClip importedClip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetWavPath);
            entry.referenceVoiceClip = importedClip;
            entry.isHumanRecorded = true;
            entry.bakedProsody = ProsodyExtractor.Extract(cleanAudio, RecordingSampleRate).Contour;

            if (AssetDatabase.Contains(profile))
            {
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
        }

        public static void WriteWav16BitMono(string filePath, float[] samples, int sampleRate)
        {
            int sampleCount = samples.Length;
            int byteRate = sampleRate * 2;
            int dataChunkSize = sampleCount * 2;

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataChunkSize);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));

                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2); // Block align
                bw.Write((short)16); // Bits per sample

                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataChunkSize);

                for (int i = 0; i < sampleCount; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                    short pcm16 = (short)Mathf.RoundToInt(clamped * 32767f);
                    bw.Write(pcm16);
                }
            }
        }

        public static void EnsureDirectoryForAsset(string assetFilePath)
        {
            string dir = Path.GetDirectoryName(assetFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
