using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    // Test the arms after GorillaMotionView updates the pose in LateUpdate.
    [DefaultExecutionOrder(10)]
    public sealed class SporeSpinnerController : MonoBehaviour
    {
        [SerializeField, InspectorName("追跡速度（m/秒）"), Min(0), Tooltip("主人公の初期速度は8です。")]
        float speed = 10f;
        [SerializeField, InspectorName("密着距離（m）"), Min(0)]
        [Tooltip("回転中に保つ主人公との水平距離。体の中心同士で測ります。")]
        float followDistance = 1.1f;
        [SerializeField, InspectorName("旋回速度（度/秒）"), Min(1), Tooltip("追跡方向を変える速さです。")]
        float steering = 105;
        [SerializeField, InspectorName("毎秒の回転数"), Min(0), Tooltip("見た目の回転数です。")]
        float turns = 1.15f;

        [SerializeField, InspectorName("発見距離（m）"), Min(.1f), Tooltip("プレイヤーとの水平距離で判定します。")]
        float sight = 14;
        [SerializeField, InspectorName("ドラミング時間（秒）"), Min(.5f), Tooltip("発見後に胸を叩く時間です。")]
        float drum = 2;
        [SerializeField, InspectorName("回転の加速時間（秒）"), Min(.1f), Tooltip("回転と移動が最高速度に達する時間です。")]
        float acceleration = 2;
        [SerializeField, InspectorName("ラリアット時間（秒）"), Min(.1f), Tooltip("加速を含みます。終了すると倒れます。")]
        float spin = 8;
        [SerializeField, InspectorName("疲労時間（秒）"), Min(.1f), Tooltip("仰向けで休む時間です。復帰後は再び周囲を確認します。")]
        float rest = 5;
        [SerializeField, InspectorName("ラリアットのダメージ"), Min(1)]
        int damage = 1;
        readonly Collider[] contacts = new Collider[16];
        BoxCollider[] leftArm, rightArm;
        bool leftTouch, rightTouch;
        float previousYaw;
        Vector3 previousOffset;
        bool tracking;
        PlayerHealthController health;
        CharacterController motor;

        CreamTarget coating;
        Transform target;
        GorillaMotionView motion;
        Vector3 center;
        float limit;

        public void Begin(Transform player, Vector3 arenaCenter, float radius)
        {
            if (coating) coating.Released -= ResetToSearch;
            coating = GetComponent<CreamTarget>();
            target = player;
            health = player.GetComponent<PlayerHealthController>();
            motor = player.GetComponent<CharacterController>();
            tracking = false;
            center = arenaCenter;
            limit = Mathf.Max(.1f, radius - 2.1f);
            // The child retains the original skeleton coordinates under the miniature scale.
            var model = transform.Find("Model");
            var chest = model.Find("Hips/Chest");
            leftArm = chest.Find("LeftShoulder").GetComponentsInChildren<BoxCollider>();
            rightArm = chest.Find("RightShoulder").GetComponentsInChildren<BoxCollider>();
            if (!model.TryGetComponent(out motion))
                motion = model.gameObject.AddComponent<GorillaMotionView>();
            motion.Coating = coating;
            if (coating) coating.Released += ResetToSearch;
        }

        void ResetToSearch()
        {
            if (motion) motion.CancelActions();
        }

        void OnDestroy()
        {
            if (coating) coating.Released -= ResetToSearch;
        }

        void Update()
        {
            if (target && Application.isFocused && Time.deltaTime > 0) Tick(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            if (!health || !motor || !Application.isFocused || (coating && coating.Frozen) ||
                motion.RampageStage != GorillaRampageStage.Spin)
            {
                tracking = false;
                return;
            }

            // Sweep the actual rotation, including turns greater than 180 degrees per frame.
            float yaw = transform.eulerAngles.y;
            var offset = transform.position - target.position;
            float sweep = tracking ? motion.SpinStepDegrees + Mathf.DeltaAngle(previousYaw, yaw) : 0;
            if (!tracking)
            {
                leftTouch = rightTouch = false;
                previousOffset = offset;
            }
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(sweep) / 15f,
                (previousOffset - offset).magnitude / .2f)), 1, 128);
            for (int i = 1; i <= steps; i++)
            {
                float back = 1f - (float)i / steps;
                var rotation = Quaternion.AngleAxis(-sweep * back, Vector3.up);
                var pivot = transform.position + (previousOffset - offset) * back;
                CheckSwing(leftArm, rotation, pivot, ref leftTouch);
                CheckSwing(rightArm, rotation, pivot, ref rightTouch);
            }
            previousYaw = yaw;
            previousOffset = offset;
            tracking = true;
        }

        void CheckSwing(BoxCollider[] arms, Quaternion rotation, Vector3 pivot, ref bool touching)
        {
            bool overlap = OverlapsPlayer(arms, rotation, pivot);
            if (overlap && !touching) health.TakeLariatHit(damage);
            touching = overlap;
        }

        bool OverlapsPlayer(BoxCollider[] arms, Quaternion rotation, Vector3 pivot)
        {
            foreach (var arm in arms)
            {
                if (!arm.enabled || !arm.gameObject.activeInHierarchy) continue;
                var bone = arm.transform;
                var scale = bone.lossyScale;
                var size = Vector3.Scale(arm.size, new Vector3(Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                var position = pivot + rotation * (bone.TransformPoint(arm.center) - transform.position);
                int count = Physics.OverlapBoxNonAlloc(position,
                    size * .5f, contacts, rotation * bone.rotation, 1 << motor.gameObject.layer,
                    QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (contacts[i] == motor) return true;
            }
            return false;
        }

        void Tick(float dt)
        {
            if (coating && coating.Frozen) return;
            Vector3 delta = target.position - transform.position;
            delta.y = 0;
            motion.ConfigureSpinner(drum, spin, acceleration, turns, rest);
            if (motion.RampageStage == GorillaRampageStage.None)
            {
                if (delta.sqrMagnitude > sight * sight) return;
                motion.TryStartRampage();
            }

            bool spinning = motion.RampageStage == GorillaRampageStage.Spin;
            if (!spinning && motion.RampageStage != GorillaRampageStage.Threat) return;

            if (delta.sqrMagnitude > .01f)
            {
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0,
                    Mathf.MoveTowardsAngle(transform.eulerAngles.y, yaw, steering * dt), 0);
            }
            if (!spinning) return;
            // Follow the player independently of the rotating model's facing.
            Vector3 direction = delta.sqrMagnitude > .000001f ? delta.normalized : transform.forward;
            Vector3 goal = transform.position + delta - direction * followDistance;
            Vector3 next = Vector3.MoveTowards(transform.position, goal, speed * motion.SpinFraction * dt);
            transform.position = center + Vector3.ClampMagnitude(next - center, limit);
        }
    }
}
