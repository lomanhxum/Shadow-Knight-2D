using System;
using ActionAdventure2D.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionAdventure2D.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configs & Shared Prefabs")]
        [SerializeField] private UpgradeConfigSO upgradeConfig;
        [SerializeField] private DamagePopup damagePopupPrefab;

        public event Action OnSaveDataChanged;

        public PlayerSaveData SaveData { get; private set; }
        public UpgradeConfigSO UpgradeConfig => upgradeConfig;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            SaveData = SaveSystem.Load();

            if (damagePopupPrefab != null)
            {
                DamagePopup.RegisterPrefab(damagePopupPrefab);
            }
        }

        public int GetMaxHealth()
        {
            if (upgradeConfig == null) return 100 + (Mathf.Max(1, SaveData.hpLevel) - 1) * 20;
            return upgradeConfig.GetMaxHealth(SaveData.hpLevel);
        }

        public int GetBonusAttackDamage()
        {
            if (upgradeConfig == null) return (Mathf.Max(1, SaveData.attackLevel) - 1) * 4;
            return upgradeConfig.GetBonusAttackDamage(SaveData.attackLevel);
        }

        public float GetSkillCooldown()
        {
            if (upgradeConfig == null) return Mathf.Max(1.6f, 4.0f - (Mathf.Max(1, SaveData.skillLevel) - 1) * 0.4f);
            return upgradeConfig.GetSkillCooldown(SaveData.skillLevel);
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MaxHealth: return SaveData.hpLevel;
                case UpgradeType.AttackPower: return SaveData.attackLevel;
                case UpgradeType.SkillCooldown: return SaveData.skillLevel;
                default: return 1;
            }
        }

        public int GetMaxUpgradeLevel() => upgradeConfig != null ? upgradeConfig.maxLevel : 5;

        public int GetUpgradeCost(UpgradeType type)
        {
            int currentLv = GetUpgradeLevel(type);
            if (upgradeConfig != null)
            {
                return upgradeConfig.GetUpgradeCost(type, currentLv);
            }
            return 60 + (currentLv - 1) * 50;
        }

        public bool CanBuyUpgrade(UpgradeType type)
        {
            int currentLv = GetUpgradeLevel(type);
            if (currentLv >= GetMaxUpgradeLevel()) return false;
            return SaveData.coins >= GetUpgradeCost(type);
        }

        public bool TryBuyUpgrade(UpgradeType type)
        {
            if (!CanBuyUpgrade(type)) return false;

            int cost = GetUpgradeCost(type);
            SaveData.coins -= cost;

            switch (type)
            {
                case UpgradeType.MaxHealth:
                    SaveData.hpLevel++;
                    break;
                case UpgradeType.AttackPower:
                    SaveData.attackLevel++;
                    break;
                case UpgradeType.SkillCooldown:
                    SaveData.skillLevel++;
                    break;
            }

            SaveSystem.Save(SaveData);
            AudioManager.Instance?.PlayBuy();
            OnSaveDataChanged?.Invoke();
            return true;
        }

        public LevelOutcomeSummary RecordLevelResult(LevelRunResult result)
        {
            int score = LevelScoreCalculator.CalculateScore(result.TimeSeconds, result.RemainingHpPercent, result.CoinsCollected);
            int stars = LevelScoreCalculator.CalculateStars(result.TimeSeconds, result.RemainingHpPercent);

            SaveData.coins += Mathf.Max(0, result.CoinsCollected);

            LevelRecordData record = SaveData.GetOrCreateRecord(result.LevelNumber);
            bool isNewBest = LevelScoreCalculator.IsBetterRun(record, score, result.TimeSeconds);

            if (isNewBest)
            {
                record.bestScore = score;
                record.bestTimeSeconds = result.TimeSeconds;
                record.stars = stars;
                record.isCleared = true;
            }

            int nextUnlock = Mathf.Clamp(result.LevelNumber + 1, 1, 3);
            if (nextUnlock > SaveData.unlockedLevel)
            {
                SaveData.unlockedLevel = nextUnlock;
            }

            SaveSystem.Save(SaveData);
            OnSaveDataChanged?.Invoke();

            return new LevelOutcomeSummary
            {
                Score = score,
                Stars = stars,
                IsNewBest = isNewBest,
                TotalCoinsAfterRun = SaveData.coins,
                UnlockedLevelAfterRun = SaveData.unlockedLevel
            };
        }

        public void ResetProgress()
        {
            SaveData = SaveSystem.ResetSave();
            AudioManager.Instance?.PlayClick();
            OnSaveDataChanged?.Invoke();
        }

        public void LoadHome()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("Home"))
            {
                SceneManager.LoadScene("Home");
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        public void LoadLevel(int levelNumber)
        {
            Time.timeScale = 1f;
            string sceneName = $"Level_{levelNumber}";
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning($"[GameManager] Scene {sceneName} chua co trong Build Settings!");
            }
        }
    }
}
