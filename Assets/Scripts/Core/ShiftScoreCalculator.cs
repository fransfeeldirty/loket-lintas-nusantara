using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoketNusantara.Core
{
    public enum AttemptOutcome
    {
        RetryAllowed,
        GuestPassed,
        GuestWalkedOutSpIssued
    }

    public enum ShiftRank
    {
        S,
        A,
        B,
        C
    }

    public readonly struct GuestShiftEntry
    {
        public string TribeId { get; }
        public string TribeDisplayName { get; }
        public int Score { get; }
        public bool Passed { get; }

        public GuestShiftEntry(string tribeId, string tribeDisplayName, int score, bool passed)
        {
            TribeId = tribeId ?? string.Empty;
            TribeDisplayName = tribeDisplayName ?? string.Empty;
            Score = score;
            Passed = passed;
        }
    }

    public readonly struct ShiftReport
    {
        public float AverageScore { get; }
        public int SpCount { get; }
        public bool IsFired { get; }
        public ShiftRank Rank { get; }
        public string RankTitle { get; }
        public string SkHeadline { get; }
        public string EpilogueNarrative { get; }
        public string BestTribeName { get; }
        public string StiffestTribeName { get; }
        public IReadOnlyList<GuestShiftEntry> GuestEntries { get; }

        public ShiftReport(
            float averageScore,
            int spCount,
            bool isFired,
            ShiftRank rank,
            string rankTitle,
            string skHeadline,
            string epilogueNarrative,
            string bestTribeName,
            string stiffestTribeName,
            IReadOnlyList<GuestShiftEntry> guestEntries)
        {
            AverageScore = averageScore;
            SpCount = spCount;
            IsFired = isFired;
            Rank = rank;
            RankTitle = rankTitle;
            SkHeadline = skHeadline;
            EpilogueNarrative = epilogueNarrative;
            BestTribeName = bestTribeName;
            StiffestTribeName = stiffestTribeName;
            GuestEntries = guestEntries ?? Array.Empty<GuestShiftEntry>();
        }
    }

    public sealed class ShiftScoreCalculator
    {
        public const int MaxPatiencePerGuest = 3;
        public const int MaxSpBeforeFired = 3;

        private readonly int _guestsPerShift;
        private readonly bool _isEndlessMode;
        private readonly List<GuestShiftEntry> _guestResults = new List<GuestShiftEntry>();

        public int CurrentGuestPatience { get; private set; } = MaxPatiencePerGuest;
        public int SpCount { get; private set; }
        public int CompletedGuestCount => _guestResults.Count;
        public int PassedGuestCount { get; private set; }
        public int CurrentStreak { get; private set; }
        public int BestStreak { get; private set; }
        public bool IsEndlessMode => _isEndlessMode;
        public bool IsFired => SpCount >= MaxSpBeforeFired;
        public bool IsShiftOver => IsFired || (!_isEndlessMode && _guestResults.Count >= _guestsPerShift);

        public ShiftScoreCalculator(int guestsPerShift = 6, bool isEndlessMode = false)
        {
            if (guestsPerShift <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(guestsPerShift));
            }
            _guestsPerShift = guestsPerShift;
            _isEndlessMode = isEndlessMode;
        }

        public AttemptOutcome RecordAttempt(string tribeDisplayName, int score, int passThreshold = 65)
        {
            return RecordAttempt(tribeDisplayName, tribeDisplayName, score, passThreshold);
        }

        public AttemptOutcome RecordAttempt(string tribeId, string tribeDisplayName, int score, int passThreshold = 65)
        {
            if (IsShiftOver)
            {
                throw new InvalidOperationException("Cannot record attempt after shift has ended.");
            }

            string displayName = string.IsNullOrWhiteSpace(tribeDisplayName) ? "Suku" : tribeDisplayName;
            string safeId = string.IsNullOrWhiteSpace(tribeId) ? displayName : tribeId;
            int clamped = Mathf.Clamp(score, 0, 100);

            if (clamped >= passThreshold)
            {
                _guestResults.Add(new GuestShiftEntry(safeId, displayName, clamped, passed: true));
                PassedGuestCount++;
                CurrentStreak++;
                if (CurrentStreak > BestStreak)
                {
                    BestStreak = CurrentStreak;
                }
                CurrentGuestPatience = MaxPatiencePerGuest;
                return AttemptOutcome.GuestPassed;
            }

            CurrentGuestPatience--;
            if (CurrentGuestPatience <= 0)
            {
                SpCount++;
                CurrentStreak = 0;
                _guestResults.Add(new GuestShiftEntry(safeId, displayName, 0, passed: false));
                CurrentGuestPatience = MaxPatiencePerGuest;
                return AttemptOutcome.GuestWalkedOutSpIssued;
            }

            return AttemptOutcome.RetryAllowed;
        }

        public ShiftReport BuildReport()
        {
            if (_guestResults.Count == 0)
            {
                return new ShiftReport(
                    0f,
                    SpCount,
                    IsFired,
                    ShiftRank.C,
                    GetRankTitle(ShiftRank.C),
                    GetSkHeadline(ShiftRank.C, IsFired),
                    GetEpilogueNarrative(ShiftRank.C, IsFired),
                    "-",
                    "-",
                    Array.Empty<GuestShiftEntry>());
            }

            float sum = 0f;
            string bestTribe = _guestResults[0].TribeDisplayName;
            int bestScore = _guestResults[0].Score;
            string stiffestTribe = _guestResults[0].TribeDisplayName;
            int stiffestScore = _guestResults[0].Score;

            for (int i = 0; i < _guestResults.Count; i++)
            {
                GuestShiftEntry entry = _guestResults[i];
                sum += entry.Score;
                if (entry.Score > bestScore)
                {
                    bestScore = entry.Score;
                    bestTribe = entry.TribeDisplayName;
                }
                if (entry.Score < stiffestScore)
                {
                    stiffestScore = entry.Score;
                    stiffestTribe = entry.TribeDisplayName;
                }
            }

            int divisor = (IsFired || _isEndlessMode) ? _guestResults.Count : _guestsPerShift;
            float avg = sum / Mathf.Max(1, divisor);
            ShiftRank rank = EvaluateRank(avg, SpCount);

            string headline = _isEndlessMode
                ? "LAPORAN MODE LEMBUR (SP 3)"
                : GetSkHeadline(rank, IsFired);
            string narrative = _isEndlessMode
                ? $"Pak Kepala Balai mencatat ketahananmu di Mode Lembur: {PassedGuestCount} tamu berhasil disahkan dengan streak tertinggi x{BestStreak}!"
                : GetEpilogueNarrative(rank, IsFired);

            return new ShiftReport(
                avg,
                SpCount,
                IsFired,
                rank,
                GetRankTitle(rank),
                headline,
                narrative,
                bestTribe,
                stiffestTribe,
                _guestResults.AsReadOnly());
        }

        public static ShiftRank EvaluateRank(float averageScore, int spCount)
        {
            if (averageScore >= 85f && spCount == 0)
            {
                return ShiftRank.S;
            }
            if (averageScore >= 75f)
            {
                return ShiftRank.A;
            }
            if (averageScore >= 65f)
            {
                return ShiftRank.B;
            }
            return ShiftRank.C;
        }

        public static string GetRankTitle(ShiftRank rank)
        {
            switch (rank)
            {
                case ShiftRank.S:
                    return "Duta Lidah Nusantara (Pangkat S)";
                case ShiftRank.A:
                    return "Pegawai Teladan Lintas Daerah (Pangkat A)";
                case ShiftRank.B:
                    return "Petugas Loket Lulus Percobaan (Pangkat B)";
                default:
                    return "Perantau Magang Tersesat (Pangkat C)";
            }
        }

        public static string GetSkHeadline(ShiftRank rank, bool isFired)
        {
            if (isFired)
            {
                return "SURAT PEMECATAN RESMI (SP 3)";
            }

            switch (rank)
            {
                case ShiftRank.S:
                    return "SK PENGANGKATAN KHUSUS: DUTA LIDAH NUSANTARA";
                case ShiftRank.A:
                    return "SK PENGANGKATAN: PEGAWAI TELADAN LINTAS DAERAH";
                case ShiftRank.B:
                    return "SK KELULUSAN PERCOBAAN: PEGAWAI TETAP LOKET 01";
                default:
                    return "SK LULUS BERSYARAT: PERANTAU MAGANG";
            }
        }

        public static string GetEpilogueNarrative(ShiftRank rank, bool isFired)
        {
            if (isFired)
            {
                return "Pak Kepala Balai menggeleng pelan: tiga tamu pulang sambil garuk kepala mendengar logatmu. Silakan berlatih dulu di Buku Panduan Logat sebelum melamar lagi!";
            }

            switch (rank)
            {
                case ShiftRank.S:
                    return "Pak Kepala Balai berdiri bertepuk tangan: warga dari Sabang sampai Merauke mengira kamu tetangga sekampung mereka. Meja Loket 01 resmi jadi milikmu!";
                case ShiftRank.A:
                    return "Pak Kepala Balai tersenyum bangga: cengkokmu luwes dan hampir semua tamu pulang dengan wajah sumringah.";
                case ShiftRank.B:
                    return "Pak Kepala Balai menandatangani berkasmu: beberapa aksen masih sedikit kaku, tapi kamu resmi lolos masa percobaan!";
                default:
                    return "Pak Kepala Balai memberi kesempatan terakhir: berkas shift selesai, namun cobalah dengar contoh logat di Buku Panduan Logat agar skormu naik.";
            }
        }
    }
}
