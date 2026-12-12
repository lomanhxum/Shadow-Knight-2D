using ActionAdventure2D.Core;
using ActionAdventure2D.Enemy;
using ActionAdventure2D.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ActionAdventure2D.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Player References (Tu dong tim neu de trong)")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerCombat playerCombat;

        [Header("HUD Elements")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private TMP_Text enemiesText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Image skillCooldownOverlay;

        [Header("Popups")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private TMP_Text winStatsText;

        [Header("Boss HUD (Tu dong an neu man khong co Boss)")]
        [SerializeField] private GameObject bossHpPanel;
        [SerializeField] private Slider bossHpSlider;
        [SerializeField] private Image bossHpFill;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private TMP_Text bossHpText;

        private LevelSessionManager _session;
        private BossAI _bossAI;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerCombat == null) playerCombat = FindFirstObjectByType<PlayerCombat>();

            if (hpText == null && hpSlider != null)
            {
                Transform foundHpText = hpSlider.transform.Find("Txt_HP");
                if (foundHpText != null) hpText = foundHpText.GetComponent<TMP_Text>();
            }

            SetPanelActive(pausePanel, false);
            SetPanelActive(winPanel, false);
            SetPanelActive(losePanel, false);

            if (skillCooldownOverlay != null)
            {
                skillCooldownOverlay.fillAmount = 0f;
            }
        }

        private void Start()
        {
            _session = LevelSessionManager.Instance;
            _bossAI = FindFirstObjectByType<BossAI>();

            if (playerHealth != null)
            {
                HandleHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                playerHealth.OnHealthChanged += HandleHealthChanged;
            }

            if (playerCombat != null)
            {
                playerCombat.OnSkillCooldownChanged += HandleSkillCooldownChanged;
            }

            if (_bossAI != null)
            {
                SetPanelActive(bossHpPanel, true);
                if (bossNameText != null) bossNameText.text = "BRINGER OF DEATH";
                HandleBossHealthChanged(_bossAI.CurrentBossHealth, _bossAI.MaxHealth);
                _bossAI.OnBossHealthChanged += HandleBossHealthChanged;
                _bossAI.OnBossPhaseChanged += HandleBossPhaseChanged;
            }
            else
            {
                SetPanelActive(bossHpPanel, false);
            }

            if (_session != null)
            {
                HandleCoinsChanged(_session.CoinsCollected);
                HandleEnemiesProgressChanged(_session.EnemiesKilled, _session.TotalEnemies);
                HandleTimerUpdated(_session.ElapsedTime);

                _session.OnCoinsChanged += HandleCoinsChanged;
                _session.OnEnemiesProgressChanged += HandleEnemiesProgressChanged;
                _session.OnTimerUpdated += HandleTimerUpdated;
                _session.OnLevelCompleted += HandleLevelCompleted;
                _session.OnLevelFailed += HandleLevelFailed;
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }

            if (playerCombat != null)
            {
                playerCombat.OnSkillCooldownChanged -= HandleSkillCooldownChanged;
            }

            if (_bossAI != null)
            {
                _bossAI.OnBossHealthChanged -= HandleBossHealthChanged;
                _bossAI.OnBossPhaseChanged -= HandleBossPhaseChanged;
            }

            if (_session != null)
            {
                _session.OnCoinsChanged -= HandleCoinsChanged;
                _session.OnEnemiesProgressChanged -= HandleEnemiesProgressChanged;
                _session.OnTimerUpdated -= HandleTimerUpdated;
                _session.OnLevelCompleted -= HandleLevelCompleted;
                _session.OnLevelFailed -= HandleLevelFailed;
            }
        }

        public void OnPauseClicked()
        {
            if (_session == null || _session.IsSessionEnded) return;

            AudioManager.Instance?.PlayClick();
            _session.SetPaused(true);
            SetPanelActive(pausePanel, true);
            if (pausePanel != null) UIJuice.PopOpen(this, pausePanel.transform, 0.18f);
        }

        public void OnResumeClicked()
        {
            if (_session == null || _session.IsSessionEnded) return;

            AudioManager.Instance?.PlayClick();
            _session.SetPaused(false);
            SetPanelActive(pausePanel, false);
        }

        public void OnRestartClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (_session != null)
            {
                _session.RestartLevel();
            }
        }

        public void OnNextLevelClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (_session != null)
            {
                _session.LoadNextLevel();
            }
        }

        public void OnHomeClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (_session != null)
            {
                _session.LoadHome();
            }
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (hpSlider != null && max > 0)
            {
                hpSlider.maxValue = max;
                hpSlider.value = current;
            }

            if (hpText != null)
            {
                hpText.text = $"{current}/{max}";
            }
        }

        private void HandleSkillCooldownChanged(float remaining, float total)
        {
            if (skillCooldownOverlay == null || total <= 0f) return;

            skillCooldownOverlay.fillAmount = Mathf.Clamp01(remaining / total);
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coinText != null)
            {
                coinText.text = $"Coins: {coins}";
            }
        }

        private void HandleEnemiesProgressChanged(int killed, int total)
        {
            if (enemiesText == null) return;

            if (total > 0 && killed >= total)
            {
                enemiesText.text = _bossAI != null
                    ? "BOSS DEFEATED!"
                    : $"Enemies: {killed}/{total} (PORTAL OPEN!)";
                enemiesText.color = new Color(0.486f, 0.988f, 0f, 1f);
            }
            else
            {
                enemiesText.text = $"Enemies: {killed}/{total}";
                enemiesText.color = new Color(1f, 0.9f, 0.55f, 1f);
            }
        }

        private void HandleBossHealthChanged(int current, int max)
        {
            if (bossHpSlider != null && max > 0)
            {
                bossHpSlider.maxValue = max;
                bossHpSlider.value = current;
            }

            if (bossHpText != null)
            {
                bossHpText.text = $"{current}/{max}";
            }
        }

        private void HandleBossPhaseChanged(int phase)
        {
            if (phase >= 2)
            {
                if (bossNameText != null)
                {
                    bossNameText.text = "BRINGER OF DEATH - PHASE 2";
                    bossNameText.color = new Color(0.95f, 0.6f, 1f, 1f);
                }

                if (bossHpFill != null)
                {
                    bossHpFill.color = new Color(0.608f, 0.349f, 0.714f, 1f); // #9B59B6 tim ma quai
                }
            }
        }

        private void HandleTimerUpdated(float elapsedSeconds)
        {
            if (timerText == null) return;

            int minutes = Mathf.FloorToInt(elapsedSeconds / 60f);
            int seconds = Mathf.FloorToInt(elapsedSeconds % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
        }

        private void HandleLevelCompleted(LevelRunResult result)
        {
            SetPanelActive(pausePanel, false);
            SetPanelActive(winPanel, true);
            if (winPanel != null) UIJuice.PopOpen(this, winPanel.transform, 0.22f);

            if (winStatsText != null)
            {
                string bestBadge = result.IsNewBest ? "  [NEW BEST!]" : "";
                winStatsText.text =
                    $"Score: {result.Score}   |   Stars: {result.Stars}/3{bestBadge}\n" +
                    $"Time: {result.TimeSeconds:F1}s   |   Coins: +{result.CoinsCollected}\n" +
                    $"Remaining HP: {result.RemainingHpPercent}%   |   Enemies: {result.EnemiesKilled}";
            }
        }

        private void HandleLevelFailed()
        {
            SetPanelActive(pausePanel, false);
            SetPanelActive(losePanel, true);
            if (losePanel != null) UIJuice.PopOpen(this, losePanel.transform, 0.22f);
        }

        private static void SetPanelActive(GameObject panel, bool isActive)
        {
            if (panel != null)
            {
                panel.SetActive(isActive);
            }
        }
    }
}
