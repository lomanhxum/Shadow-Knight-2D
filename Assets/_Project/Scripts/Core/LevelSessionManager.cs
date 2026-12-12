using System;
using System.Collections;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Enemy;
using ActionAdventure2D.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionAdventure2D.Core
{
    public class LevelSessionManager : MonoBehaviour
    {
        public static LevelSessionManager Instance { get; private set; }

        [Header("Level Info")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private bool completeOnAllEnemiesDefeated = false;
        [SerializeField] private float autoCompleteDelay = 1.2f;
        [SerializeField] private DamagePopup damagePopupPrefab;

        public event Action<int> OnCoinsChanged;
        public event Action<float> OnTimerUpdated;
        public event Action<int, int> OnEnemiesProgressChanged;
        public event Action OnAllEnemiesDefeated;
        public event Action<LevelRunResult> OnLevelCompleted;
        public event Action OnLevelFailed;

        public int LevelNumber => levelNumber;
        public float ElapsedTime { get; private set; }
        public int CoinsCollected { get; private set; }
        public int EnemiesKilled { get; private set; }
        public int TotalEnemies { get; private set; }
        public bool AllEnemiesDefeated => TotalEnemies == 0 || EnemiesKilled >= TotalEnemies;
        public bool IsSessionEnded { get; private set; }
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;

            if (damagePopupPrefab != null)
            {
                DamagePopup.RegisterPrefab(damagePopupPrefab);
            }

            if (playerHealth == null)
            {
                playerHealth = FindFirstObjectByType<PlayerHealth>();
            }

            CountActiveEnemies();
        }

        private void Start()
        {
            OnEnemiesProgressChanged?.Invoke(EnemiesKilled, TotalEnemies);
            if (AllEnemiesDefeated)
            {
                OnAllEnemiesDefeated?.Invoke();
            }
        }

        private void CountActiveEnemies()
        {
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            int count = 0;
            foreach (EnemyBase enemy in enemies)
            {
                if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.IsDead)
                {
                    count++;
                }
            }
            TotalEnemies = count;
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDied -= HandlePlayerDied;
            }
        }

        private void Update()
        {
            if (IsSessionEnded || IsPaused)
            {
                return;
            }

            ElapsedTime += Time.deltaTime;
            OnTimerUpdated?.Invoke(ElapsedTime);
        }

        public void AddCoins(int amount)
        {
            if (IsSessionEnded || amount <= 0) return;

            CoinsCollected += amount;
            OnCoinsChanged?.Invoke(CoinsCollected);
        }

        public void RegisterEnemyKill(int coinReward)
        {
            if (IsSessionEnded) return;

            EnemiesKilled++;
            if (coinReward > 0)
            {
                AddCoins(coinReward);
            }

            OnEnemiesProgressChanged?.Invoke(EnemiesKilled, TotalEnemies);

            if (TotalEnemies > 0 && EnemiesKilled >= TotalEnemies)
            {
#if UNITY_EDITOR
                Debug.Log("[LevelSession] Da tieu diet het quai! Mo cong qua man.");
#endif
                OnAllEnemiesDefeated?.Invoke();

                if (completeOnAllEnemiesDefeated)
                {
                    StartCoroutine(AutoCompleteLevelRoutine());
                }
            }
        }

        private IEnumerator AutoCompleteLevelRoutine()
        {
            yield return new WaitForSeconds(autoCompleteDelay);
            CompleteLevel();
        }

        public void CompleteLevel()
        {
            if (IsSessionEnded) return;

            IsSessionEnded = true;
            Time.timeScale = 0f;

            float hpPercent = 100f;
            if (playerHealth != null && playerHealth.MaxHealth > 0)
            {
                hpPercent = (float)playerHealth.CurrentHealth / playerHealth.MaxHealth * 100f;
            }

            int hpPct = Mathf.RoundToInt(hpPercent);
            LevelRunResult result = new LevelRunResult
            {
                LevelNumber = levelNumber,
                TimeSeconds = ElapsedTime,
                RemainingHpPercent = hpPct,
                CoinsCollected = CoinsCollected,
                EnemiesKilled = EnemiesKilled,
                Score = LevelScoreCalculator.CalculateScore(ElapsedTime, hpPct, CoinsCollected),
                Stars = LevelScoreCalculator.CalculateStars(ElapsedTime, hpPct),
                IsNewBest = false
            };

            if (GameManager.Instance != null)
            {
                LevelOutcomeSummary outcome = GameManager.Instance.RecordLevelResult(result);
                result.Score = outcome.Score;
                result.Stars = outcome.Stars;
                result.IsNewBest = outcome.IsNewBest;
            }

            AudioManager.Instance?.PlayPowerUp();
#if UNITY_EDITOR
            Debug.Log($"[LevelSession] Qua man {result.LevelNumber}! Score: {result.Score} ({result.Stars}/3 Stars) | Time: {result.TimeSeconds:F2}s | Coins: {result.CoinsCollected} | HP: {result.RemainingHpPercent}%");
#endif
            OnLevelCompleted?.Invoke(result);
        }

        public void TogglePause()
        {
            if (IsSessionEnded) return;

            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            if (IsSessionEnded) return;

            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextIndex);
            }
            else
            {
                LoadHome();
            }
        }

        public void LoadHome()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadHome();
                return;
            }

            if (Application.CanStreamedLevelBeLoaded("Home"))
            {
                SceneManager.LoadScene("Home");
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        private void HandlePlayerDied()
        {
            if (IsSessionEnded) return;

            IsSessionEnded = true;
#if UNITY_EDITOR
            Debug.Log("[LevelSession] Game Over!");
#endif
            OnLevelFailed?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Time.timeScale = 1f;
        }
    }

    [Serializable]
    public struct LevelRunResult
    {
        public int LevelNumber;
        public float TimeSeconds;
        public int RemainingHpPercent;
        public int CoinsCollected;
        public int EnemiesKilled;
        public int Score;
        public int Stars;
        public bool IsNewBest;
    }
}
