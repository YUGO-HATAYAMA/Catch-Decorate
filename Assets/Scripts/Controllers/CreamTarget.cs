using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    [DisallowMultipleComponent]
    public sealed class CreamTarget : MonoBehaviour
    {
        [SerializeField, InspectorName("1発の蓄積量（％）"), Range(.01f, 100f)]
        [Tooltip("100％で動きが止まります。復帰時は50％です。")]
        float amount = 1.15f;
        [SerializeField, InspectorName("行動不能時間（秒）"), Min(.1f)]
        [Tooltip("行動不能中の追加命中では延長しません。")]
        float seconds = 5;
        [SerializeField, InspectorName("付着クリーム")] Material cream;

        readonly CreamCoating state = new();
        CreamCoatingView view;
        public event System.Action Released;
        public bool Frozen => state.Frozen;
        public float Percent => state.Percent;

        internal static readonly System.Collections.Generic.HashSet<CreamTarget> Active = new();
        internal ToppingFlight InFlight { get; set; }
        public bool Finished { get; private set; }
        internal bool Available => Frozen && !Finished && !InFlight;
        Collider[] parts;
        Renderer head;

        void OnEnable()
        {
            parts = GetComponentsInChildren<Collider>();
            head = transform.Find("Model/Hips/Chest/Head")?.GetComponent<Renderer>();
            Active.Add(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
            InFlight = null;
        }

        internal Vector3 BodyCenter
        {
            get
            {
                if (parts.Length == 0) return transform.position;
                Bounds bounds = parts[0].bounds;
                foreach (var part in parts) bounds.Encapsulate(part.bounds);
                return bounds.center;
            }
        }

        internal Vector3 Top
        {
            get
            {
                if (!head) return BodyCenter;
                var bounds = head.bounds;
                return new Vector3(bounds.center.x, bounds.max.y - .055f, bounds.center.z);
            }
        }

        internal void Finish(ToppingFlight topping)
        {
            if (!Frozen || Finished || InFlight != topping) return;
            Finished = true;
            view.Decorate(topping.FinishFlavor);
            InFlight = null;
            topping.transform.SetParent(transform, true);
            foreach (var part in parts) if (part.isTrigger) part.enabled = false;
        }

        public static bool BlocksShot(Collider collider) =>
            !collider.isTrigger || collider.GetComponentInParent<CreamTarget>();

        public void Hit()
        {
            if (!state.Add(amount, seconds)) return;
            view ??= new CreamCoatingView(transform, cream);
            view.Show(Percent);
        }

        void Update()
        {
            if (Finished || !state.Tick(Time.deltaTime)) return;
            InFlight = null;
            view.Show(Percent);
            Released?.Invoke();
        }
    }
}
