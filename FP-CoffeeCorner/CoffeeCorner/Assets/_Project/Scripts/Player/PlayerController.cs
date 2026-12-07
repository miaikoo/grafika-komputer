using UnityEngine;
using UnityEngine.InputSystem;

namespace CoffeeCorner
{
    /// <summary>
    /// Kontrol first-person: WASD/arrow untuk jalan, mouse untuk melihat,
    /// Shift untuk lari, Space untuk lompat (jika jumpHeight > 0).
    /// Memakai New Input System (akses langsung Keyboard/Mouse).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Gerak")]
        [Tooltip("Kecepatan jalan (m/s).")]
        [SerializeField, Range(0.5f, 10f)] private float moveSpeed = 3.5f;

        [Tooltip("Pengali kecepatan saat menahan Shift.")]
        [SerializeField, Range(1f, 3f)] private float sprintMultiplier = 1.6f;

        [Tooltip("Percepatan gravitasi (m/s^2, negatif).")]
        [SerializeField] private float gravity = -9.81f;

        [Tooltip("Tinggi lompatan (m). 0 = lompat dimatikan. Coba 1.0 untuk eksperimen.")]
        [SerializeField, Range(0f, 3f)] private float jumpHeight = 0f;

        [Header("Pandangan")]
        [Tooltip("Sensitivitas mouse.")]
        [SerializeField, Range(0.1f, 10f)] private float mouseSensitivity = 2f;

        [Tooltip("Batas sudut menunduk/menengadah (derajat).")]
        [SerializeField, Range(10f, 89f)] private float maxLookAngle = 80f;

        [Tooltip("Transform kamera (child player) yang diputar untuk pitch.")]
        [SerializeField] private Transform cameraHolder;

        // Skala delta mouse (pixel) agar terasa mirip Input.GetAxis("Mouse X") lama.
        private const float MouseDeltaScale = 0.05f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _pitch;

        /// <summary>Sudut menunduk/menengadah kamera saat ini (derajat).</summary>
        public float Pitch => _pitch;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        /// <summary>
        /// Pindahkan player ke posisi & arah pandang tertentu (dipakai saat ganti suasana siang/malam).
        /// CharacterController dimatikan sebentar karena posisi yang di-set langsung akan ditimpa olehnya.
        /// </summary>
        public void Teleport(Vector3 position, float yaw, float pitch)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = wasEnabled;

            _pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
            if (cameraHolder != null) cameraHolder.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            _verticalVelocity = 0f;
        }

        private void OnEnable()
        {
            LockCursor(true);
        }

        private void OnDisable()
        {
            LockCursor(false);
        }

        private void Update()
        {
            HandleCursor();
            HandleLook();
            HandleMove();
        }

        private void HandleCursor()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                LockCursor(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                LockCursor(true);
        }

        private void HandleLook()
        {
            var mouse = Mouse.current;
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * MouseDeltaScale);

            // Yaw di body, pitch di camera holder.
            transform.Rotate(0f, delta.x, 0f);

            _pitch = Mathf.Clamp(_pitch - delta.y, -maxLookAngle, maxLookAngle);
            if (cameraHolder != null)
                cameraHolder.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void HandleMove()
        {
            var keyboard = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool sprint = false;
            bool jump = false;

            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
                sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                jump = keyboard.spaceKey.wasPressedThisFrame;
            }

            input = Vector2.ClampMagnitude(input, 1f);
            float speed = moveSpeed * (sprint ? sprintMultiplier : 1f);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

            // Gravitasi sederhana.
            if (_controller.isGrounded)
            {
                _verticalVelocity = -2f; // tekan sedikit ke bawah agar tetap menempel ke lantai
                if (jump && jumpHeight > 0f)
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            _verticalVelocity += gravity * Time.deltaTime;
            move.y = _verticalVelocity;

            _controller.Move(move * Time.deltaTime);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
