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
            if (!state.Tick(Time.deltaTime)) return;
            view.Show(Percent);
            Released?.Invoke();
        }
    }
}
