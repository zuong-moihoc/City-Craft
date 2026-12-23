using UnityEngine;
using UnityEngine.InputSystem;
using AgriSkyline3D.Core;

namespace AgriSkyline3D.CameraControl
{
    /// <summary>
    /// Silky-smooth Cities: Skylines / Google-Earth style 3D Camera:
    /// - Right-Mouse Drag: 1:1 Ground-anchored Grab & Swipe Pan + smooth Flick Inertia!
    /// - Middle-Mouse Drag (or Q / E): Smooth 360° Orbit & Pitch tilt
    /// - WASD / Arrow Keys: Smoothly damped keyboard panning
    /// - Scroll Wheel: Smoothly damped zoom (zero stepped stutter)
    /// </summary>
    public class SkylineCameraController : MonoBehaviour
    {
        public static SkylineCameraController Instance { get; private set; }
        public bool Is3DPinMode { get; private set; }

        public float KeyPanSpeed = 34f;
        public float KeyRotateSpeed = 105f;
        public float ZoomSensitivity = 18f;
        public float MinZoom = 9f;
        public float MaxZoom = 78f;

        private Vector3 _focusPoint = new Vector3(54f, 0f, 54f);
        private Vector3 _panInertiaVelocity;

        private float _yaw = 45f;
        private float _targetYaw = 45f;
        private float _yawVel;

        private float _pitchOffset = 0f;
        private float _targetPitchOffset = 0f;
        private float _pitchVel;

        private float _distance = 26f;
        private float _targetDistance = 26f;
        private float _zoomVel;
        private float _savedDistance = 26f;
        private float _savedPitchOffset = 0f;

        private bool _isRightDragging;
        private Vector3 _grabGroundPoint;
        private Vector3 _lastMiddleMousePos;
        private Camera _cam;
        private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);

        private void Awake()
        {
            if (Instance != null && Instance != this) { return; }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        public void Set3DPinMode(bool enabled)
        {
            if (Is3DPinMode == enabled) return;
            if (enabled)
            {
                _savedDistance = _targetDistance;
                _savedPitchOffset = _targetPitchOffset;
                Is3DPinMode = true;
                _targetDistance = Mathf.Clamp(_targetDistance, 11f, 20f);
                _targetPitchOffset = -24f;
            }
            else
            {
                Is3DPinMode = false;
                _targetDistance = _savedDistance;
                _targetPitchOffset = _savedPitchOffset;
            }
        }

        public void SetInitialFocus(Vector3 center)
        {
            _cam = GetComponent<Camera>();
            _focusPoint = center;
            _targetYaw = _yaw = 45f;
            _targetDistance = _distance = 26f;
            ApplyTransformImmediate();
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (dt <= 0.00001f) return;

            HandleZoom(dt);
            HandleOrbitRotation(dt);
            ApplyTransformImmediate(); // Ensure camera matrix reflects current zoom/rotation before ground raycast

            HandleRightDragSwipePan(dt);
            HandleKeyboardPan(dt);

            float maxWorld = AgriSkyline3D.Map.CityGridManager.Instance != null
                ? AgriSkyline3D.Map.CityGridManager.Instance.Width * AgriSkyline3D.Map.CityGridManager.Instance.TileSize + 4f
                : 116f;
            _focusPoint.x = Mathf.Clamp(_focusPoint.x, -4f, maxWorld);
            _focusPoint.z = Mathf.Clamp(_focusPoint.z, -4f, maxWorld);
            ApplyTransformImmediate();
        }

        private void HandleRightDragSwipePan(float dt)
        {
            if (AgriInput.GetMouseButtonDown(1))
            {
                if (TryGetMouseGroundPoint(out Vector3 hit))
                {
                    _isRightDragging = true;
                    _grabGroundPoint = hit;
                    _panInertiaVelocity = Vector3.zero;
                }
            }

            if (AgriInput.GetMouseButton(1) && _isRightDragging)
            {
                if (TryGetMouseGroundPoint(out Vector3 currentHit))
                {
                    Vector3 delta = _grabGroundPoint - currentHit;
                    delta.y = 0f;
                    // Clamp extreme horizon ray deltas
                    delta = Vector3.ClampMagnitude(delta, 18f);

                    _focusPoint += delta;
                    Vector3 instVel = delta / dt;
                    _panInertiaVelocity = Vector3.Lerp(_panInertiaVelocity, instVel, 0.35f);

                    // Re-sync camera immediately so next frame's grab point stays 1:1 locked under cursor!
                    ApplyTransformImmediate();
                }
            }
            else
            {
                _isRightDragging = false;
                if (_panInertiaVelocity.sqrMagnitude > 0.01f)
                {
                    _focusPoint += _panInertiaVelocity * dt;
                    _panInertiaVelocity = Vector3.Lerp(_panInertiaVelocity, Vector3.zero, 9.5f * dt);
                }
            }
        }

        private void HandleKeyboardPan(float dt)
        {
            if (AgriSkyline3D.UI.CityHUDController.Instance != null && AgriSkyline3D.UI.CityHUDController.Instance.IsTypingText) return;
            float h = AgriInput.GetHorizontalAxisRaw();
            float v = AgriInput.GetVerticalAxisRaw();
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                _panInertiaVelocity = Vector3.zero;
                Vector3 fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
                _focusPoint += (fwd * v + right * h).normalized * KeyPanSpeed * (_distance / 22f) * dt;
            }
        }

