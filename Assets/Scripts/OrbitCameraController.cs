using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AerospaceShowcase
{
    public class OrbitCameraController : MonoBehaviour
    {
        public Vector3 DefaultTarget = new Vector3(0f, 3.0f, 0f);
        public float DefaultYaw = -34f;
        public float DefaultPitch = 14f;
        public float DefaultDistance = 12.2f;

        public float MinDistance = 3.2f;
        public float MaxDistance = 28.0f;
        public float MinPitch = -75f;
        public float MaxPitch = 80f;

        public float OrbitSensitivity = 0.28f;
        public float PanSensitivity = 0.012f;
        public float ZoomSensitivity = 0.9f;
        public float SmoothSpeed = 10f;

        public bool AutoSpin { get; set; }
        public float AutoSpinSpeed = 14f;
        public bool SuppressTouchOrbit { get; set; }

        private Vector3 _targetPos;
        private Vector3 _currentTargetPos;
        private float _targetYaw;
        private float _currentYaw;
        private float _targetPitch;
        private float _currentPitch;
        private float _targetDistance;
        private float _currentDistance;

        private bool _isRightDragging;
        private bool _isMiddleDragging;
        private bool _touchOrbitActive;
        private Vector2 _lastTouchPos;
        private bool _pinchActive;
        private float _lastPinchDist;
        private Vector2 _lastPinchMid;

        private void Awake()
        {
            _targetPos = _currentTargetPos = DefaultTarget;
            _targetYaw = _currentYaw = DefaultYaw;
            _targetPitch = _currentPitch = DefaultPitch;
            _targetDistance = _currentDistance = DefaultDistance;
            ApplyTransformImmediate();
        }

        public void ResetView(Vector3? newTarget = null, float? newDistance = null)
        {
            _targetPos = newTarget ?? DefaultTarget;
            _targetYaw = DefaultYaw;
            _targetPitch = DefaultPitch;
            _targetDistance = newDistance ?? DefaultDistance;
        }

        public void FocusOnPoint(Vector3 worldPoint, float distance = 5.5f)
        {
            _targetPos = worldPoint;
            _targetDistance = Mathf.Clamp(distance, MinDistance, MaxDistance);
        }

        public void ApplyGestureOrbit(float deltaYawDeg, float deltaPitchDeg)
        {
            AutoSpin = false;
            _targetYaw += deltaYawDeg;
            _targetPitch = Mathf.Clamp(_targetPitch + deltaPitchDeg, MinPitch, MaxPitch);
        }

        public void ApplyGestureZoom(float deltaDistance)
        {
            _targetDistance = Mathf.Clamp(_targetDistance + deltaDistance, MinDistance, MaxDistance);
        }

        private void Update()
        {
            HandleKeyboard();
            HandleMouse();
            HandleTouch();

            if (AutoSpin && !_isRightDragging && !_isMiddleDragging && !_touchOrbitActive && !_pinchActive)
            {
                _targetYaw += AutoSpinSpeed * Time.deltaTime;
            }

            float k = 1f - Mathf.Exp(-SmoothSpeed * Time.deltaTime);
            _currentTargetPos = Vector3.Lerp(_currentTargetPos, _targetPos, k);
            _currentYaw = Mathf.Lerp(_currentYaw, _targetYaw, k);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, k);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, k);

            ApplyTransformImmediate();
        }

        private void HandleKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame)
                ResetView();

            float dt = Time.deltaTime;
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) _targetYaw -= 65f * dt;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) _targetYaw += 65f * dt;
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) _targetPitch = Mathf.Clamp(_targetPitch + 45f * dt, MinPitch, MaxPitch);
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) _targetPitch = Mathf.Clamp(_targetPitch - 45f * dt, MinPitch, MaxPitch);
            if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed) _targetDistance = Mathf.Clamp(_targetDistance - 6f * dt, MinDistance, MaxDistance);
            if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed) _targetDistance = Mathf.Clamp(_targetDistance + 6f * dt, MinDistance, MaxDistance);
        }

        private void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (mouse.rightButton.wasPressedThisFrame && !pointerOverUI)
            {
                _isRightDragging = true;
                AutoSpin = false;
            }
            if (mouse.rightButton.wasReleasedThisFrame)
                _isRightDragging = false;

            if (mouse.middleButton.wasPressedThisFrame && !pointerOverUI)
            {
                _isMiddleDragging = true;
                AutoSpin = false;
            }
            if (mouse.middleButton.wasReleasedThisFrame)
                _isMiddleDragging = false;

            Vector2 delta = mouse.delta.ReadValue();
            bool shiftHeld = Keyboard.current != null &&
                             (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

            if (_isRightDragging && !shiftHeld)
            {
                _targetYaw += delta.x * OrbitSensitivity;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * OrbitSensitivity, MinPitch, MaxPitch);
            }
            else if (_isMiddleDragging || (_isRightDragging && shiftHeld))
            {
                float panScale = PanSensitivity * (_currentDistance / 10f);
                Vector3 right = transform.right;
                Vector3 up = transform.up;
                _targetPos -= right * (delta.x * panScale);
                _targetPos -= up * (delta.y * panScale);
            }

            if (!pointerOverUI)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float normScroll = Mathf.Sign(scrollY) * Mathf.Min(Mathf.Abs(scrollY) / 120f, 3f);
                    _targetDistance = Mathf.Clamp(_targetDistance - normScroll * ZoomSensitivity, MinDistance, MaxDistance);
                }
            }
        }

        private void HandleTouch()
        {
            var ts = Touchscreen.current;
            if (ts == null)
            {
                _touchOrbitActive = false;
                _pinchActive = false;
                return;
            }

            // Collect active pressed touches
            Vector2 t0 = Vector2.zero, t1 = Vector2.zero;
            int id0 = -1;
            int activeCount = 0;
            foreach (var touch in ts.touches)
            {
                if (!touch.press.isPressed) continue;
                if (activeCount == 0) { t0 = touch.position.ReadValue(); id0 = touch.touchId.ReadValue(); }
                else if (activeCount == 1) { t1 = touch.position.ReadValue(); }
                activeCount++;
                if (activeCount >= 2) break;
            }

            if (activeCount >= 2)
            {
                _touchOrbitActive = false;
                AutoSpin = false;
                float dist = Vector2.Distance(t0, t1);
                Vector2 mid = (t0 + t1) * 0.5f;
                if (!_pinchActive)
                {
                    _pinchActive = true;
                    _lastPinchDist = dist;
                    _lastPinchMid = mid;
                }
                else
                {
                    float deltaDist = dist - _lastPinchDist;
                    _targetDistance = Mathf.Clamp(_targetDistance - deltaDist * 0.025f, MinDistance, MaxDistance);

                    Vector2 deltaMid = mid - _lastPinchMid;
                    float panScale = PanSensitivity * 0.85f * (_currentDistance / 10f);
                    _targetPos -= transform.right * (deltaMid.x * panScale);
                    _targetPos -= transform.up * (deltaMid.y * panScale);

                    _lastPinchDist = dist;
                    _lastPinchMid = mid;
                }
                return;
            }

            _pinchActive = false;

            if (activeCount == 1 && !SuppressTouchOrbit)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(id0);
                if (overUI)
                {
                    _touchOrbitActive = false;
                    return;
                }

                if (!_touchOrbitActive)
                {
                    _touchOrbitActive = true;
                    _lastTouchPos = t0;
                }
                else
                {
                    Vector2 delta = t0 - _lastTouchPos;
                    _lastTouchPos = t0;
                    if (delta.sqrMagnitude > 0.01f)
                    {
                        AutoSpin = false;
                        _targetYaw += delta.x * OrbitSensitivity * 1.1f;
                        _targetPitch = Mathf.Clamp(_targetPitch - delta.y * OrbitSensitivity * 1.1f, MinPitch, MaxPitch);
                    }
                }
            }
            else
            {
                _touchOrbitActive = false;
            }
        }

        private void ApplyTransformImmediate()
        {
            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_currentDistance);
            transform.position = _currentTargetPos + offset;
            transform.LookAt(_currentTargetPos, Vector3.up);
        }
    }
}
