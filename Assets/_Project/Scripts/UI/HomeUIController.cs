using System;
using ActionAdventure2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ActionAdventure2D.UI
{
    public class HomeUIController : MonoBehaviour
    {
        [Serializable]
        public class LevelCardRefs
        {
            public int levelNumber;
            public string levelTitle;
            public TMP_Text statsText;
            public Button playButton;
            public TMP_Text playButtonText;
            public Image playButtonImage;
        }

        [Serializable]
        public class UpgradeRowRefs
        {
            public UpgradeType upgradeType;
            public TMP_Text levelText;
            public TMP_Text descText;
            public Button buyButton;
            public TMP_Text buyButtonText;
        }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject upgradeShopPanel;
        [SerializeField] private GameObject resetConfirmPanel;

        [Header("Coins & Audio")]
        [SerializeField] private TMP_Text homeCoinsText;
        [SerializeField] private TMP_Text shopCoinsText;
        [SerializeField] private TMP_Text muteButtonText;

        [Header("Level Cards (1..3)")]
        [SerializeField] private LevelCardRefs[] levelCards;

        [Header("Upgrade Shop Rows")]
        [SerializeField] private UpgradeRowRefs[] upgradeRows;

        private readonly Color _colorUnlockedGreen = new Color(0.18f, 0.80f, 0.44f, 1f);  // #2ECC71
        private readonly Color _colorBossRed = new Color(0.906f, 0.298f, 0.235f, 1f);      // #E74C3C
        private readonly Color _colorLockedGray = new Color(0.38f, 0.36f, 0.45f, 1f);      // #615C73

        private void Start()
        {
            Time.timeScale = 1f;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnSaveDataChanged += RefreshAllUI;
            }

            ShowMainMenu();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnSaveDataChanged -= RefreshAllUI;
            }
        }

        public void OnPlayMenuClicked()
        {
            AudioManager.Instance?.PlayClick();
            ShowPanel(levelSelectPanel);
            RefreshAllUI();
        }

        public void OnShopMenuClicked()
        {
            AudioManager.Instance?.PlayClick();
            ShowPanel(upgradeShopPanel);
            RefreshAllUI();
        }

        public void OnBackToMainClicked()
        {
            AudioManager.Instance?.PlayClick();
            ShowMainMenu();
            RefreshAllUI();
        }

        public void OnResetSaveClicked()
        {
            AudioManager.Instance?.PlayClick();

            if (resetConfirmPanel != null)
            {
                resetConfirmPanel.SetActive(true);
                Transform card = resetConfirmPanel.transform.Find("ConfirmCard");
                UIJuice.PopOpen(this, card != null ? card : resetConfirmPanel.transform, 0.18f);
            }
            else
            {
                OnConfirmResetSaveClicked();
            }
        }

        public void OnConfirmResetSaveClicked()
        {
            if (resetConfirmPanel != null) resetConfirmPanel.SetActive(false);
            AudioManager.Instance?.PlayClick();
            GameManager.Instance?.ResetProgress();
            RefreshAllUI();
        }

        public void OnCancelResetSaveClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (resetConfirmPanel != null) resetConfirmPanel.SetActive(false);
        }

        public void OnToggleMuteClicked()
        {
            AudioManager.Instance?.ToggleMute();
            AudioManager.Instance?.PlayClick();
            RefreshMuteText();
        }

        public void OnSelectLevel1() => TryLaunchLevel(1);
        public void OnSelectLevel2() => TryLaunchLevel(2);
        public void OnSelectLevel3() => TryLaunchLevel(3);

        public void OnBuyHpUpgrade() => TryBuy(UpgradeType.MaxHealth);
        public void OnBuyAttackUpgrade() => TryBuy(UpgradeType.AttackPower);
        public void OnBuySkillUpgrade() => TryBuy(UpgradeType.SkillCooldown);

        private void TryLaunchLevel(int levelNumber)
        {
            if (GameManager.Instance == null) return;
            if (levelNumber > GameManager.Instance.SaveData.unlockedLevel) return;

            AudioManager.Instance?.PlayClick();
            GameManager.Instance.LoadLevel(levelNumber);
        }

        private void TryBuy(UpgradeType type)
        {
            if (GameManager.Instance == null) return;

            if (!GameManager.Instance.TryBuyUpgrade(type))
            {
                AudioManager.Instance?.PlayHurt();
            }

            RefreshAllUI();
        }

        private void ShowMainMenu()
        {
            ShowPanel(mainMenuPanel);
        }

        private void ShowPanel(GameObject activePanel)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(activePanel == mainMenuPanel);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(activePanel == levelSelectPanel);
            if (upgradeShopPanel != null) upgradeShopPanel.SetActive(activePanel == upgradeShopPanel);
            if (resetConfirmPanel != null) resetConfirmPanel.SetActive(false);

            if (activePanel != null)
            {
                UIJuice.PopOpen(this, activePanel.transform, 0.2f);
            }
        }

        private void RefreshAllUI()
        {
            RefreshMuteText();

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.SaveData == null) return;

            PlayerSaveData data = gm.SaveData;
            string coinsLabel = $"Coins: {data.coins}";
            if (homeCoinsText != null) homeCoinsText.text = coinsLabel;
            if (shopCoinsText != null) shopCoinsText.text = coinsLabel;

            RefreshLevelCards(data);
            RefreshUpgradeRows(gm);
        }

        private void RefreshLevelCards(PlayerSaveData data)
        {
            if (levelCards == null) return;

            foreach (LevelCardRefs card in levelCards)
            {
                if (card == null) continue;

                bool isUnlocked = card.levelNumber <= data.unlockedLevel;
                LevelRecordData record = data.GetRecord(card.levelNumber);

                if (card.statsText != null)
                {
                    if (!isUnlocked)
                    {
                        card.statsText.text = $"LOCKED\n\nClear Level {card.levelNumber - 1}\nto unlock";
                        card.statsText.color = new Color(0.65f, 0.62f, 0.72f, 1f);
                    }
                    else if (record != null && record.isCleared)
                    {
                        card.statsText.text =
                            $"Stars: {record.stars} / 3\n" +
                            $"Best Score: {record.bestScore}\n" +
                            $"Best Time: {record.bestTimeSeconds:F1}s";
                        card.statsText.color = new Color(1f, 0.92f, 0.65f, 1f);
                    }
                    else
                    {
                        card.statsText.text = "Not Cleared Yet\n\nStars: 0 / 3\nBest Score: --";
                        card.statsText.color = Color.white;
                    }
                }

                if (card.playButton != null)
                {
                    card.playButton.interactable = isUnlocked;
                }

                if (card.playButtonText != null)
                {
                    if (!isUnlocked)
                    {
                        card.playButtonText.text = "LOCKED";
                    }
                    else
                    {
                        card.playButtonText.text = card.levelNumber == 3 ? "FIGHT BOSS" : "PLAY";
                    }
                }

                if (card.playButtonImage != null)
                {
                    if (!isUnlocked)
                    {
                        card.playButtonImage.color = _colorLockedGray;
                    }
                    else
                    {
                        card.playButtonImage.color = card.levelNumber == 3 ? _colorBossRed : _colorUnlockedGreen;
                    }
                }
            }
        }

        private void RefreshUpgradeRows(GameManager gm)
        {
            if (upgradeRows == null) return;

            int maxLv = gm.GetMaxUpgradeLevel();
            foreach (UpgradeRowRefs row in upgradeRows)
            {
                if (row == null) continue;

                int lv = gm.GetUpgradeLevel(row.upgradeType);
                bool isMax = lv >= maxLv;
                int cost = gm.GetUpgradeCost(row.upgradeType);
                bool canBuy = gm.CanBuyUpgrade(row.upgradeType);

                if (row.levelText != null)
                {
                    row.levelText.text = $"Lv {lv}/{maxLv}";
                }

                if (row.descText != null)
                {
                    switch (row.upgradeType)
                    {
                        case UpgradeType.MaxHealth:
                            int curHp = gm.GetMaxHealth();
                            int nextHp = gm.UpgradeConfig != null ? gm.UpgradeConfig.GetMaxHealth(lv + 1) : curHp + 20;
                            row.descText.text = isMax ? $"MAX HP: {curHp} (MAX)" : $"MAX HP: {curHp} -> {nextHp}";
                            break;

                        case UpgradeType.AttackPower:
                            int curDmg = gm.GetBonusAttackDamage();
                            int nextDmg = gm.UpgradeConfig != null ? gm.UpgradeConfig.GetBonusAttackDamage(lv + 1) : curDmg + 4;
                            row.descText.text = isMax ? $"BONUS DMG: +{curDmg} (MAX)" : $"BONUS DMG: +{curDmg} -> +{nextDmg}";
                            break;

                        case UpgradeType.SkillCooldown:
                            float curCd = gm.GetSkillCooldown();
                            float nextCd = gm.UpgradeConfig != null ? gm.UpgradeConfig.GetSkillCooldown(lv + 1) : Mathf.Max(1.6f, curCd - 0.4f);
                            row.descText.text = isMax ? $"SKILL CD: {curCd:F1}s (MAX)" : $"SKILL CD: {curCd:F1}s -> {nextCd:F1}s";
                            break;
                    }
                }

                if (row.buyButton != null)
                {
                    row.buyButton.interactable = canBuy;
                }

                if (row.buyButtonText != null)
                {
                    row.buyButtonText.text = isMax ? "MAX" : $"{cost} COINS";
                }
            }
        }

        private void RefreshMuteText()
        {
            if (muteButtonText == null) return;
            bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            muteButtonText.text = muted ? "SOUND: OFF" : "SOUND: ON";
        }
    }
}
