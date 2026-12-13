using LoketNusantara.Voice;
using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public enum OnboardingStage
    {
        Inactive,
        StoryCard1,
        StoryCard2,
        StoryCard3,
        MicCheck
    }

    public sealed class StoryOnboardingController
    {
        public OnboardingStage CurrentStage { get; private set; } = OnboardingStage.Inactive;
        public bool IsMicCheckPassed { get; private set; }
        public string MicCheckStatusText { get; private set; } =
            "Tahan [V] atau klik tombol kuningan di bawah, lalu ucapkan apa saja seperti 'Halo Loket!'";

        public bool IsActive => CurrentStage != OnboardingStage.Inactive;

        public string CurrentStepLabel
        {
            get
            {
                switch (CurrentStage)
                {
                    case OnboardingStage.StoryCard1:
                        return "SURAT TUGAS HARI PERTAMA (1/3)";
                    case OnboardingStage.StoryCard2:
                        return "ATURAN WAJIB PAK KEPALA BALAI (2/3)";
                    case OnboardingStage.StoryCard3:
                        return "CARA KERJA LOKET 01 (3/3)";
                    case OnboardingStage.MicCheck:
                        return "UJI MIKROFON LOKET 01";
                    default:
                        return string.Empty;
                }
            }
        }

        public string CurrentTitle
        {
            get
            {
                switch (CurrentStage)
                {
                    case OnboardingStage.StoryCard1:
                        return "Selamat Datang di Balai Pelayanan Lintas Nusantara";
                    case OnboardingStage.StoryCard2:
                        return "Sapa Tamu dengan Logat Kampung Halamannya";
                    case OnboardingStage.StoryCard3:
                        return "Target Tugas: Sahkan 6 Berkas Sebelum SP 3";
                    case OnboardingStage.MicCheck:
                        return "Pastikan Suaramu Terdengar Jelas Sebelum Loket Dibuka";
                    default:
                        return string.Empty;
                }
            }
        }

        public string CurrentBody
        {
            get
            {
                switch (CurrentStage)
                {
                    case OnboardingStage.StoryCard1:
                        return "Hari pertama kamu bertugas di Loket 01, Balai Pelayanan Lintas Nusantara. Warga dari berbagai penjuru Indonesia datang ke mejamu untuk mengurus cap Surat Jalan Lintas Daerah.";
                    case OnboardingStage.StoryCard2:
                        return "Pak Kepala Balai hanya punya satu syarat mutlak: setiap tamu wajib disapa memakai logat kampung halamannya agar merasa dihargai. Kalau cengkokmu kaku atau kata meleset tiga kali pada satu tamu, kamu kena 1 Surat Peringatan (SP). Kena SP 3, kamu langsung dipecat!";
                    case OnboardingStage.StoryCard3:
                        return "Dengarkan contoh suara tamu dengan tombol [Spasi], lalu tahan tombol [V] untuk menirukan logatnya. Sahkan berkas 6 tamu acak dalam satu shift untuk diangkat menjadi Pegawai Tetap Nusantara!";
                    case OnboardingStage.MicCheck:
                        return MicCheckStatusText;
                    default:
                        return string.Empty;
                }
            }
        }

        public void BeginOnboarding()
        {
            CurrentStage = OnboardingStage.StoryCard1;
            IsMicCheckPassed = false;
            MicCheckStatusText = "Tahan [V] atau klik tombol kuningan di bawah, lalu ucapkan apa saja seperti 'Halo Loket!'";
        }

        public void BeginMicCheckOnly()
        {
            CurrentStage = OnboardingStage.MicCheck;
            IsMicCheckPassed = false;
            MicCheckStatusText = "Tahan [V] atau klik tombol kuningan di bawah, lalu ucapkan apa saja seperti 'Halo Loket!'";
        }

        public void NextCard()
        {
            switch (CurrentStage)
            {
                case OnboardingStage.StoryCard1:
                    CurrentStage = OnboardingStage.StoryCard2;
                    break;
                case OnboardingStage.StoryCard2:
                    CurrentStage = OnboardingStage.StoryCard3;
                    break;
                case OnboardingStage.StoryCard3:
                    CurrentStage = OnboardingStage.MicCheck;
                    break;
                case OnboardingStage.MicCheck:
                    CurrentStage = OnboardingStage.Inactive;
                    break;
            }
        }

        public void SkipOnboarding()
        {
            CurrentStage = OnboardingStage.Inactive;
        }

        public void SetMicAvailabilityStatus(bool hasMic, string deviceName, string errorDetail = null)
        {
            if (!hasMic)
            {
                IsMicCheckPassed = false;
                MicCheckStatusText = string.IsNullOrWhiteSpace(errorDetail)
                    ? "Mikrofon tidak terdeteksi. Hubungkan mikrofon PC lalu tekan Periksa Ulang Mic."
                    : errorDetail;
                return;
            }

            if (!IsMicCheckPassed)
            {
                string label = string.IsNullOrWhiteSpace(deviceName) ? "Mikrofon PC" : deviceName;
                MicCheckStatusText = $"Mikrofon terdeteksi ({label}). Tahan [V] atau klik tombol uji suara sambil bicara sekitar 1 detik.";
            }
        }

        public bool EvaluateMicCheckSample(float[] pcm16k)
        {
            TrimResult trim = VoiceActivityTrimmer.TrimAndPad(
                pcm16k,
                sampleRate: 16000,
                rmsSilenceThreshold: 0.015f,
                minSpeechSeconds: 0.25f);

            if (trim.IsValidSpeech && trim.PeakRms >= 0.018f)
            {
                IsMicCheckPassed = true;
                MicCheckStatusText = "Mikrofon Siap! Suaramu terdengar jelas. Tekan 'Buka Loket 01 Sekarang' untuk mulai bertugas.";
                return true;
            }

            MicCheckStatusText = "Suara belum terdengar jelas. Dekatkan mikrofon lalu tahan [V] sambil bicara sekitar 1 detik.";
            return false;
        }
    }
}
