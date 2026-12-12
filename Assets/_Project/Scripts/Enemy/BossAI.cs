using System;
using System.Collections.Generic;
using ActionAdventure2D.Combat;
using ActionAdventure2D.Core;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.Enemy
{
    public class BossAI : EnemyBase
    {
        public enum BossState
        {
            Chase,
            Telegraph1,
            MeleeSlash1,
            Telegraph2,
            MeleeSlash2,
            CastTelegraph,
            CastShockwave,
            PhaseTransition,
            Recovery,
            Dead
        }

        [Header("Boss Orientation & Hitboxes")]
        [SerializeField] private bool defaultFacesLeft = true;
        [SerializeField] private Transform meleeHitPoint;
        [SerializeField] private float meleeHitRadius = 1.45f;
        [SerializeField] private Transform shockwaveSpawnPoint;
        [SerializeField] private BossShockwave shockwavePrefab;
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask groundLayer;

        [Header("2-Phase Tuning")]
        [SerializeField] private int shockwaveDamage = 20;
        [SerializeField] private float shockwaveCooldown = 3.8f;
        [SerializeField] private float phase2SpeedMultiplier = 1.25f;
        [SerializeField] private float phaseTransitionDuration = 0.9f;
        [SerializeField] private float secondHitTelegraphDuration = 0.32f;
        [SerializeField] private float castTelegraphDuration = 0.55f;
        [SerializeField] private float castDuration = 0.35f;
        [SerializeField] private float horizontalDeadzone = 0.55f;
        [SerializeField] private float wallCheckDistance = 0.85f;
        [SerializeField] private float hurtAnimDuration = 0.2f;

        [Header("Visual Feedback Colors")]
        [SerializeField] private Color telegraphColor = new Color(1f, 0.2f, 0.2f, 1f);
        [SerializeField] private Color castTelegraphColor = new Color(0.85f, 0.4f, 1f, 1f);
        [SerializeField] private Color enragedTint = new Color(1f, 0.6f, 0.87f, 1f);

        public event Action<int, int> OnBossHealthChanged;
        public event Action<int> OnBossPhaseChanged;

        private static Transform _shockwavePoolRoot;
        private static ObjectPool<BossShockwave> _shockwavePool;
        private static BossShockwave _shockwavePoolPrefab;

        private BossState _currentState = BossState.Chase;
        private Transform _playerTarget;
        private int _phase = 1;
        private float _stateTimer;
        private float _hurtAnimTimer;
        private float _lastShockwaveTime = -999f;
        private bool _hasDealtDamageThisSwing;
        private bool _isHoldingIdleInChase;
        private readonly HashSet<int> _hitTargets = new HashSet<int>();

        public int MaxHealth => stats != null ? stats.maxHealth : 300;
        public int CurrentBossHealth => CurrentHealth;
        public int CurrentPhase => _phase;
        public BossState CurrentState => _currentState;

        protected override void Awake()
        {
            base.Awake();
            FacingDirection = defaultFacesLeft ? -1 : 1;

            if (playerLayer.value == 0) playerLayer = LayerMask.GetMask("Player");
            if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        }

        private void Start()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                _playerTarget = player.transform;
            }

            EnsureShockwavePool();
            OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            EnterState(BossState.Chase);
        }

        public override void TakeDamage(int amount, Vector2 knockbackDir)
        {
            if (IsDead || amount <= 0 || _currentState == BossState.PhaseTransition)
            {
                return;
            }

            base.TakeDamage(amount, knockbackDir);
            OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (!IsDead && _phase == 1 && CurrentHealth <= MaxHealth / 2)
            {
                EnterState(BossState.PhaseTransition);
            }
        }

        private void Update()
        {
            if (IsDead || stats == null) return;

            if (_hurtAnimTimer > 0f)
            {
                _hurtAnimTimer -= Time.deltaTime;
                if (_hurtAnimTimer <= 0f && _currentState == BossState.Chase)
                {
                    PlayAnimation(_isHoldingIdleInChase ? "Idle" : "Walk");
                }
            }

            switch (_currentState)
            {
                case BossState.Chase:
                    UpdateChase();
                    break;
                case BossState.Telegraph1:
                    UpdateTelegraph(BossState.MeleeSlash1, telegraphColor);
                    break;
                case BossState.MeleeSlash1:
                    UpdateMeleeSlash(isSecondHit: false);
                    break;
                case BossState.Telegraph2:
                    UpdateTelegraph(BossState.MeleeSlash2, telegraphColor);
                    break;
                case BossState.MeleeSlash2:
                    UpdateMeleeSlash(isSecondHit: true);
                    break;
                case BossState.CastTelegraph:
                    UpdateTelegraph(BossState.CastShockwave, castTelegraphColor);
                    break;
                case BossState.CastShockwave:
                    UpdateCastShockwave();
                    break;
                case BossState.PhaseTransition:
                    UpdatePhaseTransition();
                    break;
                case BossState.Recovery:
                    UpdateRecovery();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || stats == null) return;

            if (_currentState == BossState.Chase && _playerTarget != null)
            {
                float dx = _playerTarget.position.x - transform.position.x;
                if (Mathf.Abs(dx) <= horizontalDeadzone)
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    SetChaseIdleHold(true);
                    return;
                }

                int dirX = dx > 0f ? 1 : -1;
                SetFacing(dirX);

                if (HasWallAhead(dirX))
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    SetChaseIdleHold(true);
                }
                else
                {
                    SetChaseIdleHold(false);
                    float speed = _phase >= 2 ? stats.moveSpeed * phase2SpeedMultiplier : stats.moveSpeed;
                    Rb.linearVelocity = new Vector2(dirX * speed, Rb.linearVelocity.y);
                }
            }
            else
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            }
        }

        private void EnterState(BossState nextState)
        {
            _currentState = nextState;
            _isHoldingIdleInChase = false;

            switch (nextState)
            {
                case BossState.Chase:
                    SpriteRenderer.color = DefaultColor;
                    PlayAnimation("Walk");
                    break;

                case BossState.Telegraph1:
                    FacePlayer();
                    _stateTimer = _phase >= 2 ? stats.telegraphDuration * 0.82f : stats.telegraphDuration;
                    PlayAnimation("Idle");
                    break;

                case BossState.MeleeSlash1:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = stats.attackDuration;
                    _hasDealtDamageThisSwing = false;
                    _hitTargets.Clear();
                    PlayAnimation("Attack");
                    break;

                case BossState.Telegraph2:
                    FacePlayer();
                    _stateTimer = secondHitTelegraphDuration;
                    PlayAnimation("Idle");
                    break;

                case BossState.MeleeSlash2:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = stats.attackDuration * 0.92f;
                    _hasDealtDamageThisSwing = false;
                    _hitTargets.Clear();
                    PlayAnimation("Attack");
                    break;

                case BossState.CastTelegraph:
                    FacePlayer();
                    _stateTimer = castTelegraphDuration;
                    PlayAnimation("Cast");
                    break;

                case BossState.CastShockwave:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = castDuration;
                    _hasDealtDamageThisSwing = false;
                    break;

                case BossState.PhaseTransition:
                    _phase = 2;
                    DefaultColor = enragedTint;
                    _stateTimer = phaseTransitionDuration;
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    PlayAnimation("Cast");
                    AudioManager.Instance?.PlayPowerUp();
                    GameFeelManager.Instance?.TriggerCameraShake(0.35f, 0.25f);
                    OnBossPhaseChanged?.Invoke(2);
#if UNITY_EDITOR
                    Debug.Log("[BossAI] PHASE 2 - ENRAGED!");
#endif
                    break;

                case BossState.Recovery:
                    SpriteRenderer.color = DefaultColor;
                    _stateTimer = _phase >= 2 ? stats.recoveryDuration * 0.78f : stats.recoveryDuration;
                    PlayAnimation("Idle");
                    break;

                case BossState.Dead:
                    SpriteRenderer.color = Color.white;
                    break;
            }
        }

        private void UpdateChase()
        {
            if (_playerTarget == null) return;

            float distX = Mathf.Abs(_playerTarget.position.x - transform.position.x);
            float distY = Mathf.Abs(_playerTarget.position.y - transform.position.y);

            // Phase 2: neu Player dung xa (hoac tren be da) & hoi chieu xong -> ban Song Xung Kich!
            if (_phase >= 2 && Time.time >= _lastShockwaveTime + shockwaveCooldown && (distX > stats.attackRange * 1.15f || distY > 1.8f))
            {
                EnterState(BossState.CastTelegraph);
                return;
            }

            if (distX <= stats.attackRange && distY <= 2.2f)
            {
                EnterState(BossState.Telegraph1);
            }
        }

        private void UpdateTelegraph(BossState nextState, Color flashColor)
        {
            _stateTimer -= Time.deltaTime;
            float pulse = Mathf.PingPong(Time.time * 20f, 1f);
            SpriteRenderer.color = Color.Lerp(DefaultColor, flashColor, pulse);

            if (_stateTimer <= 0f)
            {
                EnterState(nextState);
            }
        }

        private void UpdateMeleeSlash(bool isSecondHit)
        {
            _stateTimer -= Time.deltaTime;

            if (!_hasDealtDamageThisSwing && _stateTimer <= stats.attackDuration * 0.55f)
            {
                _hasDealtDamageThisSwing = true;
                PerformMeleeHitCheck();
                GameFeelManager.Instance?.TriggerCameraShake(0.12f, 0.14f);
            }

            if (_stateTimer <= 0f)
            {
                // Phase 2 danh noi them nhip chem thu 2!
                if (!isSecondHit && _phase >= 2)
                {
                    EnterState(BossState.Telegraph2);
                }
                else
                {
                    EnterState(BossState.Recovery);
                }
            }
        }

        private void UpdateCastShockwave()
        {
            _stateTimer -= Time.deltaTime;

            if (!_hasDealtDamageThisSwing && _stateTimer <= castDuration * 0.7f)
            {
                _hasDealtDamageThisSwing = true;
                _lastShockwaveTime = Time.time;
                SpawnShockwave();
                GameFeelManager.Instance?.TriggerCameraShake(0.15f, 0.16f);
            }

            if (_stateTimer <= 0f)
            {
                EnterState(BossState.Recovery);
            }
        }

        private void UpdatePhaseTransition()
        {
            _stateTimer -= Time.deltaTime;
            float pulse = Mathf.PingPong(Time.time * 24f, 1f);
            SpriteRenderer.color = Color.Lerp(enragedTint, castTelegraphColor, pulse);

            if (_stateTimer <= 0f)
            {
                // Mo man Phase 2 bang 1 lan Song Xung Kich uy luc!
                EnterState(BossState.CastTelegraph);
            }
        }

        private void UpdateRecovery()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                EnterState(BossState.Chase);
            }
        }

        private void PerformMeleeHitCheck()
        {
            if (meleeHitPoint == null) return;

            Collider2D[] hits = Physics2D.OverlapCircleAll(meleeHitPoint.position, meleeHitRadius, playerLayer);
            foreach (Collider2D col in hits)
            {
                if (!_hitTargets.Add(col.GetInstanceID())) continue;

                if (col.TryGetComponent(out IDamageable damageable))
                {
                    Vector2 knockbackDir = new Vector2(FacingDirection, 0.3f).normalized;
                    damageable.TakeDamage(stats.attackDamage, knockbackDir);
                }
            }
        }

        private void SpawnShockwave()
        {
            EnsureShockwavePool();
            if (_shockwavePool == null) return;

            Vector3 spawnPos = shockwaveSpawnPoint != null
                ? shockwaveSpawnPoint.position
                : new Vector3(transform.position.x + FacingDirection * 1.4f, -1.62f, 0f);

            BossShockwave wave = _shockwavePool.Get(spawnPos, Quaternion.identity);
            wave.Launch(FacingDirection, shockwaveDamage, playerLayer, groundLayer, ReturnShockwaveToPool);
        }

        private void EnsureShockwavePool()
        {
            if (shockwavePrefab == null) return;

            if (_shockwavePoolRoot == null || _shockwavePool == null || _shockwavePoolPrefab != shockwavePrefab)
            {
                GameObject rootGo = GameObject.Find("BossShockwaves_Pool");
                if (rootGo == null)
                {
                    rootGo = new GameObject("BossShockwaves_Pool");
                }

                _shockwavePoolRoot = rootGo.transform;
                _shockwavePoolPrefab = shockwavePrefab;
                _shockwavePool = new ObjectPool<BossShockwave>(shockwavePrefab, 4, _shockwavePoolRoot);
            }
        }

        private static void ReturnShockwaveToPool(BossShockwave wave)
        {
            if (wave == null) return;

            if (_shockwavePool != null && _shockwavePoolRoot != null)
            {
                _shockwavePool.Release(wave);
            }
            else
            {
                wave.gameObject.SetActive(false);
            }
        }

        protected override void SetFacing(int direction)
        {
            if (direction == 0) return;

            int normalized = direction > 0 ? 1 : -1;
            FacingDirection = normalized;

            Vector3 scale = transform.localScale;
            float visualSign = defaultFacesLeft ? -normalized : normalized;
            scale.x = Mathf.Abs(scale.x) * visualSign;
            transform.localScale = scale;
        }

        protected override void OnHurt(Vector2 knockbackDir)
        {
            // Giu nguyen cac trang thai ra don/Telegraph cua Boss (chi giat nhe khi dang Chase/Recovery)
            if (_currentState == BossState.Chase || _currentState == BossState.Recovery)
            {
                base.OnHurt(knockbackDir);
                _hurtAnimTimer = hurtAnimDuration;
            }
        }

        protected override void Die()
        {
            EnterState(BossState.Dead);
            OnBossHealthChanged?.Invoke(0, MaxHealth);
            GameFeelManager.Instance?.TriggerHitstop(0.08f);
            GameFeelManager.Instance?.TriggerCameraShake(0.35f, 0.25f);
            base.Die();
        }

        private void SetChaseIdleHold(bool holdIdle)
        {
            if (_isHoldingIdleInChase == holdIdle) return;

            _isHoldingIdleInChase = holdIdle;
            if (_hurtAnimTimer <= 0f)
            {
                PlayAnimation(holdIdle ? "Idle" : "Walk");
            }
        }

        private void FacePlayer()
        {
            if (_playerTarget == null) return;
            float dx = _playerTarget.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.2f)
            {
                SetFacing(dx > 0f ? 1 : -1);
            }
        }

        private bool HasWallAhead(int direction)
        {
            if (groundLayer.value == 0) return false;
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.65f);
            return Physics2D.Raycast(origin, new Vector2(direction, 0f), wallCheckDistance, groundLayer).collider != null;
        }

        private void OnDrawGizmosSelected()
        {
            if (meleeHitPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(meleeHitPoint.position, meleeHitRadius);
            }

            if (shockwaveSpawnPoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(shockwaveSpawnPoint.position, 0.2f);
            }
        }
    }
}
