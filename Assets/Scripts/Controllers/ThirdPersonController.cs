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
        [Header("エイム（L2・右クリック）")]
        [SerializeField, InspectorName("移動速度倍率"), Range(.1f, 1f), Tooltip("通常時の移動速度に掛ける倍率です。")]
        float aimMoveScale = .7f;
        [SerializeField, InspectorName("視点感度倍率"), Range(.1f, 1f), Tooltip("右スティックとマウス両方に適用します。")]
        float aimLookScale = .7f;
        [SerializeField, InspectorName("カメラ距離倍率"), Range(.4f, 1f), Tooltip("小さいほど右肩に近づきます。")]
        float aimDistanceScale = .65f;
        [SerializeField, InspectorName("視野角倍率"), Range(.5f, 1f), Tooltip("小さいほど拡大します。")]
        float aimFovScale = .75f;
        [SerializeField, InspectorName("切替時間（秒）"), Range(.05f, .5f), Tooltip("ズームの切り替えにかける時間です。")]
        float aimSeconds = .18f;

        [SerializeField, InspectorName("照準サイズ"), Range(40f, 120f), Tooltip("ハートと4本線をまとめて拡大・縮小します。従来のサイズは60です。")]
        float reticleSize = 72f;
        [SerializeField, InspectorName("照準の共通倍率"), Range(.5f, 2f), Tooltip("通常時とエイム時の両方に適用します。")]
        float reticleScale = 1.3f;
        [SerializeField, InspectorName("エイム時の照準倍率（横）"), Range(1f, 3f), Tooltip("ズーム時の照準の横幅を通常時の何倍にするか設定します。")]
        float aimReticleScale = 2f;
        [SerializeField, InspectorName("エイム時の照準倍率（縦）"), Range(1f, 3f), Tooltip("通常時に対する照準の高さの倍率です。")]
        float aimReticleHeightScale = 1.3f;
        HeartReticle reticle;
        float normalFov, aimBlend;
        bool aiming;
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
            normalFov = lens.fieldOfView;
            foreach (var heart in FindObjectsByType<HeartReticle>(FindObjectsInactive.Include))
            {
                if (heart.gameObject.scene != gameObject.scene) continue;
                reticle = heart;
                reticle.ShowTicks = true;
                reticle.color = new Color32(232, 18, 42, 255);
                reticle.rectTransform.sizeDelta = Vector2.one * (reticleSize * reticleScale);
                break;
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

        void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            if (reticle) reticle.gameObject.SetActive(true);
        }

        void ResetAim()
        {
            aiming = false;
            aimBlend = 0;
            if (reticle) reticle.rectTransform.localScale = Vector3.one;
            if (lens && normalFov > 0) lens.fieldOfView = normalFov;
        }
        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            ResetAim();
            if (reticle) reticle.gameObject.SetActive(false);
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
            aiming = !locked && (Gamepad.current?.leftTrigger.isPressed == true ||
                (Cursor.lockState == CursorLockMode.Locked && Mouse.current?.rightButton.isPressed == true));
            Vector2 delta = locked ? Vector2.zero : look.ReadValue<Vector2>();
            if (look.activeControl?.device is Pointer)
                delta *= Cursor.lockState == CursorLockMode.Locked ? mouseSensitivity : 0;
            else
                delta *= stickSensitivity * dt;

            if (aiming) delta *= aimLookScale;
            delta.y = Mathf.Clamp(delta.y, motion.Pitch - 65f, motion.Pitch + 25f);
            motion.Step(locked ? Vector2.zero : move.ReadValue<Vector2>(), delta, moveSpeed * (aiming ? aimMoveScale : 1f), 65f,
                        view.Grounded, Physics.gravity.y * gravityScale, dt,
                        !locked && jump.WasPressedThisFrame() ? jumpHeight : 0f);
            view.Move(motion, turnSpeed * dt, health && health.enabled ? health.KnockbackStep : Vector3.zero);
            if (aiming) robot.rotation = transform.rotation;
            animationView.Animate(motor.velocity, motor.isGrounded, dt);
        }

        public void Respawn(Pose spawn)
        {
            ResetAim();
            motor.enabled = false;
            transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            robot.localRotation = Quaternion.identity;
            motor.enabled = true;
            motion = new FirstPersonModel(initialPitch);
            animationView.ResetPose();
        }

        void LateUpdate()
        {
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, Time.deltaTime / aimSeconds);
            float zoom = Mathf.SmoothStep(0, 1, aimBlend);
            if (reticle)
            {
                reticle.rectTransform.sizeDelta = Vector2.one * (reticleSize * reticleScale);
                reticle.rectTransform.localScale = new Vector3(
                    Mathf.Lerp(1f, aimReticleScale, zoom), Mathf.Lerp(1f, aimReticleHeightScale, zoom), 1f);
            }
            lens.fieldOfView = normalFov * Mathf.Lerp(1f, aimFovScale, zoom);
            view.Follow(motion.Pitch, pivotHeight, distance * Mathf.Lerp(1f, aimDistanceScale, zoom),
                shoulderOffset * Mathf.Lerp(1f, .72f, zoom), Time.deltaTime);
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
