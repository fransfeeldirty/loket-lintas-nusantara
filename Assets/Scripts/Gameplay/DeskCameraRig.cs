using UnityEngine;

namespace LoketNusantara.Gameplay
{
    public sealed class DeskCameraRig : MonoBehaviour
    {
        private const float MaxParallaxDegrees = 5f;

        [SerializeField] private Vector3 _doorLookTarget = new Vector3(-0.9f, 1.35f, 2.3f);
        [SerializeField] private Vector3 _seatedNpcLookTarget = new Vector3(0f, 1.25f, 0.95f);

        public bool ReducedMotion { get; set; }
        public Quaternion TargetBaseRotation { get; private set; } = Quaternion.identity;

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

            float speed = ReducedMotion ? 10f : 5.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, desired, Time.deltaTime * speed);
        }
    }
}
