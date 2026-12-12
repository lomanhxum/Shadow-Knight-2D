using UnityEngine;
using UnityEngine.EventSystems;

namespace ActionAdventure2D.UI
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float pressedScale = 0.92f;

        private Vector3 _baseScale = Vector3.one;
        private bool _hasCapturedScale;

        public bool IsPressed { get; private set; }

        private void Awake()
        {
            _baseScale = transform.localScale;
            _hasCapturedScale = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            if (_hasCapturedScale) transform.localScale = _baseScale * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseVisual();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ReleaseVisual();
        }

        private void OnDisable()
        {
            ReleaseVisual();
        }

        private void ReleaseVisual()
        {
            IsPressed = false;
            if (_hasCapturedScale) transform.localScale = _baseScale;
        }
    }
}
