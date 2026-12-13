using System.IO;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public static class PayoffSfxGenerator
    {
        public const string SfxDirectory = "Assets/Resources/SFX";
        private const int SampleRate = 44100;

        [MenuItem("Tools/Loket Nusantara/6. Generate Payoff SFX")]
        public static void GeneratePayoffSfxAssets()
        {
            Directory.CreateDirectory(SfxDirectory);

            WriteStampPassWav($"{SfxDirectory}/Sfx_StampPass.wav");
            WriteBellPassWav($"{SfxDirectory}/Sfx_BellPass.wav");
            WriteFailBuzzWav($"{SfxDirectory}/Sfx_FailBuzz.wav");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[PayoffSfxGenerator] Generated Sfx_StampPass, Sfx_BellPass, and Sfx_FailBuzz.");
        }

        private static void WriteStampPassWav(string path)
        {
            int len = Mathf.RoundToInt(SampleRate * 0.28f);
            float[] buf = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float thumpFreq = Mathf.Lerp(145f, 52f, Mathf.Clamp01(t * 14f));
                float thumpEnv = Mathf.Exp(-22f * t) * Mathf.Clamp01(t / 0.003f);
                float clickEnv = Mathf.Exp(-70f * t);
                float snap = Mathf.Sin(2f * Mathf.PI * 520f * t) * clickEnv * 0.35f;
                float body = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * thumpEnv * 0.78f;
                buf[i] = Mathf.Clamp(body + snap, -0.95f, 0.95f);
            }
            ReferenceVoiceRecorderWindow.WriteWav16BitMono(path, buf, SampleRate);
        }

        private static void WriteBellPassWav(string path)
        {
            int len = Mathf.RoundToInt(SampleRate * 0.85f);
            float[] buf = new float[len];
            int secondToneStart = Mathf.RoundToInt(SampleRate * 0.14f);

            for (int i = 0; i < len; i++)
            {
                float t1 = i / (float)SampleRate;
                float env1 = Mathf.Exp(-5.5f * t1) * Mathf.Clamp01(t1 / 0.004f);
                float tone1 = (0.65f * Mathf.Sin(2f * Mathf.PI * 880f * t1)
                             + 0.25f * Mathf.Sin(2f * Mathf.PI * 1760f * t1)) * env1;

                float tone2 = 0f;
                if (i >= secondToneStart)
                {
                    float t2 = (i - secondToneStart) / (float)SampleRate;
                    float env2 = Mathf.Exp(-4.2f * t2) * Mathf.Clamp01(t2 / 0.004f);
                    tone2 = (0.70f * Mathf.Sin(2f * Mathf.PI * 1318.5f * t2)
                           + 0.22f * Mathf.Sin(2f * Mathf.PI * 2637f * t2)) * env2;
                }

                buf[i] = Mathf.Clamp((tone1 + tone2) * 0.42f, -0.95f, 0.95f);
            }
            ReferenceVoiceRecorderWindow.WriteWav16BitMono(path, buf, SampleRate);
        }

        private static void WriteFailBuzzWav(string path)
        {
            int len = Mathf.RoundToInt(SampleRate * 0.26f);
            float[] buf = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.26f)) * Mathf.Exp(-3.5f * t);
                float sig = 0.55f * Mathf.Sin(2f * Mathf.PI * 165f * t)
                          + 0.30f * Mathf.Sin(2f * Mathf.PI * 247f * t)
                          + 0.15f * Mathf.Sin(2f * Mathf.PI * 330f * t);
                buf[i] = Mathf.Clamp(sig * env * 0.45f, -0.95f, 0.95f);
            }
            ReferenceVoiceRecorderWindow.WriteWav16BitMono(path, buf, SampleRate);
        }
    }
}
