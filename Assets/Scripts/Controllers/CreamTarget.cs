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
        [SerializeField, InspectorName("ケーキ完成演出（秒）"), Min(0)]
        float revealSeconds = 2f;
        [Header("ケーキを食べたときの回復")]
        [SerializeField, InspectorName("基本回復量（HP）"), Min(1)]
        int baseHealing = 20;
        [SerializeField, InspectorName("回復量が等倍になる身長（m）"), Min(.01f)]
        [Tooltip("基本回復量 × 登場時の身長 ÷ 基準の身長。ケーキ化による縮小は含みません。")]
        float referenceHeight = 2f;
        [SerializeField, InspectorName("食べられる距離（m）"), Min(.1f)]
        float eatRange = 2f;
        float originalHeight;
        bool consumed;
        CakeRevealView reveal;

        void Start()
        {
            var model = transform.Find("Model");
            var meshes = (model ? model : transform).GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) return;
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            originalHeight = bounds.size.y;
        }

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
        ForkGermView germ;

        void OnEnable()
        {
            parts = GetComponentsInChildren<Collider>();
            germ = GetComponent<ForkGermView>();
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
                if (germ) return germ.Crown.position;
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
            var model = transform.Find("Model");
            if (germ)
            {
                germ.Cake();
                topping.transform.position = Top;
                topping.transform.localScale *= .8f;
            }
            else if (model && head)
            {
                CakeRevealView.RoundGorilla(model);
                topping.transform.position = Top;
                topping.transform.localScale *= .8f;
            }
            topping.transform.SetParent(transform, true);
            foreach (var part in parts) if (part.isTrigger) part.enabled = false;
            if (revealSeconds > 0)
            {
                reveal = gameObject.AddComponent<CakeRevealView>();
                reveal.Play(view, revealSeconds);
            }
        }

        internal static bool TryEatNearest(PlayerHealthController player)
        {
            if (!player || !player.isActiveAndEnabled || player.Locked) return false;
            CreamTarget nearest = null;
            float best = float.PositiveInfinity;
            foreach (var cake in Active)
            {
                if (!cake.Finished || cake.consumed || (cake.reveal && cake.reveal.enabled)) continue;
                var delta = cake.transform.position - player.transform.position;
                float distance = delta.sqrMagnitude;
                if (distance > cake.eatRange * cake.eatRange || distance >= best) continue;
                var offset = Vector3.up * .5f;
                if (Physics.Linecast(player.transform.position + offset, cake.transform.position + offset,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                nearest = cake;
                best = distance;
            }
            if (!nearest) return false;
            float scale = nearest.originalHeight > 0 ? nearest.originalHeight / nearest.referenceHeight : 1f;
            int healing = Mathf.Max(1, Mathf.RoundToInt(nearest.baseHealing * scale));
            if (!player.Health.Heal(healing)) return false;
            nearest.consumed = true;
            Destroy(nearest.gameObject);
            return true;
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
