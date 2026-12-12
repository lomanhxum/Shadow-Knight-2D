using ActionAdventure2D.Core;
using TMPro;
using UnityEngine;

namespace ActionAdventure2D.Combat
{
    public class DamagePopup : MonoBehaviour
    {
        [SerializeField] private TextMeshPro textMesh;
        [SerializeField] private float floatSpeed = 1.6f;
        [SerializeField] private float lifetime = 0.65f;

        private static DamagePopup _registeredPrefab;
        private static Transform _poolRoot;
        private static ObjectPool<DamagePopup> _pool;

        private Color _baseColor;
        private float _timer;
        private bool _isReleased;

        private void Awake()
        {
            if (textMesh == null) textMesh = GetComponent<TextMeshPro>();
        }

        public static void RegisterPrefab(DamagePopup prefab)
        {
            if (prefab != null)
            {
                _registeredPrefab = prefab;
            }
        }

        public static void SpawnDamage(Vector3 worldPos, int amount, bool isPlayerHit = false)
        {
            Color col = isPlayerHit
                ? new Color(1f, 0.30f, 0.43f, 1f) // #FF4D6D do hong
                : new Color(1f, 0.878f, 0.40f, 1f); // #FFE066 vang sang
            SpawnInternal(worldPos, $"-{amount}", col);
        }

        public static void SpawnHeal(Vector3 worldPos, int amount)
        {
            SpawnInternal(worldPos, $"+{amount} HP", new Color(0.486f, 0.988f, 0f, 1f)); // #7CFC00 xanh la
        }

        private static void SpawnInternal(Vector3 worldPos, string label, Color color)
        {
            if (_registeredPrefab == null) return;

            if (_poolRoot == null || _pool == null)
            {
                GameObject root = GameObject.Find("DamagePopups_Pool");
                if (root == null) root = new GameObject("DamagePopups_Pool");
                _poolRoot = root.transform;
                _pool = new ObjectPool<DamagePopup>(_registeredPrefab, 10, _poolRoot);
            }

            Vector3 jitter = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.45f, 0.75f), 0f);
            DamagePopup popup = _pool.Get(worldPos + jitter, Quaternion.identity);
            popup.Setup(label, color);
        }

        private void Setup(string label, Color color)
        {
            _baseColor = color;
            _timer = lifetime;
            _isReleased = false;
            transform.localScale = Vector3.one * 0.65f;

            if (textMesh != null)
            {
                textMesh.text = label;
                textMesh.color = color;
            }
        }

        private void Update()
        {
            if (_isReleased) return;

            float dt = Time.unscaledDeltaTime;
            transform.position += Vector3.up * (floatSpeed * dt);

            _timer -= dt;
            float progress = 1f - Mathf.Clamp01(_timer / lifetime);

            // Pop-in nhanh o 25% dau, sau do mo dan
            float scale = progress < 0.25f
                ? Mathf.Lerp(0.65f, 1.15f, progress / 0.25f)
                : Mathf.Lerp(1.15f, 0.92f, (progress - 0.25f) / 0.75f);
            transform.localScale = Vector3.one * scale;

            if (textMesh != null && progress > 0.45f)
            {
                float alpha = Mathf.Clamp01(1f - (progress - 0.45f) / 0.55f);
                textMesh.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }

            if (_timer <= 0f)
            {
                _isReleased = true;
                if (_pool != null && _poolRoot != null)
                {
                    _pool.Release(this);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
