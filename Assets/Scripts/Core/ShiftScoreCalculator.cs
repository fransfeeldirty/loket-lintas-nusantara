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

    public readonly struct ShiftReport
    {
        public float AverageScore { get; }
        public int SpCount { get; }
        public bool IsFired { get; }
        public ShiftRank Rank { get; }
        public string RankTitle { get; }
        public string BestTribeName { get; }
        public string StiffestTribeName { get; }

        public ShiftReport(
            float averageScore,
            int spCount,
            bool isFired,
            ShiftRank rank,
            string rankTitle,
            string bestTribeName,
            string stiffestTribeName)
        {
            AverageScore = averageScore;
            SpCount = spCount;
            IsFired = isFired;
            Rank = rank;
            RankTitle = rankTitle;
            BestTribeName = bestTribeName;
            StiffestTribeName = stiffestTribeName;
        }
    }

    public sealed class ShiftScoreCalculator
    {
        public const int MaxPatiencePerGuest = 3;
        public const int MaxSpBeforeFired = 3;

        private readonly int _guestsPerShift;
        private readonly List<(string TribeName, int Score)> _guestResults = new List<(string, int)>();

        public int CurrentGuestPatience { get; private set; } = MaxPatiencePerGuest;
        public int SpCount { get; private set; }
        public int CompletedGuestCount => _guestResults.Count;
        public bool IsFired => SpCount >= MaxSpBeforeFired;
        public bool IsShiftOver => IsFired || _guestResults.Count >= _guestsPerShift;

        public ShiftScoreCalculator(int guestsPerShift = 6)
        {
            if (guestsPerShift <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(guestsPerShift));
            }
            _guestsPerShift = guestsPerShift;
        }

        public AttemptOutcome RecordAttempt(string tribeDisplayName, int score, int passThreshold = 65)
        {
            if (IsShiftOver)
            {
                throw new InvalidOperationException("Cannot record attempt after shift has ended.");
            }

            string name = string.IsNullOrWhiteSpace(tribeDisplayName) ? "Suku" : tribeDisplayName;
            int clamped = Mathf.Clamp(score, 0, 100);

            if (clamped >= passThreshold)
            {
                _guestResults.Add((name, clamped));
                CurrentGuestPatience = MaxPatiencePerGuest;
                return AttemptOutcome.GuestPassed;
            }

            CurrentGuestPatience--;
            if (CurrentGuestPatience <= 0)
            {
                SpCount++;
                _guestResults.Add((name, 0));
                CurrentGuestPatience = MaxPatiencePerGuest;
                return AttemptOutcome.GuestWalkedOutSpIssued;
            }

            return AttemptOutcome.RetryAllowed;
        }

        public ShiftReport BuildReport()
        {
            if (_guestResults.Count == 0)
            {
                return new ShiftReport(0f, SpCount, IsFired, ShiftRank.C, GetRankTitle(ShiftRank.C), "-", "-");
            }

            float sum = 0f;
            string bestTribe = _guestResults[0].TribeName;
            int bestScore = _guestResults[0].Score;
            string stiffestTribe = _guestResults[0].TribeName;
            int stiffestScore = _guestResults[0].Score;

            for (int i = 0; i < _guestResults.Count; i++)
            {
                var entry = _guestResults[i];
                sum += entry.Score;
                if (entry.Score > bestScore)
                {
                    bestScore = entry.Score;
                    bestTribe = entry.TribeName;
                }
                if (entry.Score < stiffestScore)
                {
                    stiffestScore = entry.Score;
                    stiffestTribe = entry.TribeName;
                }
            }

            int divisor = IsFired ? _guestResults.Count : _guestsPerShift;
            float avg = sum / Mathf.Max(1, divisor);
            ShiftRank rank = EvaluateRank(avg, SpCount);

            return new ShiftReport(avg, SpCount, IsFired, rank, GetRankTitle(rank), bestTribe, stiffestTribe);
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
    }
}
