using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    public sealed class ToppingLauncher
    {
        readonly GameObject[] prefabs =
        {
            Resources.Load<GameObject>("Toppings/Strawberry"),
            Resources.Load<GameObject>("Toppings/Chocolate"),
            Resources.Load<GameObject>("Toppings/Marron")
        };

        public void ReadInput(Camera lens, Transform muzzle, float range, PlayerHealthController player)
        {
            if (Gamepad.current?.buttonEast.wasPressedThisFrame != true &&
                Keyboard.current?.eKey.wasPressedThisFrame != true) return;
            if (!CreamTarget.TryEatNearest(player)) Launch(lens, muzzle, range);
        }

        public bool Launch(Camera lens, Transform muzzle, float range)
        {
            CreamTarget best = null;
            float score = float.PositiveInfinity;
            foreach (var candidate in CreamTarget.Active)
            {
                if (!candidate.Available) continue;
                Vector3 aim = candidate.BodyCenter;
                if ((aim - muzzle.position).sqrMagnitude > range * range) continue;
                var p = lens.WorldToViewportPoint(aim);
                if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) continue;
                float d = new Vector2((p.x - .5f) * lens.aspect, p.y - .5f).sqrMagnitude;
                if (d >= score || Physics.Linecast(lens.transform.position, aim,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = candidate;
                score = d;
            }
            if (!best) return false;
            var prefab = prefabs[Random.Range(0, prefabs.Length)];
            if (!prefab) return false;
            var shot = Object.Instantiate(prefab, muzzle.position, Quaternion.identity);
            shot.GetComponent<ToppingFlight>().Launch(best, lens.transform);
            return true;
        }
    }
}
