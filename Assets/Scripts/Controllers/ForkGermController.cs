using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    [RequireComponent(typeof(CreamTarget), typeof(ForkGermView))]
    public sealed class ForkGermController : MonoBehaviour
    {
        [Header("索敵と追跡")]
        [SerializeField, InspectorName("発見距離（m）"), Min(1)] float sight = 16;
        [SerializeField, InspectorName("移動速度（m/秒）"), Min(0)] float speed = 5;
        [Header("フォーク攻撃")]
        [SerializeField, InspectorName("攻撃速度（倍率）"), Range(.25f,3)]
        [Tooltip("構えとジャンプに適用。2倍で両方の所要時間が半分になります。")]
        float attackSpeed = 1;
        [SerializeField, InspectorName("構える時間（秒）"), Min(.05f)] float windup = .42f;
        [SerializeField, InspectorName("ジャンプの高さ（m）"), Min(.1f)] float height = 1.6f;
        [SerializeField, InspectorName("ジャンプの最大距離（m）"), Min(.5f)] float reach = 4;
        [SerializeField, InspectorName("滞空時間（秒）"), Min(.1f)] float duration = .68f;
        [SerializeField, InspectorName("ダメージ"), Min(1)] int damage = 10;
        [SerializeField, InspectorName("穂先の判定半径（m）"), Min(.05f)] float radius = .53f;
        [SerializeField, InspectorName("空振り時の引き抜き時間（秒）"), Min(.1f)] float pull = 1.65f;
        [SerializeField, InspectorName("次の攻撃までの待ち時間（秒）"), Min(.1f)] float recovery = .65f;

        enum Phase { Search, Run, Ready, Leap, Stuck, Recover }
        Phase phase;
        float elapsed, stride;
        Vector3 origin, landing;
        ForkGermView pose;
        CreamTarget coating;
        PlayerHealthController player;
        CharacterController motor;

        void Awake()
        {
            pose = GetComponent<ForkGermView>();
            coating = GetComponent<CreamTarget>();
            coating.Released += ResetAction;
        }

        void Start()
        {
            player = FindAnyObjectByType<PlayerHealthController>();
            if (player) motor = player.GetComponent<CharacterController>();
            Ground(transform.position);
        }

        void OnDestroy()
        {
            if (coating) coating.Released -= ResetAction;
        }

        void ResetAction()
        {
            Enter(Phase.Search);
            pose.Stand(0);
        }

        void Enter(Phase next)
        {
            phase = next;
            elapsed = 0;
        }

        bool Ground(Vector3 point)
        {
            if (!Physics.Raycast(point + Vector3.up, Vector3.down, out var hit, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .6f)
                return false;
            transform.position = hit.point;
            return true;
        }

        void Update()
        {
            if (coating.Frozen)
            {
                if (phase != Phase.Search) ResetAction();
                return;
            }
            if (player && motor && !player.Health.Defeated && Time.deltaTime > 0)
                Tick(Time.deltaTime);
        }

        void Tick(float dt)
        {
            elapsed += dt;
            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0;
            float distance = delta.magnitude;
            switch (phase)
            {
                case Phase.Search:
                    pose.Stand(elapsed);
                    if (distance <= sight && !Blocked(delta)) Enter(Phase.Run);
                    break;
                case Phase.Run:
                    if (Blocked(delta)) { ResetAction(); break; }
                    Face(delta);
                    if (distance <= reach + ForkGermView.TipOffset)
                    {
                        Enter(Phase.Ready);
                        break;
                    }
                    float step = Mathf.Min(speed * dt, distance);
                    if (Ground(transform.position + delta.normalized * step)) stride += step * 5;
                    pose.Run(stride);
                    break;
                case Phase.Ready:
                    Face(delta);
                    float charge = Mathf.Clamp01(elapsed * attackSpeed / windup);
                    pose.Prepare(charge);
                    if (charge < 1) break;
                    if (Blocked(delta)) { ResetAction(); break; }
                    origin = transform.position;
                    landing = origin + transform.forward * Mathf.Clamp(distance - ForkGermView.TipOffset, 0, reach);
                    Enter(Phase.Leap);
                    break;
                case Phase.Leap:
                    float t = Mathf.Clamp01(elapsed * attackSpeed / duration);
                    if (!Ground(Vector3.Lerp(origin, landing, t))) { ResetAction(); break; }
                    pose.Jump(t, height);
                    if (t >= 1) Strike();
                    break;
                case Phase.Stuck:
                    pose.Pull(Mathf.Clamp01(elapsed / pull));
                    if (elapsed >= pull) Enter(Phase.Recover);
                    break;
                case Phase.Recover:
                    pose.Recover(Mathf.Clamp01(elapsed / recovery));
                    if (elapsed >= recovery) Enter(Phase.Run);
                    break;
            }
        }

        bool Blocked(Vector3 delta)
        {
            var from = transform.position + Vector3.up * .7f;
            return Physics.Linecast(from, from + delta, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider != motor;
        }

        void Face(Vector3 delta)
        {
            if (delta.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(delta);
        }

        void Strike()
        {
            Vector3 tip = transform.position + transform.forward * ForkGermView.TipOffset + Vector3.up * .22f;
            Vector3 feet = motor.transform.TransformPoint(motor.center) -
                Vector3.up * (motor.height * .5f - motor.radius);
            if ((feet - tip).sqrMagnitude <= (motor.radius + radius) * (motor.radius + radius))
            {
                player.TakeDamage(damage, transform.position);
                Enter(Phase.Recover);
            }
            else Enter(Phase.Stuck);
        }
    }
}
