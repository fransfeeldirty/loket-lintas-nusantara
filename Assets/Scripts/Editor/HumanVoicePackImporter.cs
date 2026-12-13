using System;
using System.Diagnostics;
using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LoketNusantara.Editor
{
    public static class HumanVoicePackImporter
    {
        public const string DefaultSoundFolder = @"D:\LoketNusantara_Assets\Sound";
        private const int TargetSampleRate = 16000;
        public const string DenoiseAudioFilter =
            "highpass=f=85,lowpass=f=7600,afftdn=nr=14:nf=-28:tn=1,agate=threshold=0.012:ratio=2.5:attack=10:release=120,loudnorm=I=-16:TP=-1.5:LRA=11";

        [MenuItem("Tools/Loket Nusantara/5. Import Real Human Voices (Sound Folder)")]
        public static void RunBatchImport()
        {
            ImportFromSoundFolder(DefaultSoundFolder);
        }

        public static void ImportFromSoundFolder(string sourceRoot = DefaultSoundFolder)
        {
            if (!Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException($"Sound source folder not found: {sourceRoot}");
            }

            string ffmpegExe = ResolveFfmpegExecutable();
            TribeProfile[] profiles = Resources.LoadAll<TribeProfile>("Tribes");
            int updatedTribes = 0;

            foreach (TribeProfile profile in profiles)
            {
                NormalizeSeedTypos(profile);

                string tribeDir = ResolveTribeSourceDir(sourceRoot, profile.tribeId);
                if (string.IsNullOrEmpty(tribeDir))
                {
                    Debug.Log($"[HumanVoicePackImporter] Folder not found for '{profile.tribeId}', keeping starter audio.");
                    EditorUtility.SetDirty(profile);
                    continue;
                }

                bool anyFileImported = false;
                string destDir = $"Assets/Audio/Voices/{profile.tribeId}";
                Directory.CreateDirectory(destDir);

                if (TryImportSlot(ffmpegExe, tribeDir, 1, $"{destDir}/{profile.tribeId}_greeting_human.wav", out AudioClip greetClip))
                {
                    profile.greetingClip = greetClip;
                    anyFileImported = true;
                }

                for (int idx = 0; idx < 6 && idx < profile.challengePhrases.Count; idx++)
                {
                    int teksNum = idx + 2;
                    string wavPath = $"{destDir}/{profile.tribeId}_phrase_{idx + 1}_human.wav";
                    if (TryImportSlot(ffmpegExe, tribeDir, teksNum, wavPath, out AudioClip phraseClip))
                    {
                        PhraseEntry entry = profile.challengePhrases[idx];
                        entry.referenceVoiceClip = phraseClip;
                        entry.isHumanRecorded = true;
                        entry.bakedProsody = BakeProsodyFromClip(phraseClip);
                        anyFileImported = true;
                    }
                }

                if (TryImportSlot(ffmpegExe, tribeDir, 8, $"{destDir}/{profile.tribeId}_pass_human.wav", out AudioClip passClip))
                {
                    profile.passPraiseClip = passClip;
                    anyFileImported = true;
                }

                if (TryImportSlot(ffmpegExe, tribeDir, 9, $"{destDir}/{profile.tribeId}_fail_human.wav", out AudioClip failClip))
                {
                    profile.failTeaseClip = failClip;
                    anyFileImported = true;
                }

                if (anyFileImported)
                {
                    updatedTribes++;
                }

                EditorUtility.SetDirty(profile);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[HumanVoicePackImporter] Imported real human voices for {updatedTribes}/{profiles.Length} tribes.");
        }

        public static bool HasValidWavHeader(string wavPath)
        {
            if (!File.Exists(wavPath))
            {
                return false;
            }

            var info = new FileInfo(wavPath);
            if (info.Length <= 44)
            {
                return false;
            }

            byte[] header = new byte[12];
            using (var fs = new FileStream(wavPath, FileMode.Open, FileAccess.Read))
            {
                if (fs.Read(header, 0, 12) < 12)
                {
                    return false;
                }
            }

            return header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                && header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E';
        }

        private static bool TryImportSlot(
            string ffmpegExe,
            string tribeDir,
            int teksNumber,
            string targetWavAssetPath,
            out AudioClip clip)
        {
            clip = null;
            string sourceFile = FindSourceAudioFile(tribeDir, teksNumber);
            if (string.IsNullOrEmpty(sourceFile))
            {
                return false;
            }

            ConvertToMono16kWav(ffmpegExe, sourceFile, targetWavAssetPath);
            if (!HasValidWavHeader(targetWavAssetPath))
            {
                throw new InvalidDataException($"Converted WAV failed RIFF/WAVE validation: {targetWavAssetPath}");
            }

            AssetDatabase.ImportAsset(targetWavAssetPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(targetWavAssetPath) is AudioImporter importer)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }

            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(targetWavAssetPath);
            return clip != null;
        }

        public static string ResolveTribeSourceDir(string sourceRoot, string tribeId)
        {
            if (string.IsNullOrWhiteSpace(sourceRoot) || string.IsNullOrWhiteSpace(tribeId))
            {
                return null;
            }

            string direct = Path.Combine(sourceRoot, tribeId);
            if (Directory.Exists(direct))
            {
                return direct;
            }

            if (string.Equals(tribeId, "Batak", StringComparison.OrdinalIgnoreCase))
            {
                string medanAlias = Path.Combine(sourceRoot, "Medan");
                if (Directory.Exists(medanAlias))
                {
                    return medanAlias;
                }
            }

            return null;
        }

        private static string FindSourceAudioFile(string tribeDir, int teksNumber)
        {
            string[] candidates =
            {
                Path.Combine(tribeDir, $"Teks {teksNumber}.ogg"),
                Path.Combine(tribeDir, $"Teks {teksNumber}.wav"),
                Path.Combine(tribeDir, $"teks_{teksNumber}.ogg"),
                Path.Combine(tribeDir, $"Teks_{teksNumber}.ogg")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return null;
        }

        private static void ConvertToMono16kWav(string ffmpegExe, string inputPath, string outputWavPath)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpegExe,
                Arguments = $"-y -hide_banner -loglevel error -i \"{inputPath}\" -af \"{DenoiseAudioFilter}\" -ac 1 -ar {TargetSampleRate} -sample_fmt s16 \"{outputWavPath}\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = false,
                CreateNoWindow = true
            };

            using (Process proc = Process.Start(psi))
            {
                if (proc == null)
                {
                    throw new InvalidOperationException("Failed to start ffmpeg process.");
                }
                string stderr = proc.StandardError.ReadToEnd();
                if (!proc.WaitForExit(30000))
                {
                    try { proc.Kill(); } catch { }
                    throw new TimeoutException($"ffmpeg timed out on '{inputPath}'.");
                }
                if (proc.ExitCode != 0)
                {
                    throw new InvalidOperationException($"ffmpeg exited with {proc.ExitCode} on '{inputPath}': {stderr}");
                }
            }
        }

        private static ProsodyContour BakeProsodyFromClip(AudioClip clip)
        {
            float[] raw = new float[clip.samples * clip.channels];
            clip.GetData(raw, 0);
            float[] mono = clip.channels == 1 ? raw : DownmixToMono(raw, clip.channels);
            TrimResult trim = VoiceActivityTrimmer.TrimAndPad(mono, clip.frequency);
            float[] clean = trim.IsValidSpeech ? trim.TrimmedSamples : mono;
            return ProsodyExtractor.Extract(clean, clip.frequency).Contour;
        }

        private static float[] DownmixToMono(float[] interleaved, int channels)
        {
            int frames = interleaved.Length / channels;
            float[] mono = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float sum = 0f;
                int baseIdx = i * channels;
                for (int c = 0; c < channels; c++)
                {
                    sum += interleaved[baseIdx + c];
                }
                mono[i] = sum / channels;
            }
            return mono;
        }

        private static void NormalizeSeedTypos(TribeProfile profile)
        {
            if (profile.tribeId == "Sunda" && profile.challengePhrases.Count > 4)
            {
                profile.challengePhrases[4].targetPhrase = profile.challengePhrases[4].targetPhrase.TrimStart();
            }
            else if (profile.tribeId == "Bali" && profile.challengePhrases.Count > 3)
            {
                profile.challengePhrases[3].targetPhrase = profile.challengePhrases[3].targetPhrase.Replace("Bagus gati angina ", "Bagus gati angine ");
            }
        }

        private static string ResolveFfmpegExecutable()
        {
            string localWingetRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "WinGet", "Packages");

            if (Directory.Exists(localWingetRoot))
            {
                string[] found = Directory.GetFiles(localWingetRoot, "ffmpeg.exe", SearchOption.AllDirectories);
                if (found.Length > 0)
                {
                    return found[0];
                }
            }

            return "ffmpeg";
        }
    }
}
