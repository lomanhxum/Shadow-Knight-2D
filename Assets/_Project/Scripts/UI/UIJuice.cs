using System.Collections;
using UnityEngine;

namespace ActionAdventure2D.UI
{
    public static class UIJuice
    {
        public static void PopOpen(MonoBehaviour runner, Transform target, float duration = 0.22f)
        {
            if (runner == null || target == null || !runner.gameObject.activeInHierarchy) return;
            runner.StartCoroutine(PopRoutine(target, duration));
        }

        private static IEnumerator PopRoutine(Transform target, float duration)
        {
            float elapsed = 0f;
            target.localScale = Vector3.one * 0.86f;

            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // EaseOutBack cho cam giac bat nay muot nhu DOTween
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                target.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, eased);
                yield return null;
            }

            if (target != null)
            {
                target.localScale = Vector3.one;
            }
        }
    }
}
