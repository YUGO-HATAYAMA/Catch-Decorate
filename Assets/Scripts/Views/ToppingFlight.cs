using UnityEngine;

namespace CatchAndDecorate
{
    public sealed class ToppingFlight : MonoBehaviour
    {
        [SerializeField, InspectorName("飛行速度（m/秒）"), Min(1)]
        [Tooltip("頭上までの飛行時間を決める基準速度です。")]
        float speed = 26;
        public enum Flavor { Strawberry = 1, Chocolate = 2, Marron = 3 }
        [SerializeField, InspectorName("仕上げのクリーム"), Tooltip("命中後のクリームの色と模様です。")]
        Flavor flavor = Flavor.Strawberry;
        public Flavor FinishFlavor => flavor;
        CreamTarget target;
        Vector3 origin;
        float elapsed, duration;
        bool flying;

        public void Launch(CreamTarget enemy, Transform cameraTransform)
        {
            target = enemy;
            target.InFlight = this;
            origin = transform.position;
            duration = Mathf.Max(.22f, Vector3.Distance(origin, target.Top) / speed);
            transform.rotation = Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0);
            flying = true;
        }

        void Update() => Advance(Time.deltaTime);

        internal void Advance(float dt)
        {
            if (!flying) return;
            if (!target || target.InFlight != this || !target.Frozen)
            {
                flying = false;
                Destroy(gameObject);
                return;
            }

            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(origin, target.Top, t) + Vector3.up * (4 * t * (1 - t));
            if (t < 1) return;
            flying = false;
            target.Finish(this);
            enabled = false;
        }
    }
}
