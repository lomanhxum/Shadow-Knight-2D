using System;
using System.Collections.Generic;

namespace ActionAdventure2D.Core
{
    public enum UpgradeType
    {
        MaxHealth,
        AttackPower,
        SkillCooldown
    }

    [Serializable]
    public class LevelRecordData
    {
        public int levelNumber;
        public int bestScore;
        public float bestTimeSeconds;
        public int stars;
        public bool isCleared;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int coins;
        public int hpLevel = 1;
        public int attackLevel = 1;
        public int skillLevel = 1;
        public int unlockedLevel = 1;
        public List<LevelRecordData> levelRecords = new List<LevelRecordData>();

        public static PlayerSaveData CreateDefault()
        {
            PlayerSaveData data = new PlayerSaveData
            {
                coins = 0,
                hpLevel = 1,
                attackLevel = 1,
                skillLevel = 1,
                unlockedLevel = 1,
                levelRecords = new List<LevelRecordData>()
            };

            data.EnsureLevelRecords();
            return data;
        }

        public void EnsureLevelRecords()
        {
            if (levelRecords == null)
            {
                levelRecords = new List<LevelRecordData>();
            }

            for (int lv = 1; lv <= 3; lv++)
            {
                if (GetRecord(lv) == null)
                {
                    levelRecords.Add(new LevelRecordData
                    {
                        levelNumber = lv,
                        bestScore = 0,
                        bestTimeSeconds = 0f,
                        stars = 0,
                        isCleared = false
                    });
                }
            }
        }

        public LevelRecordData GetRecord(int levelNumber)
        {
            if (levelRecords == null) return null;

            for (int i = 0; i < levelRecords.Count; i++)
            {
                if (levelRecords[i].levelNumber == levelNumber)
                {
                    return levelRecords[i];
                }
            }

            return null;
        }

        public LevelRecordData GetOrCreateRecord(int levelNumber)
        {
            EnsureLevelRecords();
            LevelRecordData record = GetRecord(levelNumber);
            if (record == null)
            {
                record = new LevelRecordData { levelNumber = levelNumber };
                levelRecords.Add(record);
            }
            return record;
        }
    }

    public struct LevelOutcomeSummary
    {
        public int Score;
        public int Stars;
        public bool IsNewBest;
        public int TotalCoinsAfterRun;
        public int UnlockedLevelAfterRun;
    }
}
