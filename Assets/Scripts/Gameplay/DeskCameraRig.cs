using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public enum CameraReactionKind
    {
        None,
        RoastShock,
        PerfectPraise,
        WarningStamp
    }

    public sealed class DeskCameraRig : MonoBehaviour
    {
        private const float MaxParallaxDegrees = 5f;
        private const float DefaultFov = 56f;

        [SerializeField] private Vector3 _doorLookTarget = new Vector3(-0.9f, 1.35f, 2.3f);
        [SerializeField] private Vector3 _seatedNpcLookTarget = new Vector3(0f, 1.25f, 0.95f);

        private Camera _camera;
        private float _baseFov = DefaultFov;
        private float _currentFov = DefaultFov;
        private float _reactionElapsed;
        private float _reactionDuration;
        private float _reactionTargetFov = DefaultFov;
        private float _shakeAmplitudeDeg;
        private float _shakeDuration;
        private CameraReactionKind _activeReaction = CameraReactionKind.None;

        public bool ReducedMotion { get; set; }
        public Quaternion TargetBaseRotation { get; private set; } = Quaternion.identity;
        public float BaseFieldOfView => _baseFov;
        public float CurrentFieldOfView => _camera != null ? _camera.fieldOfView : _currentFov;
        public bool IsReactionActive => _activeReaction != CameraReactionKind.None && _reactionElapsed < _reactionDuration;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null && _camera.fieldOfView > 10f)
            {
                _baseFov = _camera.fieldOfView;
                _currentFov = _baseFov;
            }
        }

        private void Start()
        {
            ApplyUnlockedCursor();
            FocusOnSeatedNpc();
            transform.rotation = TargetBaseRotation;
        }

        public static void ApplyUnlockedCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ConfigureTargets(Vector3 doorLookTarget, Vector3 seatedNpcLookTarget)
        {
            _doorLookTarget = doorLookTarget;
            _seatedNpcLookTarget = seatedNpcLookTarget;
            FocusOnSeatedNpc();
        }

        public void FocusOnDoor()
        {
            Vector3 dir = _doorLookTarget - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                TargetBaseRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        public void FocusOnSeatedNpc()
        {
            Vector3 dir = _seatedNpcLookTarget - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                TargetBaseRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        public void TriggerReactionPunch(CameraReactionKind kind)
        {
            if (ReducedMotion || kind == CameraReactionKind.None)
            {
                ResetReactionImmediate();
                return;
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            _activeReaction = kind;
            _reactionElapsed = 0f;

            switch (kind)
            {
                case CameraReactionKind.RoastShock:
                    _reactionTargetFov = Mathf.Max(42f, _baseFov - 7f);
                    _reactionDuration = 0.78f;
                    _shakeAmplitudeDeg = 1.15f;
                    _shakeDuration = 0.22f;
                    break;
                case CameraReactionKind.PerfectPraise:
                    _reactionTargetFov = Mathf.Max(42f, _baseFov - 6.5f);
                    _reactionDuration = 0.78f;
                    _shakeAmplitudeDeg = 0f;
                    _shakeDuration = 0f;
                    break;
                case CameraReactionKind.WarningStamp:
                    _reactionTargetFov = Mathf.Max(42f, _baseFov - 3f);
                    _reactionDuration = 0.48f;
                    _shakeAmplitudeDeg = 1.20f;
                    _shakeDuration = 0.24f;
                    break;
            }
        }

        public void ResetReactionImmediate()
        {
            _activeReaction = CameraReactionKind.None;
            _reactionElapsed = 0f;
            _reactionDuration = 0f;
            _shakeAmplitudeDeg = 0f;
            _shakeDuration = 0f;
            _currentFov = _baseFov;
            if (_camera != null)
            {
                _camera.fieldOfView = _baseFov;
            }
        }

        public Quaternion StepReaction(float dt)
        {
            if (ReducedMotion)
            {
                if (_activeReaction != CameraReactionKind.None || !Mathf.Approximately(_currentFov, _baseFov))
                {
                    ResetReactionImmediate();
                }
                return Quaternion.identity;
            }

            if (_activeReaction == CameraReactionKind.None || _reactionDuration <= 0f)
            {
                return Quaternion.identity;
            }

            _reactionElapsed += Mathf.Max(0f, dt);
            if (_reactionElapsed >= _reactionDuration)
            {
                ResetReactionImmediate();
                return Quaternion.identity;
            }

            const float zoomInTime = 0.18f;
            const float holdTime = 0.25f;
            float fov;
            if (_reactionElapsed < zoomInTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, _reactionElapsed / zoomInTime);
                fov = Mathf.Lerp(_baseFov, _reactionTargetFov, t);
            }
            else if (_reactionElapsed < zoomInTime + holdTime)
            {
                fov = _reactionTargetFov;
            }
            else
            {
                float returnSpan = Mathf.Max(0.05f, _reactionDuration - (zoomInTime + holdTime));
                float t = Mathf.SmoothStep(0f, 1f, (_reactionElapsed - zoomInTime - holdTime) / returnSpan);
                fov = Mathf.Lerp(_reactionTargetFov, _baseFov, t);
            }

            _currentFov = fov;
            if (_camera != null)
            {
                _camera.fieldOfView = fov;
            }

            if (_shakeAmplitudeDeg > 0f && _shakeDuration > 0f && _reactionElapsed < _shakeDuration)
            {
                float decay = 1f - (_reactionElapsed / _shakeDuration);
                float waveX = Mathf.Sin(_reactionElapsed * 78f) * _shakeAmplitudeDeg * decay;
                float waveY = Mathf.Cos(_reactionElapsed * 64f) * _shakeAmplitudeDeg * 0.7f * decay;
                return Quaternion.Euler(waveY, waveX, 0f);
            }

            return Quaternion.identity;
        }

        private void LateUpdate()
        {
            Quaternion desired = TargetBaseRotation;
            if (!ReducedMotion && Screen.width > 0 && Screen.height > 0)
            {
                float nx = Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f);
                float ny = Mathf.Clamp((Input.mousePosition.y / Screen.height - 0.5f) * 2f, -1f, 1f);
                Quaternion parallax = Quaternion.Euler(-ny * MaxParallaxDegrees * 0.6f, nx * MaxParallaxDegrees, 0f);
                desired = TargetBaseRotation * parallax;
            }

            Quaternion shakeOffset = StepReaction(Time.deltaTime);
            float speed = ReducedMotion ? 10f : 5.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, desired, Time.deltaTime * speed) * shakeOffset;
        }
    }
}
