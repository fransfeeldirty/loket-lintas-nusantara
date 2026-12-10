using System;
using System.Collections.Generic;
using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Voice;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public static class StarterPackAssetGenerator
    {
        private sealed class PhraseSeed
        {
            public string Text;
            public string[] Aliases;

            public PhraseSeed(string text, params string[] aliases)
            {
                Text = text;
                Aliases = aliases ?? Array.Empty<string>();
            }
        }

        private sealed class TribeSeed
        {
            public string Id;
            public string DisplayName;
            public string Region;
            public string NpcName;
            public string PropPrefabName;
            public Color SkyTop;
            public Color SkyBottom;
            public Color AccentSilhouette;
            public float BaseVoiceHz;
            public float PitchExcursionSemitones;
            public float[] StingNotesHz;
            public string Greeting;
            public string PassPraise;
            public string FailTease;
            public PhraseSeed[] Phrases;
        }

        [MenuItem("Tools/Loket Nusantara/2. Generate Opsi 1 Starter Pack")]
        public static void GenerateAllStarterAssets()
        {
            Directory.CreateDirectory("Assets/Art/Panoramas");
            Directory.CreateDirectory("Assets/Audio/Stings");
            Directory.CreateDirectory("Assets/Audio/Voices");
            Directory.CreateDirectory("Assets/Resources/Tribes");

            TribeSeed[] seeds = BuildTribeSeeds();

            foreach (TribeSeed seed in seeds)
            {
                string panoPath = $"Assets/Art/Panoramas/Panorama_{seed.Id}.png";
                GenerateRegionalPanoramaPng(panoPath, seed);

                string stingPath = $"Assets/Audio/Stings/Sting_{seed.Id}.wav";
                float[] stingSamples = SynthesizeRegionalSting(seed.StingNotesHz, seed.Id, sampleRate: 44100);
                ReferenceVoiceRecorderWindow.WriteWav16BitMono(stingPath, stingSamples, 44100);

                string voiceDir = $"Assets/Audio/Voices/{seed.Id}";
                Directory.CreateDirectory(voiceDir);

                WriteInitialVoiceWav($"{voiceDir}/{seed.Id}_greeting.wav", seed.Greeting, seed, 0);
                WriteInitialVoiceWav($"{voiceDir}/{seed.Id}_pass.wav", seed.PassPraise, seed, 1);
                WriteInitialVoiceWav($"{voiceDir}/{seed.Id}_fail.wav", seed.FailTease, seed, 2);

                for (int i = 0; i < seed.Phrases.Length; i++)
                {
                    WriteInitialVoiceWav($"{voiceDir}/{seed.Id}_phrase_{i + 1}.wav", seed.Phrases[i].Text, seed, 10 + i);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (TribeSeed seed in seeds)
            {
                ConfigurePanoramaTexture($"Assets/Art/Panoramas/Panorama_{seed.Id}.png");
                CreateOrUpdateTribeProfileAsset(seed);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[LoketNusantara] Opsi 1 Starter Pack generated for all 6 tribes.");
        }

        private static void ConfigurePanoramaTexture(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
        }

        private static void CreateOrUpdateTribeProfileAsset(TribeSeed seed)
        {
            string assetPath = $"Assets/Resources/Tribes/Tribe_{seed.Id}.asset";
            TribeProfile profile = AssetDatabase.LoadAssetAtPath<TribeProfile>(assetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<TribeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
            }

            profile.tribeId = seed.Id;
            profile.tribeDisplayName = seed.DisplayName;
            profile.regionName = seed.Region;
            profile.npcDisplayName = seed.NpcName;
            profile.npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/NPCs/NPC_{seed.Id}.prefab");
            profile.deskPropPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Props/{seed.PropPrefabName}.prefab");
            profile.panoramaTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Panoramas/Panorama_{seed.Id}.png");
            profile.entranceStingClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Stings/Sting_{seed.Id}.wav");

            string voiceDir = $"Assets/Audio/Voices/{seed.Id}";
            profile.greetingClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{voiceDir}/{seed.Id}_greeting.wav");
            profile.passPraiseClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{voiceDir}/{seed.Id}_pass.wav");
            profile.failTeaseClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{voiceDir}/{seed.Id}_fail.wav");

            profile.greetingSubtitle = seed.Greeting;
            profile.passSubtitle = seed.PassPraise;
            profile.failSubtitle = seed.FailTease;

            profile.challengePhrases = new List<PhraseEntry>(seed.Phrases.Length);
            for (int i = 0; i < seed.Phrases.Length; i++)
            {
                string clipPath = $"{voiceDir}/{seed.Id}_phrase_{i + 1}.wav";
                AudioClip refClip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                float[] raw = new float[refClip.samples];
                refClip.GetData(raw, 0);
                TrimResult trimmed = VoiceActivityTrimmer.TrimAndPad(raw, refClip.frequency);
                float[] clean = trimmed.IsValidSpeech ? trimmed.TrimmedSamples : raw;

                profile.challengePhrases.Add(new PhraseEntry
                {
                    phraseId = $"{seed.Id.ToLowerInvariant()}_{i + 1}",
                    targetPhrase = seed.Phrases[i].Text,
                    acceptedTranscriptAliases = seed.Phrases[i].Aliases,
                    referenceVoiceClip = refClip,
                    isHumanRecorded = false,
                    bakedProsody = ProsodyExtractor.Extract(clean, refClip.frequency).Contour
                });
            }

            EditorUtility.SetDirty(profile);
        }

        private static void GenerateRegionalPanoramaPng(string filePath, TribeSeed seed)
        {
            const int width = 640;
            const int height = 360;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1);
                Color sky = Color.Lerp(seed.SkyBottom, seed.SkyTop, Mathf.SmoothStep(0f, 1f, ny));

                for (int x = 0; x < width; x++)
                {
                    float nx = x / (float)(width - 1);
                    Color c = sky;

                    float farRidge = 0.42f + 0.12f * Mathf.Sin(nx * 5.2f + seed.BaseVoiceHz * 0.03f)
                                           + 0.05f * Mathf.Cos(nx * 13.0f);
                    if (ny < farRidge)
                    {
                        c = Color.Lerp(seed.AccentSilhouette, seed.SkyBottom, 0.42f);
                    }

                    float nearLand = ComputeLandmarkSilhouette(seed.Id, nx);
                    if (ny < nearLand)
                    {
                        c = seed.AccentSilhouette;
                    }

                    if (ny < 0.20f)
                    {
                        float wave = 0.5f + 0.5f * Mathf.Sin(ny * 140f + nx * 18f);
                        Color water = Color.Lerp(seed.AccentSilhouette * 0.85f, seed.SkyBottom, 0.35f + 0.15f * wave);
                        c = water;
                    }

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(filePath, png);
        }

        private static float ComputeLandmarkSilhouette(string tribeId, float nx)
        {
            switch (tribeId)
            {
                case "Batak":
                    return 0.25f + 0.14f * Mathf.Exp(-Mathf.Pow((nx - 0.5f) * 4.5f, 2f));
                case "Jawa":
                    float volcano = 0.24f + 0.24f * Mathf.Exp(-Mathf.Pow((nx - 0.72f) * 5.5f, 2f));
                    float candi = (Mathf.Abs(nx - 0.28f) < 0.04f) ? 0.44f - Mathf.Abs(nx - 0.28f) * 3.5f : 0.24f;
                    return Mathf.Max(volcano, candi);
                case "Sunda":
                    return 0.28f + 0.07f * Mathf.Sin(nx * 9f) + 0.04f * Mathf.Sin(nx * 22f);
                case "Minang":
                    if (nx > 0.32f && nx < 0.68f)
                    {
                        float dx = Mathf.Abs(nx - 0.5f) / 0.18f;
                        return 0.28f + 0.22f * dx * dx; // Horned Gonjong roof curve
                    }
                    return 0.25f;
                case "Papua":
                    float island1 = 0.20f + 0.18f * Mathf.Exp(-Mathf.Pow((nx - 0.30f) * 9f, 2f));
                    float island2 = 0.20f + 0.22f * Mathf.Exp(-Mathf.Pow((nx - 0.62f) * 8f, 2f));
                    return Mathf.Max(island1, island2);
                default: // Bali Candi Bentar split gate
                    bool leftGate = nx > 0.41f && nx < 0.47f;
                    bool rightGate = nx > 0.53f && nx < 0.59f;
                    if (leftGate || rightGate)
                    {
                        return 0.50f;
                    }
                    return 0.23f;
            }
        }

        private static float[] SynthesizeRegionalSting(float[] notesHz, string tribeId, int sampleRate)
        {
            const float totalDuration = 3.0f;
            int totalSamples = Mathf.RoundToInt(totalDuration * sampleRate);
            float[] output = new float[totalSamples];
            float noteSlot = 2.4f / Mathf.Max(1, notesHz.Length);

            for (int n = 0; n < notesHz.Length; n++)
            {
                int startIdx = Mathf.RoundToInt(n * noteSlot * sampleRate);
                int len = Mathf.Min(totalSamples - startIdx, Mathf.RoundToInt(0.75f * sampleRate));
                float f = notesHz[n];

                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Exp(-3.4f * t) * Mathf.Clamp01(t / 0.008f);
                    float sample;
                    if (tribeId == "Papua")
                    {
                        float drumFreq = Mathf.Lerp(f * 1.45f, f, Mathf.Clamp01(t * 14f));
                        sample = Mathf.Sin(2f * Mathf.PI * drumFreq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * drumFreq * t);
                    }
                    else if (tribeId == "Bali")
                    {
                        sample = 0.55f * Mathf.Sin(2f * Mathf.PI * f * t)
                               + 0.45f * Mathf.Sin(2f * Mathf.PI * (f + 4.5f) * t)
                               + 0.25f * Mathf.Sin(4f * Mathf.PI * f * t);
                    }
                    else if (tribeId == "Sunda")
                    {
                        float vibrato = 1f + 0.008f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);
                        sample = Mathf.Sin(2f * Mathf.PI * f * vibrato * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * f * vibrato * t);
                    }
                    else
                    {
                        sample = Mathf.Sin(2f * Mathf.PI * f * t)
                               + 0.35f * Mathf.Sin(4f * Mathf.PI * f * t)
                               + 0.15f * Mathf.Sin(6.02f * Mathf.PI * f * t);
                    }
                    output[startIdx + i] = Mathf.Clamp(output[startIdx + i] + sample * env * 0.28f, -0.95f, 0.95f);
                }
            }

            return output;
        }

        private static void WriteInitialVoiceWav(string wavPath, string text, TribeSeed seed, int variantSeed)
        {
            const int sr = 16000;
            string[] words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int syllableCount = Mathf.Clamp(words.Length * 2, 5, 18);
            float duration = Mathf.Clamp(0.20f * syllableCount + 0.25f, 1.35f, 3.4f);
            int totalSamples = Mathf.RoundToInt(duration * sr);
            float[] buffer = new float[totalSamples];

            float phase = 0f;
            float f1 = 520f + (variantSeed % 3) * 65f;
            float f2 = 1480f + (variantSeed % 4) * 110f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)Mathf.Max(1, totalSamples - 1);

                float contourSemi = ComputeRegionalPitchSemitoneOffset(seed.Id, u, seed.PitchExcursionSemitones, variantSeed);
                float f0 = seed.BaseVoiceHz * Mathf.Pow(2f, contourSemi / 12f);

                float sylPhase = u * syllableCount;
                float sylFrac = sylPhase - Mathf.Floor(sylPhase);
                float syllableEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(sylFrac));
                syllableEnv = Mathf.Pow(syllableEnv, 0.45f);
                float edgeFade = Mathf.Clamp01(t / 0.04f) * Mathf.Clamp01((duration - t) / 0.06f);

                phase += 2f * Mathf.PI * f0 / sr;
                float glottal = 0.60f * Mathf.Sin(phase)
                              + 0.25f * Mathf.Sin(2f * phase)
                              + 0.12f * Mathf.Sin(3f * phase);
                float formant = 0.18f * Mathf.Sin(2f * Mathf.PI * f1 * t) * (0.5f + 0.5f * Mathf.Sin(phase))
                              + 0.08f * Mathf.Sin(2f * Mathf.PI * f2 * t) * (0.5f + 0.5f * Mathf.Cos(phase));

                buffer[i] = Mathf.Clamp((glottal + formant) * syllableEnv * edgeFade * 0.42f, -0.95f, 0.95f);
            }

            ReferenceVoiceRecorderWindow.WriteWav16BitMono(wavPath, buffer, sr);
        }

        private static float ComputeRegionalPitchSemitoneOffset(string tribeId, float u, float amp, int seedOffset)
        {
            float jitter = 0.6f * Mathf.Sin(2f * Mathf.PI * (2.5f + (seedOffset % 3) * 0.4f) * u);
            switch (tribeId)
            {
                case "Batak":
                    return amp * (0.65f * Mathf.Sin(2f * Mathf.PI * 1.8f * u) + 0.45f * u) + jitter;
                case "Jawa":
                    return amp * (-0.35f * u + 0.55f * Mathf.Sin(Mathf.PI * u)) + jitter;
                case "Sunda":
                    return amp * (0.5f * Mathf.Sin(2f * Mathf.PI * 1.2f * u) + 0.6f * Mathf.Pow(u, 2f)) + jitter;
                case "Minang":
                    return amp * Mathf.Sin(2f * Mathf.PI * 2.2f * u) * (0.7f + 0.3f * u) + jitter;
                case "Papua":
                    return amp * (0.7f * Mathf.Cos(2f * Mathf.PI * 1.6f * u) + 0.3f * Mathf.Sin(4f * Mathf.PI * u)) + jitter;
                default: // Bali
                    return amp * (0.6f * Mathf.Sin(3f * Mathf.PI * u) + 0.25f * Mathf.Cos(5f * Mathf.PI * u)) + jitter;
            }
        }

        private static TribeSeed[] BuildTribeSeeds()
        {
            return new[]
            {
                new TribeSeed
                {
                    Id = "Batak",
                    DisplayName = "Batak",
                    Region = "Sumatera Utara",
                    NpcName = "Bang Tigor",
                    PropPrefabName = "Prop_Batak_KopiUlos",
                    SkyTop = new Color(0.16f, 0.36f, 0.62f),
                    SkyBottom = new Color(0.76f, 0.60f, 0.42f),
                    AccentSilhouette = new Color(0.24f, 0.14f, 0.14f),
                    BaseVoiceHz = 132f,
                    PitchExcursionSemitones = 4.8f,
                    StingNotesHz = new[] { 293.66f, 349.23f, 392.00f, 440.00f, 587.33f },
                    Greeting = "Horas lae! Coba sapa dulu kami macam orang Medan asli!",
                    PassPraise = "Nah mantap kali suaramu bah, silakan lanjut!",
                    FailTease = "Ah masih kurang tegas nadamu itu lae, ulangi sekali lagi!",
                    Phrases = new[]
                    {
                        new PhraseSeed("Horas bah, apa kabar kau hari ini?", "horas ba apa kabar kau hari ini"),
                        new PhraseSeed("Jangan kau lama-lama kali di situ, bah!", "jangan kau lama lama kali di situ ba"),
                        new PhraseSeed("Mantap kali kopi sanger buatan kedai ini!", "mantap kali kopi sanger buatan kedai ini"),
                        new PhraseSeed("Ayo duduk dulu kita lae, cerita-cerita sebentar!", "ayo duduk dulu kita lai cerita cerita sebentar"),
                        new PhraseSeed("Tenang saja kau di situ, biar aku yang urus!", "tenang saja kau di situ biar aku yang urus"),
                        new PhraseSeed("Cepat sikit langkahmu itu bah, sudah ditunggu orang!", "cepat sedikit langkahmu itu ba sudah ditunggu orang")
                    }
                },
                new TribeSeed
                {
                    Id = "Jawa",
                    DisplayName = "Jawa",
                    Region = "DI Yogyakarta",
                    NpcName = "Mas Bagas",
                    PropPrefabName = "Prop_Jawa_BlangkonWedang",
                    SkyTop = new Color(0.28f, 0.24f, 0.44f),
                    SkyBottom = new Color(0.88f, 0.62f, 0.34f),
                    AccentSilhouette = new Color(0.22f, 0.15f, 0.10f),
                    BaseVoiceHz = 122f,
                    PitchExcursionSemitones = 3.6f,
                    StingNotesHz = new[] { 261.63f, 293.66f, 349.23f, 392.00f, 440.00f },
                    Greeting = "Sugeng rawuh mas, monggo dicobi alus logat Jawane nggih.",
                    PassPraise = "Wah lha niki sampun medok tenan mas, matur nuwun!",
                    FailTease = "Waduh taksih kaku niku mas, alon-alon dicobi malih nggih.",
                    Phrases = new[]
                    {
                        new PhraseSeed("Monggo pinarak rumiyin mas, wedange taksih anget.", "mangga pinarak rumiyin mas wedange masih hangat"),
                        new PhraseSeed("Alon-alon mawon mas, sing penting slamet tekan tujuan.", "alon alon mawon mas yang penting selamat sampai tujuan"),
                        new PhraseSeed("Kula nuwun pak, badhe tanglet loket pendaftaran.", "kulo nuwun pak bade tanglet loket pendaftaran"),
                        new PhraseSeed("Matur nuwun sanget lho mas, sampun dibantu dinten niki.", "matur nuwun sanget lo mas sampun dibantu hari ini"),
                        new PhraseSeed("Ojo kesusu tho mas, santai wae karo ngombe teh.", "ojo kesusu to mas santai wae karo ngombe teh"),
                        new PhraseSeed("Wah apik tenan pemandangane yen esuk-esuk ngene iki.", "wah apik tenan pemandangane yen esuk esuk ngene iki")
                    }
                },
                new TribeSeed
                {
                    Id = "Sunda",
                    DisplayName = "Sunda",
                    Region = "Jawa Barat",
                    NpcName = "Kang Asep",
                    PropPrefabName = "Prop_Sunda_Angklung",
                    SkyTop = new Color(0.20f, 0.48f, 0.50f),
                    SkyBottom = new Color(0.78f, 0.86f, 0.68f),
                    AccentSilhouette = new Color(0.14f, 0.26f, 0.18f),
                    BaseVoiceHz = 142f,
                    PitchExcursionSemitones = 4.4f,
                    StingNotesHz = new[] { 329.63f, 349.23f, 440.00f, 493.88f, 523.25f },
                    Greeting = "Sampurasun akang, sok cobian heula cengkok Sundana atuh!",
                    PassPraise = "Tah kitu atuh kang, raoseun pisan kadangu logatna!",
                    FailTease = "Euleuh masih datar keneh kang, sok diayun deui sakedik!",
                    Phrases = new[]
                    {
                        new PhraseSeed("Punten kang, dupi loket pelayanan teh palih mana atuh?", "punten kang dupi loket pelayanan teh palih mana atu"),
                        new PhraseSeed("Mangga calik heula atuh, ulah buru-buru mulih.", "mangga calik heula atu ulah buru buru mulih"),
                        new PhraseSeed("Kumaha damang kang, meni lami teu tepang di Bandung!", "kumaha damang kang meni lami teu tepang di bandung"),
                        new PhraseSeed("Hatur nuhun pisan nya kang, mugia sehat salamina.", "hatur nuhun pisan ya kang mugia sehat salamina"),
                        new PhraseSeed(" Aduh meni tiris pisan hawa isuk-isuk di Priangan teh.", "aduh meni tiris pisan hawa isuk isuk di priangan teh"),
                        new PhraseSeed("Hayu atuh urang ngopi heula bari ngadengekeun suling.", "hayu atu urang ngopi heula bari ngadengekeun suling")
                    }
                },
                new TribeSeed
                {
                    Id = "Minang",
                    DisplayName = "Minang",
                    Region = "Sumatera Barat",
                    NpcName = "Uni Ranti",
                    PropPrefabName = "Prop_Minang_MiniGadang",
                    SkyTop = new Color(0.38f, 0.18f, 0.22f),
                    SkyBottom = new Color(0.90f, 0.68f, 0.32f),
                    AccentSilhouette = new Color(0.26f, 0.12f, 0.09f),
                    BaseVoiceHz = 205f,
                    PitchExcursionSemitones = 5.0f,
                    StingNotesHz = new[] { 392.00f, 440.00f, 523.25f, 587.33f, 659.25f },
                    Greeting = "Assalamualaikum sanak, cubo tirukan logat awak dari Ranah Minang ko!",
                    PassPraise = "Ondeh rancak bana suaro sanak, lah cocok jadi urang awak!",
                    FailTease = "Alun pas lai cengkoknyo sanak, cubo ulang sakali lai yo!",
                    Phrases = new[]
                    {
                        new PhraseSeed("Ondeh rancak bana pemandangan Ngarai Sianok pagi ko!", "onde rancak bana pemandangan ngarai sianok pagi ko"),
                        new PhraseSeed("Kama tujuan sanak hari ko, singgahlah makan siang dulu!", "kama tujuan sanak hari ko singgahlah makan siang dulu"),
                        new PhraseSeed("Jan lupo mambao rendang jo karupuak sanjai untuak di jalan.", "jangan lupo mambao rendang jo karupuak sanjai untuak di jalan"),
                        new PhraseSeed("Sabar lah saketek uda, sabanta lai giliran awak dipanggia.", "sabar lah saketek uda sabanta lai giliran awak dipanggil"),
                        new PhraseSeed("Lamak bana teh talua angek di kedai simpang tu mah!", "lamak bana teh talua hangat di kedai simpang tu ma"),
                        new PhraseSeed("Tarimo kasih banyak yo sanak, hati-hati di rantau urang.", "tarimo kasih banyak yo sanak hati hati di rantau orang")
                    }
                },
                new TribeSeed
                {
                    Id = "Papua",
                    DisplayName = "Papua",
                    Region = "Papua",
                    NpcName = "Pace Yohan",
                    PropPrefabName = "Prop_Papua_Tifa",
                    SkyTop = new Color(0.12f, 0.44f, 0.68f),
                    SkyBottom = new Color(0.42f, 0.82f, 0.78f),
                    AccentSilhouette = new Color(0.12f, 0.22f, 0.20f),
                    BaseVoiceHz = 136f,
                    PitchExcursionSemitones = 4.6f,
                    StingNotesHz = new[] { 110.00f, 110.00f, 146.83f, 110.00f, 164.81f },
                    Greeting = "Selamat pagi kawan! Mari ko coba bicara macam kitorang punya logat dulu!",
                    PassPraise = "Mantap sekali pace, ko punya logat sudah pas betul itu!",
                    FailTease = "Aduh kawan masih kurang semangat sedikit, ayo ko coba ulang!",
                    Phrases = new[]
                    {
                        new PhraseSeed("Selamat pagi pace, kitorang semua sehat-sehat saja di sini!", "selamat pagi pase kitorang semua sehat sehat saja di sini"),
                        new PhraseSeed("Mari kawan ko duduk dulu, kita minum kopi sama-sama!", "mari kawan kau duduk dulu kita minum kopi sama sama"),
                        new PhraseSeed("Laut Raja Ampat itu cantik sekali, bikin hati senang terus!", "laut raja ampat itu cantik sekali bikin hati senang terus"),
                        new PhraseSeed("Ko jangan ragu-ragu begitu kawan, langsung bicara saja!", "kau jangan ragu ragu begitu kawan langsung bicara saja"),
                        new PhraseSeed("Terima kasih banyak kaka, pelayanan di loket ini mantap betul!", "terima kasih banyak kakak pelayanan di loket ini mantap betul"),
                        new PhraseSeed("Ayo kita jalan pelan-pelan saja supaya semua urusan lancar!", "ayo kita jalan pelan pelan saja supaya semua urusan lancar")
                    }
                },
                new TribeSeed
                {
                    Id = "Bali",
                    DisplayName = "Bali",
                    Region = "Bali",
                    NpcName = "Bli Made",
                    PropPrefabName = "Prop_Bali_UkiranCanang",
                    SkyTop = new Color(0.24f, 0.22f, 0.52f),
                    SkyBottom = new Color(0.92f, 0.54f, 0.36f),
                    AccentSilhouette = new Color(0.18f, 0.12f, 0.16f),
                    BaseVoiceHz = 138f,
                    PitchExcursionSemitones = 4.5f,
                    StingNotesHz = new[] { 293.66f, 329.63f, 392.00f, 440.00f, 493.88f },
                    Greeting = "Om Swastiastu semeton, mari dicoba dulu logat Bali dari Bli Made!",
                    PassPraise = "Wih luung gati suarane semeton, mirip sekali sama orang Bali!",
                    FailTease = "Beh masih kurang cengkok Baline bli, ayo dicoba sekali lagi!",
                    Phrases = new[]
                    {
                        new PhraseSeed("Om Swastiastu bli, kenken kabare hari ini di Denpasar?", "om swastiastu beli kenken kabare hari ini di denpasar"),
                        new PhraseSeed("Mai singgah malu semeton, cicipi kopi hangat di bale bengong.", "mari singgah malu semeton cicipi kopi hangat di bale bengong"),
                        new PhraseSeed("Suksma banget nggih bli, sudah sabar membantu di loket ini.", "suksma banget ngih beli sudah sabar membantu di loket ini"),
                        new PhraseSeed("Bagus gati angina di pinggir danau pagi-pagi begini bli.", "bagus gati angine di pinggir danau pagi pagi begini beli"),
                        new PhraseSeed("De jejeh keto semeton, santai saja pasti selesai urusane.", "de jejeh keto semeton santai saja pasti selesai urusannya"),
                        new PhraseSeed("Jalan pelan-pelan saja bli, ramai sekali orang lewat hari ini.", "jalan pelan pelan saja beli ramai sekali orang lewat hari ini")
                    }
                }
            };
        }
    }
}
