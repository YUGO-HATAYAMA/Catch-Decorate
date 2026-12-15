using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("旧・一人称操作")]
        [SerializeField] private Transform view;
        [SerializeField, Min(0)] private float moveSpeed = 6f;
        [SerializeField, Min(0)] private float stickDegreesPerSecond = 150f;
        [SerializeField, Min(0)] private float mouseDegreesPerPixel = 0.1f;
        [SerializeField, Range(1, 89)] private float pitchLimit = 80f;

        [Header("旧・捕獲カメラ")]
        [SerializeField, Range(15, 55)] float catchFov = 26f;
        [SerializeField, Min(.05f)] float zoomSeconds = .32f;

        private FirstPersonModel model;
        private FirstPersonView playerView;
        private InputAction move;
        private InputAction look;
        private WhiskLaunchController whisk;

        private void Awake()
        {
            whisk = FindAnyObjectByType<WhiskLaunchController>();
            var actions = InputSystem.actions;
            move = actions?.FindAction("Player/Move");
            look = actions?.FindAction("Player/Look");
            if (!view || move == null || look == null)
            {
                Debug.LogError("Assign the camera and the Player/Move and Player/Look actions.", this);
                enabled = false;
                return;
            }

            playerView = new FirstPersonView(transform, view);
            model = new FirstPersonModel(playerView.Pitch);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || !Application.isFocused) return;

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.None;
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.Locked;

            Vector2 delta = look.ReadValue<Vector2>();
            if (look.activeControl?.device is Pointer)
            {
                // Pointer delta is already a distance accumulated over this frame.
                if (Cursor.lockState != CursorLockMode.Locked) delta = Vector2.zero;
                delta *= mouseDegreesPerPixel;
            }
            else
            {
                delta *= stickDegreesPerSecond * dt;
            }

            Vector3 focus = default;
            bool holding = whisk && whisk.TryGetFocus(out focus);
            if (holding) delta = Vector2.zero;
            Vector2 movement = holding ? Vector2.zero : move.ReadValue<Vector2>();
            model.Step(movement, delta, moveSpeed, pitchLimit,
                       playerView.IsGrounded, Physics.gravity.y, dt);
            playerView.Apply(model);
            playerView.Focus(holding, focus, catchFov, dt / Mathf.Max(.05f, zoomSeconds));
        }

        private void OnEnable() => Cursor.lockState = CursorLockMode.Locked;

        private void OnDisable()
        {
            playerView?.ResetFocus();
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