        private void HandleOrbitRotation(float dt)
        {
            bool typing = AgriSkyline3D.UI.CityHUDController.Instance != null && AgriSkyline3D.UI.CityHUDController.Instance.IsTypingText;
            if (!typing)
            {
                if (AgriInput.GetKey(Key.Q)) _targetYaw -= KeyRotateSpeed * dt;
                if (AgriInput.GetKey(Key.E)) _targetYaw += KeyRotateSpeed * dt;
            }

            // Middle-Mouse Drag orbits & tilts camera smoothly
            if (AgriInput.GetMouseButtonDown(2))
                _lastMiddleMousePos = AgriInput.MousePosition;

            if (AgriInput.GetMouseButton(2))
            {
                Vector3 delta = AgriInput.MousePosition - _lastMiddleMousePos;
                _targetYaw += delta.x * 0.28f;
                _targetPitchOffset = Mathf.Clamp(_targetPitchOffset - delta.y * 0.16f, Is3DPinMode ? -34f : -15f, 18f);
                _lastMiddleMousePos = AgriInput.MousePosition;
            }

            _yaw = Mathf.SmoothDampAngle(_yaw, _targetYaw, ref _yawVel, 0.055f, Mathf.Infinity, dt);
            _pitchOffset = Mathf.SmoothDamp(_pitchOffset, _targetPitchOffset, ref _pitchVel, 0.06f, Mathf.Infinity, dt);
        }

        private void HandleZoom(float dt)
        {
            if (!(Is3DPinMode && AgriInput.IsShiftHeld()))
            {
                float scroll = AgriInput.GetMouseScroll();
                if (Mathf.Abs(scroll) > 0.0005f)
                {
                    float step = scroll * ZoomSensitivity * (_targetDistance * 0.06f + 0.6f);
                    _targetDistance = Mathf.Clamp(_targetDistance - step, MinZoom, MaxZoom);
                }
            }

            _distance = Mathf.SmoothDamp(_distance, _targetDistance, ref _zoomVel, 0.075f, Mathf.Infinity, dt);
        }

        private bool TryGetMouseGroundPoint(out Vector3 point)
        {
            Ray ray = _cam.ScreenPointToRay(AgriInput.MousePosition);
            if (_groundPlane.Raycast(ray, out float enter) && enter > 0f && enter < 350f)
            {
                point = ray.GetPoint(enter);
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        private void ApplyTransformImmediate()
        {
            float basePitch = Mathf.Lerp(32f, 58f, (_distance - MinZoom) / (MaxZoom - MinZoom));
            float pitch = Mathf.Clamp(basePitch + _pitchOffset, Is3DPinMode ? 10f : 22f, 75f);
            Quaternion rot = Quaternion.Euler(pitch, _yaw, 0f);
            transform.position = _focusPoint - rot * Vector3.forward * _distance;
            transform.rotation = rot;
        }
    }
}
