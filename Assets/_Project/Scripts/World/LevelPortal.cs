using System.Collections;
using ActionAdventure2D.Core;
using ActionAdventure2D.Player;
using UnityEngine;

namespace ActionAdventure2D.World
{
    [RequireComponent(typeof(Collider2D))]
    public class LevelPortal : MonoBehaviour
    {
        [SerializeField] private bool requireAllEnemiesDefeated = true;
        [SerializeField] private float appearDuration = 0.3f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 2.6f;

        private Collider2D _portalCollider;
        private Renderer[] _renderers;
        private Vector3 _defaultScale;
        private Vector3 _defaultLocalPos;
        private bool _isUnlocked;
        private bool _isTriggered;

        private void Awake()
        {
            _portalCollider = GetComponent<Collider2D>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _defaultScale = transform.localScale;
            _defaultLocalPos = transform.localPosition;
        }

        private void Update()
        {
            if (_isUnlocked && !_isTriggered && bobAmplitude > 0f)
            {
                float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                transform.localPosition = _defaultLocalPos + new Vector3(0f, offsetY, 0f);
            }
        }

        private void Start()
        {
            LevelSessionManager session = LevelSessionManager.Instance;

            if (!requireAllEnemiesDefeated || session == null || session.AllEnemiesDefeated)
            {
                SetPortalVisible(true, false);
            }
            else
            {
                SetPortalVisible(false, false);
                session.OnAllEnemiesDefeated += HandleAllEnemiesDefeated;
            }
        }

        private void OnDestroy()
        {
            if (LevelSessionManager.Instance != null)
            {
                LevelSessionManager.Instance.OnAllEnemiesDefeated -= HandleAllEnemiesDefeated;
            }
        }

        private void HandleAllEnemiesDefeated()
        {
            AudioManager.Instance?.PlayPowerUp();
            SetPortalVisible(true, true);
        }

        private void SetPortalVisible(bool visible, bool animate)
        {
            _isUnlocked = visible;

            if (_portalCollider != null)
            {
                _portalCollider.enabled = visible;
            }

            if (_renderers != null)
            {
                foreach (Renderer r in _renderers)
                {
                    if (r != null) r.enabled = visible;
                }
            }

            if (visible && animate && gameObject.activeInHierarchy)
            {
                StartCoroutine(AppearPopRoutine());
            }
            else if (visible)
            {
                transform.localScale = _defaultScale;
            }
        }

        private IEnumerator AppearPopRoutine()
        {
            float elapsed = 0f;
            while (elapsed < appearDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / appearDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                transform.localScale = Vector3.Lerp(Vector3.zero, _defaultScale, eased);
                yield return null;
            }

            transform.localScale = _defaultScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_isUnlocked || _isTriggered)
            {
                return;
            }

            if (other.GetComponent<PlayerController>() == null)
            {
                return;
            }

            _isTriggered = true;
            LevelSessionManager.Instance?.CompleteLevel();
        }
    }
}
