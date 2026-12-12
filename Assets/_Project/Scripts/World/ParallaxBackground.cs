using UnityEngine;

namespace ActionAdventure2D.World
{
    public class ParallaxBackground : MonoBehaviour
    {
        [Tooltip("0 = dung yen cung camera (bau troi xa), 1 = dung yen theo the gioi")]
        [SerializeField, Range(0f, 1f)] private float parallaxFactor = 0.2f;
        [SerializeField] private bool followVertical = false;

        private Transform _cameraTransform;
        private Vector3 _lastCameraPosition;

        private void Start()
        {
            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
                _lastCameraPosition = _cameraTransform.position;
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;

            Vector3 delta = _cameraTransform.position - _lastCameraPosition;
            float moveX = delta.x * (1f - parallaxFactor);
            float moveY = followVertical ? delta.y * (1f - parallaxFactor) : 0f;

            transform.position += new Vector3(moveX, moveY, 0f);
            _lastCameraPosition = _cameraTransform.position;
        }
    }
}
