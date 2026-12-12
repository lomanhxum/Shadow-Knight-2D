using UnityEngine;

namespace ActionAdventure2D.Core
{
    public static class LevelScoreCalculator
    {
        public static int CalculateScore(float timeSeconds, int remainingHpPercent, int coinsCollected)
        {
            int hpBonus = Mathf.Clamp(remainingHpPercent, 0, 100) * 10;
            int coinBonus = Mathf.Max(0, coinsCollected) * 5;
            int timeBonus = Mathf.RoundToInt(Mathf.Max(0f, 120f - timeSeconds) * 8f);
            return 1000 + hpBonus + coinBonus + timeBonus;
        }

        public static int CalculateStars(float timeSeconds, int remainingHpPercent)
        {
            if (remainingHpPercent >= 70 && timeSeconds <= 75f)
            {
                return 3;
            }

            if (remainingHpPercent >= 50 || timeSeconds <= 90f)
            {
                return 2;
            }

            return 1;
        }

        /// <summary>
        /// Luat Run Integrity & Tie-Breaker:
        /// Uu tien BestScore cao hon; neu bang diem thi xet BestTimeSeconds nho hon (nhanh hon).
        /// Cap (BestScore, BestTimeSeconds, Stars) luon thuoc ve cung 1 luot choi tot nhat.
        /// </summary>
        public static bool IsBetterRun(LevelRecordData existing, int newScore, float newTimeSeconds)
        {
            if (existing == null || !existing.isCleared)
            {
                return true;
            }

            return newScore > existing.bestScore
                || (newScore == existing.bestScore && newTimeSeconds < existing.bestTimeSeconds);
        }
    }
}
