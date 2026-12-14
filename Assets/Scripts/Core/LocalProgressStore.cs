using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LoketNusantara.Core
{
    [Serializable]
    public class TribeBestRecord
    {
        public string tribeId;
        public int bestScore;
        public int passCount;
    }

    [Serializable]
    public class PlayerProgressData
    {
        public bool hasCompletedOnboarding;
        public int totalShiftsCompleted;
        public float highestShiftAverage;
        public int endlessSessionsCompleted;
        public int endlessBestGuestsServed;
        public int endlessBestStreak;
        public float endlessBestAverage;
        public List<TribeBestRecord> tribeRecords = new List<TribeBestRecord>();
    }

    public static class LocalProgressStore
    {
        public static string DefaultFilePath =>
            Path.Combine(Application.persistentDataPath, "loket_progress.json");

        public static PlayerProgressData Load(string filePath = null)
        {
            string targetPath = string.IsNullOrWhiteSpace(filePath) ? DefaultFilePath : filePath;
            try
            {
                if (!File.Exists(targetPath))
                {
                    return new PlayerProgressData();
                }

                string json = File.ReadAllText(targetPath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new PlayerProgressData();
                }

                PlayerProgressData parsed = JsonUtility.FromJson<PlayerProgressData>(json);
                if (parsed == null)
                {
                    return new PlayerProgressData();
                }
                if (parsed.tribeRecords == null)
                {
                    parsed.tribeRecords = new List<TribeBestRecord>();
                }
                return parsed;
            }
            catch (Exception)
            {
                return new PlayerProgressData();
            }
        }

        public static void Save(string filePath, PlayerProgressData data)
        {
            if (data == null)
            {
                return;
            }

            string targetPath = string.IsNullOrWhiteSpace(filePath) ? DefaultFilePath : filePath;
            try
            {
                string dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(targetPath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalProgressStore] Failed saving progress to '{targetPath}': {ex.Message}");
            }
        }

        public static List<string> RecordShiftReport(PlayerProgressData data, ShiftReport report)
        {
            var newRecordTribes = new List<string>();
            if (data == null)
            {
                return newRecordTribes;
            }
            if (data.tribeRecords == null)
            {
                data.tribeRecords = new List<TribeBestRecord>();
            }

            if (!report.IsFired)
            {
                data.totalShiftsCompleted++;
                if (report.AverageScore > data.highestShiftAverage)
                {
                    data.highestShiftAverage = report.AverageScore;
                }
            }

            if (report.GuestEntries == null)
            {
                return newRecordTribes;
            }

            for (int i = 0; i < report.GuestEntries.Count; i++)
            {
                GuestShiftEntry entry = report.GuestEntries[i];
                if (!entry.Passed || string.IsNullOrWhiteSpace(entry.TribeId))
                {
                    continue;
                }

                TribeBestRecord rec = FindOrCreateRecord(data, entry.TribeId);
                rec.passCount++;
                if (entry.Score > rec.bestScore)
                {
                    rec.bestScore = entry.Score;
                    if (!ContainsIgnoreCase(newRecordTribes, entry.TribeId))
                    {
                        newRecordTribes.Add(entry.TribeId);
                    }
                }
            }

            return newRecordTribes;
        }

        public static bool RecordEndlessSession(
            PlayerProgressData data,
            int guestsServed,
            int bestStreak,
            float averageScore)
        {
            if (data == null)
            {
                return false;
            }

            bool isNewRecord = data.endlessSessionsCompleted == 0;
            data.endlessSessionsCompleted++;

            int safeGuests = Mathf.Max(0, guestsServed);
            int safeStreak = Mathf.Max(0, bestStreak);
            float safeAvg = Mathf.Clamp(averageScore, 0f, 100f);

            if (safeGuests > data.endlessBestGuestsServed)
            {
                data.endlessBestGuestsServed = safeGuests;
                isNewRecord = true;
            }
            if (safeStreak > data.endlessBestStreak)
            {
                data.endlessBestStreak = safeStreak;
                isNewRecord = true;
            }
            if (safeAvg > data.endlessBestAverage)
            {
                data.endlessBestAverage = safeAvg;
                isNewRecord = true;
            }

            return isNewRecord;
        }

        public static string FormatEndlessRecordSummary(PlayerProgressData data)
        {
            if (data == null || data.endlessSessionsCompleted <= 0)
            {
                return "Rekor Lembur: Belum ada rekor. Selesaikan 1 sesi lembur untuk mencatat rekor.";
            }

            return $"Rekor Lembur: {data.endlessBestGuestsServed} Tamu  |  Streak Terbaik: x{data.endlessBestStreak}  |  Rata-rata: {data.endlessBestAverage:F1}%";
        }

        public static int GetBestScore(PlayerProgressData data, string tribeId)
        {
            if (data == null || data.tribeRecords == null || string.IsNullOrWhiteSpace(tribeId))
            {
                return 0;
            }

            for (int i = 0; i < data.tribeRecords.Count; i++)
            {
                if (string.Equals(data.tribeRecords[i].tribeId, tribeId, StringComparison.OrdinalIgnoreCase))
                {
                    return data.tribeRecords[i].bestScore;
                }
            }
            return 0;
        }

        public static int GetPassCount(PlayerProgressData data, string tribeId)
        {
            if (data == null || data.tribeRecords == null || string.IsNullOrWhiteSpace(tribeId))
            {
                return 0;
            }

            for (int i = 0; i < data.tribeRecords.Count; i++)
            {
                if (string.Equals(data.tribeRecords[i].tribeId, tribeId, StringComparison.OrdinalIgnoreCase))
                {
                    return data.tribeRecords[i].passCount;
                }
            }
            return 0;
        }

        private static TribeBestRecord FindOrCreateRecord(PlayerProgressData data, string tribeId)
        {
            for (int i = 0; i < data.tribeRecords.Count; i++)
            {
                if (string.Equals(data.tribeRecords[i].tribeId, tribeId, StringComparison.OrdinalIgnoreCase))
                {
                    return data.tribeRecords[i];
                }
            }

            var created = new TribeBestRecord
            {
                tribeId = tribeId,
                bestScore = 0,
                passCount = 0
            };
            data.tribeRecords.Add(created);
            return created;
        }

        private static bool ContainsIgnoreCase(List<string> list, string target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
