using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [Header("参照先")]
        [SerializeField] Camera lens;
        [SerializeField] Transform robot;
        [Header("移動")]
        [SerializeField, Min(0)] float moveSpeed = 4f;
        [SerializeField, Min(0)] float turnSpeed = 640f;
        [Header("視点操作")]
        [SerializeField, Min(0)] float stickSensitivity = 135f;
        [SerializeField, Min(0)] float mouseSensitivity = .12f;
        [Header("三人称カメラ")]
        [SerializeField, Range(-25, 65)] float initialPitch = 15f;
        [SerializeField, Min(.5f)] float distance = 3.35f;
        [SerializeField, Min(.3f)] float pivotHeight = 1.34f;

        [SerializeField, Range(0f, 1.5f)] float shoulderOffset = 1.05f;

        [Header("ジャンプ")]
        [SerializeField, Range(.1f, 3f)] float jumpHeight = 1.25f;
        [SerializeField, Range(.25f, 5f)] float gravityScale = 2f;

        [SerializeField] PastryMotionView animationView = new();
        CreamCannonController cannon;
        public Transform Robot => robot;
        PlayerHealthController health;
        CharacterController motor;
        FirstPersonModel motion;
        ThirdPersonView view;
        InputAction move, look, jump;

        void Awake()
        {
            var actions = InputSystem.actions;
            move = actions?.FindAction("Player/Move");
            look = actions?.FindAction("Player/Look");
            jump = actions?.FindAction("Player/Jump");
            if (!lens || !robot || move == null || look == null || jump == null)
            {
                Debug.LogError("Missing camera, robot or Player input actions.", this);
                enabled = false;
                return;
            }
            // Reuse the device-independent movement and gravity model.
            motion = new FirstPersonModel(initialPitch);
            health = GetComponent<PlayerHealthController>();
            motor = GetComponent<CharacterController>();
            view = new ThirdPersonView(motor, robot, lens);
            animationView.Bind(robot);
            cannon = GetComponent<CreamCannonController>();
            if (cannon)
            {
                cannon.Fired += animationView.Fired;
                cannon.ArmPosed += FinishArmPose;
            }
        }

        void OnEnable() => Cursor.lockState = CursorLockMode.Locked;
        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            view?.RestoreVisibility();
            animationView.ResetPose();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || !Application.isFocused) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.None;
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.Locked;

            bool locked = health && health.enabled && health.Locked;
            Vector2 delta = locked ? Vector2.zero : look.ReadValue<Vector2>();
            if (look.activeControl?.device is Pointer)
                delta *= Cursor.lockState == CursorLockMode.Locked ? mouseSensitivity : 0;
            else
                delta *= stickSensitivity * dt;

            delta.y = Mathf.Clamp(delta.y, motion.Pitch - 65f, motion.Pitch + 25f);
            motion.Step(locked ? Vector2.zero : move.ReadValue<Vector2>(), delta, moveSpeed, 65f,
                        view.Grounded, Physics.gravity.y * gravityScale, dt,
                        !locked && jump.WasPressedThisFrame() ? jumpHeight : 0f);
            view.Move(motion, turnSpeed * dt, health && health.enabled ? health.KnockbackStep : Vector3.zero);
            animationView.Animate(motor.velocity, motor.isGrounded, dt);
        }

        public void Respawn(Pose spawn)
        {
            motor.enabled = false;
            transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            robot.localRotation = Quaternion.identity;
            motor.enabled = true;
            motion = new FirstPersonModel(initialPitch);
            animationView.ResetPose();
        }

        void LateUpdate()
        {
            view.Follow(motion.Pitch, pivotHeight, distance, shoulderOffset, Time.deltaTime);
            if (!cannon || !cannon.isActiveAndEnabled) animationView.FinishPose(false);
        }

        void FinishArmPose(bool aiming)
        {
            if (isActiveAndEnabled) animationView.FinishPose(aiming);
        }

        void OnDestroy()
        {
            if (cannon)
            {
                cannon.Fired -= animationView.Fired;
                cannon.ArmPosed -= FinishArmPose;
            }
            animationView.Dispose();
        }
    }
}
