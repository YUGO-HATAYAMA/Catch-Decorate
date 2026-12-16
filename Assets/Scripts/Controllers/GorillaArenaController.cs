using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    [RequireComponent(typeof(GorillaMotionView)), DisallowMultipleComponent]
    public sealed class GorillaArenaController : MonoBehaviour
    {
        [Header("追跡")]
        [SerializeField, InspectorName("歩行速度（m/秒）"), Min(.1f)]
        [Tooltip("通常時に相手に近づく速度です。")]
        float walkSpeed = 3.4f;
        [SerializeField, InspectorName("通常の旋回（度/秒）"), Min(1)]
        [Tooltip("攻撃を始める前に相手を向く速さです。")]
        float turnSpeed = 135;
        [SerializeField, InspectorName("攻撃後の間（秒）"), Min(0)]
        [Tooltip("構えに戻ってから次の通常攻撃までの最短時間です。")]
        float pause = 1.1f;
        [SerializeField, InspectorName("飛びかかる距離の上限（m）"), Min(1)]
        [Tooltip("これより遠い間は歩いて接近します。")]
        float leapRange = 13;

        [Header("暴走")]
        [SerializeField, InspectorName("暴走までの時間（秒）"), Min(1)]
        [Tooltip("通常行動中の経過時間です。攻撃中なら終了を待ちます。")]
        float interval = 20;
        [SerializeField, InspectorName("暴走速度（m/秒）"), Min(0)]
        [Tooltip("主人公の初期移動速度は毎秒8mです。")]
        float spinSpeed = 10.4f;
        [SerializeField, InspectorName("暴走時の旋回（度/秒）"), Min(1)]
        [Tooltip("小さいほど急な切り返しが苦手になります。")]
        float spinTurn = 54;
        [SerializeField, InspectorName("壁に当たる半径（m）"), Min(.5f)]
        [Tooltip("ゴリラの中心から外壁までの距離です。伸ばした腕は含みません。")]
        float wallRadius = 2.6f;

        GorillaMotionView motion;
        Transform target;
        Vector3 center, start, travel;
        float radius, clock, cooldown;
        bool wasBusy, left;
        GorillaAttack? last;

        public void Begin(Transform player, Vector3 arenaCenter, float arenaRadius)
        {
            motion = GetComponent<GorillaMotionView>();
            target = player;
            center = arenaCenter;
            radius = arenaRadius;
            clock = 0;
            cooldown = 1.5f;
            last = null;
            wasBusy = left = false;
        }

        void Update()
        {
            if (target && Application.isFocused && Time.deltaTime > 0) Tick(Time.deltaTime);
        }

        void Tick(float dt)
        {
            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0;
            float distance = toPlayer.magnitude;
            Vector3 direction = distance > .01f ? toPlayer / distance : transform.forward;
            var stage = motion.RampageStage;
            if (stage != GorillaRampageStage.None)
            {
                wasBusy = true;
                if (stage == GorillaRampageStage.Threat) Face(direction, turnSpeed * dt);
                if (stage == GorillaRampageStage.Spin)
                {
                    Face(direction, spinTurn * dt);
                    Vector3 next = transform.position + transform.forward * (spinSpeed * dt);
                    transform.position = Inside(next);
                    if ((next - center).sqrMagnitude >= Limit * Limit) motion.NotifyWallImpact();
                }
                return;
            }

            clock += dt;
            if (motion.IsAttacking)
            {
                wasBusy = true;
                // The destination locks on wind-up. Travel follows the visible takeoff and landing.
                float t = motion.AttackProgress;
                float progress = last == GorillaAttack.LeapSlam
                    ? Mathf.InverseLerp(.26f, .72f, t)
                    : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .54f, t));
                transform.position = start + travel * progress;
                return;
            }
            if (wasBusy)
            {
                wasBusy = false;
                cooldown = pause;
            }
            Face(direction, turnSpeed * dt);
            if (clock >= interval && motion.TryStartRampage())
            {
                clock = 0;
                wasBusy = true;
                return;
            }
            cooldown -= dt;
            if (Vector3.Dot(transform.forward, direction) < .97f) return;
            if (cooldown <= 0 && distance <= leapRange)
            {
                GorillaAttack attack = GorillaTactics.Choose(distance, last);
                if (!motion.TryPlayAttack(attack, left)) return;
                left = !left;
                last = attack;
                wasBusy = true;
                start = transform.position;
                float advance = attack == GorillaAttack.LeapSlam ? Mathf.Max(0, distance - 3.3f)
                    : attack == GorillaAttack.StepPunch ? Mathf.Clamp(distance - 4.8f, 0, 1.65f) : 0;
                travel = Inside(start + direction * advance) - start;
                return;
            }
            if (distance > 4.2f)
                transform.position = Inside(transform.position + direction * Mathf.Min(distance - 4.2f, walkSpeed * dt));
        }

        float Limit => Mathf.Max(.1f, radius - wallRadius);
        Vector3 Inside(Vector3 point) => center + Vector3.ClampMagnitude(point - center, Limit);

        void Face(Vector3 direction, float degrees)
        {
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(transform.eulerAngles.y, yaw, degrees), 0);
        }
    }
}
