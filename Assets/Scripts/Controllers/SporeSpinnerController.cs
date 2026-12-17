using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    public sealed class SporeSpinnerController : MonoBehaviour
    {
        [SerializeField, InspectorName("追跡速度（m/秒）"), Min(0), Tooltip("主人公の初期速度は8です。")]
        float speed = 8.6f;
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
            center = arenaCenter;
            limit = Mathf.Max(.1f, radius - 2.1f);
            // The child retains the original skeleton coordinates under the miniature scale.
            var model = transform.Find("Model");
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
            Vector3 next = transform.position + transform.forward * (speed * motion.SpinFraction * dt);
            transform.position = center + Vector3.ClampMagnitude(next - center, limit);
        }
    }
}
