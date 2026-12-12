using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace ActionAdventure2D.Core
{
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        [Header("Hitstop Settings")]
        [SerializeField] private float defaultHitstopDuration = 0.04f;
        [SerializeField] private float hitstopTimeScale = 0.05f;

        private Coroutine _hitstopRoutine;
        private Coroutine _shakeRoutine;
        private Vector3 _cameraOriginalLocalPos;
        private Transform _cameraTransform;
        private CinemachineCameraOffset _cmCameraOffset;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            _cmCameraOffset = FindFirstObjectByType<CinemachineCameraOffset>();

            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
                _cameraOriginalLocalPos = _cameraTransform.localPosition;
            }
        }

        public void TriggerHitstop(float duration = -1f)
        {
            if (Time.timeScale <= 0f) return;

            float actualDuration = duration > 0f ? duration : defaultHitstopDuration;

            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                Time.timeScale = 1f;
            }

            _hitstopRoutine = StartCoroutine(HitstopRoutine(actualDuration));
        }

        public void TriggerCameraShake(float duration = 0.12f, float magnitude = 0.15f)
        {
            if (_cmCameraOffset == null)
            {
                _cmCameraOffset = FindFirstObjectByType<CinemachineCameraOffset>();
            }

            if (_cmCameraOffset != null)
            {
                if (_shakeRoutine != null)
                {
                    StopCoroutine(_shakeRoutine);
                    _cmCameraOffset.Offset = Vector3.zero;
                }

                _shakeRoutine = StartCoroutine(CinemachineShakeRoutine(duration, magnitude));
                return;
            }

            if (_cameraTransform == null)
            {
                if (Camera.main == null) return;
                _cameraTransform = Camera.main.transform;
                _cameraOriginalLocalPos = _cameraTransform.localPosition;
            }

            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _cameraTransform.localPosition = _cameraOriginalLocalPos;
            }

            _cameraOriginalLocalPos = _cameraTransform.localPosition;
            _shakeRoutine = StartCoroutine(CameraShakeRoutine(duration, magnitude));
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            Time.timeScale = hitstopTimeScale;
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale > 0f)
            {
                Time.timeScale = 1f;
            }
            _hitstopRoutine = null;
        }

        private IEnumerator CinemachineShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float damper = 1f - (elapsed / duration);
                float offsetX = Random.Range(-1f, 1f) * magnitude * damper;
                float offsetY = Random.Range(-1f, 1f) * magnitude * damper;
                _cmCameraOffset.Offset = new Vector3(offsetX, offsetY, 0f);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _cmCameraOffset.Offset = Vector3.zero;
            _shakeRoutine = null;
        }

        private IEnumerator CameraShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float offsetX = Random.Range(-1f, 1f) * magnitude;
                float offsetY = Random.Range(-1f, 1f) * magnitude;
                _cameraTransform.localPosition = _cameraOriginalLocalPos + new Vector3(offsetX, offsetY, 0f);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _cameraTransform.localPosition = _cameraOriginalLocalPos;
            _shakeRoutine = null;
        }

        private void OnDestroy()
        {
            if (_cmCameraOffset != null)
            {
                _cmCameraOffset.Offset = Vector3.zero;
            }

            Time.timeScale = 1f;
        }
    }
}
