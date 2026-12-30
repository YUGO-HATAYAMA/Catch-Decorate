using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ThirdPersonController))]
    public sealed class PlayerHealthController : MonoBehaviour
    {
        [Header("体力と挑戦回数")]
        [SerializeField, Min(1)] int maxHP = 100;
        [SerializeField, Min(1)] int attempts = 3;
        [Header("ライフゲージ")]
        [SerializeField, Range(.65f, 1.6f)] float gaugeScale = 1f;
        [SerializeField] Vector2 gaugeMargin = new Vector2(20, 20);
        [Header("被弾時の動き")]
        [SerializeField, Min(0)] float immunitySeconds = 1f;
        [SerializeField, Min(0)] float stunSeconds = .22f;
        [SerializeField, Min(0)] float knockbackDistance = .85f;
        [SerializeField, Min(.05f)] float pushSeconds = .2f;
        [SerializeField, Min(.02f)] float flashInterval = .09f;
#if UNITY_EDITOR
        [Header("エディターでの確認")]
        [SerializeField, Min(1)] int testDamage = 25;
#endif
        public PlayerHealthModel Health { get; private set; }
        public RunProgress Progress { get; } = new();
        public bool Locked => Health != null && (Health.Defeated || Health.Stun > 0 || Time.frameCount == resumeFrame);
        public event System.Action<bool> Resumed;
        ThirdPersonController player;
        PlayerHealthView hud;
        Pose lobby, checkpoint;
        Vector3 push;
        float pushTime, flashTime;
        int resumeFrame = -1;
        public Vector3 KnockbackStep { get; private set; }

        void Awake()
        {
            player = GetComponent<ThirdPersonController>();
            lobby = checkpoint = new Pose(transform.position, transform.rotation);
            Health = new PlayerHealthModel(maxHP, attempts);
            hud = new PlayerHealthView(player.Robot);
        }

        public void SetCheckpoint(Pose spawn) => checkpoint = spawn;

        internal void TakeLariatHit(int damage)
        {
            // The arm's contact edge limits repeat hits. Keep movement available to escape.
            if (!isActiveAndEnabled || !Health.Hit(damage, 0, 0)) return;
            flashTime = 0;
            hud.Flash(true);
        }

        public bool TakeDamage(int damage, Vector3 source)
        {
            if (!isActiveAndEnabled || !Health.Hit(damage, immunitySeconds, stunSeconds)) return false;
            Vector3 away = transform.position - source;
            away.y = 0;
            push = (away.sqrMagnitude > .0001f ? away.normalized : -transform.forward) * knockbackDistance;
            pushTime = flashTime = 0;
            hud.Flash(true);
            return true;
        }

#if UNITY_EDITOR
        [ContextMenu("被弾テスト（再生中）")]
        void TestHit()
        {
            if (Application.isPlaying) TakeDamage(testDamage, transform.position + transform.forward);
        }
#endif

        void Update()
        {
            float dt = Time.deltaTime;
            Health.Tick(dt);
            flashTime += dt;
            hud.Flash(Health.Immunity > 0 && (int)(flashTime / flashInterval) % 2 == 0);
            float before = Mathf.Clamp01(pushTime / pushSeconds);
            pushTime += dt;
            float after = Mathf.Clamp01(pushTime / pushSeconds);
            KnockbackStep = push * ((1-before)*(1-before) - (1-after)*(1-after));
            if (!Application.isFocused) return;
#if UNITY_EDITOR
            if (Keyboard.current?.qKey.wasPressedThisFrame == true) TestHit();
#endif
            if (!Health.Defeated || flashTime < .35f) return;
            if (Gamepad.current?.buttonSouth.wasPressedThisFrame == true ||
                Keyboard.current?.pKey.wasPressedThisFrame == true)
                Confirm();
        }

        public void Confirm()
        {
            if (!Health.Defeated) return;
            bool restart = Health.GameOver;
            if (restart)
            {
                Progress.Reset();
                checkpoint = lobby;
            }
            Health.Resume();
            hud.Flash(false);
            KnockbackStep = push = Vector3.zero;
            resumeFrame = Time.frameCount;
            player.Respawn(checkpoint);
            Resumed?.Invoke(restart);
        }

        void OnGUI() => hud?.Draw(Health, gaugeScale, gaugeMargin);
        void OnDisable() => hud?.Flash(false);
        void OnDestroy() => hud?.Dispose();
    }
}
