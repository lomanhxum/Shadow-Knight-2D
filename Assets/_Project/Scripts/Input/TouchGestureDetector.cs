using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ActionAdventure2D.Input
{
    public class TouchGestureDetector : MonoBehaviour
    {
        [Header("Swipe Settings")]
        [SerializeField] private float minSwipeDistance = 80f;
        [SerializeField] private float maxSwipeTime = 0.4f;
        [SerializeField, Range(0f, 1f)] private float swipeAreaMinXRatio = 0.5f;

        public event Action OnSwipeLeft;
        public event Action OnSwipeRight;
        public event Action OnSwipeUp;
        public event Action OnSwipeDown;
        public event Action OnDashKeyPressed;
        public event Action OnAttackPressed;
        public event Action OnSkillPressed;

        public void TriggerAttackButton() => OnAttackPressed?.Invoke();
        public void TriggerSkillButton() => OnSkillPressed?.Invoke();

        private int _trackedFingerId = -1;
        private Vector2 _swipeStartPos;
        private float _swipeStartTime;

        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            _trackedFingerId = -1;
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            ProcessTouchSwipes();
            ProcessKeyboardFallback();
        }

        private void ProcessTouchSwipes()
        {
            foreach (Touch touch in Touch.activeTouches)
            {
                int fingerId = touch.finger.index;

                if (touch.phase == TouchPhase.Began && _trackedFingerId == -1)
                {
                    Vector2 pos = touch.screenPosition;
                    bool isInRightHalf = pos.x >= Screen.width * swipeAreaMinXRatio;

                    if (isInRightHalf && !IsPositionOverUI(pos))
                    {
                        _trackedFingerId = fingerId;
                        _swipeStartPos = pos;
                        _swipeStartTime = Time.time;
                    }
                }
                else if (fingerId == _trackedFingerId &&
                         (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled))
                {
                    EvaluateSwipe(touch.screenPosition);
                    _trackedFingerId = -1;
                }
            }
        }

        private void EvaluateSwipe(Vector2 endPos)
        {
            float duration = Time.time - _swipeStartTime;
            if (duration > maxSwipeTime)
            {
                return;
            }

            Vector2 delta = endPos - _swipeStartPos;
            if (delta.magnitude < minSwipeDistance)
            {
                return;
            }

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0f)
                {
                    OnSwipeRight?.Invoke();
                }
                else
                {
                    OnSwipeLeft?.Invoke();
                }
            }
            else
            {
                if (delta.y > 0f)
                {
                    OnSwipeUp?.Invoke();
                }
                else
                {
                    OnSwipeDown?.Invoke();
                }
            }
        }

        private void ProcessKeyboardFallback()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                OnSwipeUp?.Invoke();
            }

            if (keyboard.sKey.wasPressedThisFrame)
            {
                OnSwipeDown?.Invoke();
            }

            if (keyboard.leftShiftKey.wasPressedThisFrame)
            {
                OnDashKeyPressed?.Invoke();
            }

            if (keyboard.jKey.wasPressedThisFrame)
            {
                OnAttackPressed?.Invoke();
            }

            if (keyboard.kKey.wasPressedThisFrame)
            {
                OnSkillPressed?.Invoke();
            }
        }

        private bool IsPositionOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            _uiRaycastResults.Clear();
            PointerEventData eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };
            EventSystem.current.RaycastAll(eventData, _uiRaycastResults);
            return _uiRaycastResults.Count > 0;
        }
    }
}
