using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

namespace CatchAndDecorate
{
    // Aim after ThirdPersonController.LateUpdate has placed the camera.
    [DefaultExecutionOrder(50)]
    public sealed class CreamCannonController : MonoBehaviour
    {
        [Header("参照先")]
        [SerializeField] Camera lens;
        [SerializeField] Transform muzzle;
        [SerializeField] CreamShotView shotPrefab;
        [Header("クリーム砲の性能")]
        [SerializeField, Range(1, 20)] float shotsPerSecond = 6f;
        [SerializeField, Range(2, 80)] float shotSpeed = 24f;
        [SerializeField, Range(1, 80)] float range = 40f;
        [SerializeField, Range(.03f, .35f)] float shotRadius = .12f;

        readonly RaycastHit[] hits = new RaycastHit[32];
        ToppingLauncher toppings;
        InputAction fire;
        ObjectPool<CreamShotView> pool;
        Transform arm, robot;
        Quaternion rest;
        PlayerHealthController health;
        float cooldown;
        public event System.Action Fired;
        public event System.Action<bool> ArmPosed;

        void Awake()
        {
            if (!lens || !muzzle || !shotPrefab)
            {
                Debug.LogError("Assign camera, muzzle and cream prefab.", this);
                enabled = false;
                return;
            }

            health = GetComponent<PlayerHealthController>();
            arm = muzzle.parent;
            robot = arm.parent.parent;
            rest = arm.localRotation;
            toppings = new ToppingLauncher();
            fire = new InputAction("FireCream", InputActionType.Button);
            fire.AddBinding("<Gamepad>/rightTrigger");
            fire.AddBinding("<Mouse>/leftButton");
            pool = new ObjectPool<CreamShotView>(() => Instantiate(shotPrefab),
                item => item.gameObject.SetActive(true), item => item.gameObject.SetActive(false),
                item => { if (item) Destroy(item.gameObject); });
        }

        void OnEnable() => fire?.Enable();
        void OnDisable()
        {
            fire?.Disable();
            if (arm) arm.localRotation = rest;
        }

        void OnDestroy()
        {
            fire?.Dispose();
            pool?.Clear();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Application.isFocused && !(health && health.enabled && health.Locked))
                toppings.ReadInput(lens, muzzle, range, health);
            cooldown -= dt;
            if (!Application.isFocused || !fire.IsPressed() || (health && health.enabled && health.Locked))
            {
                cooldown = Mathf.Max(0f, cooldown);
                if (ArmPosed != null) ArmPosed(false);
                else arm.localRotation = Quaternion.RotateTowards(arm.localRotation, rest, 400f * dt);
                return;
            }

            robot.rotation = transform.rotation;
            Ray ray = lens.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            Vector3 target = ray.GetPoint(range + Vector3.Distance(ray.origin, arm.position));
            int count = Physics.RaycastNonAlloc(ray, hits, range + Vector3.Distance(ray.origin, arm.position),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.transform.IsChildOf(transform) || hit.distance >= nearest || !CreamTarget.BlocksShot(hit.collider)) continue;
                if (Vector3.Dot(hit.point - arm.position, ray.direction) < .6f) continue;
                nearest = hit.distance;
                target = hit.point;
            }
            arm.rotation = Quaternion.LookRotation(target - arm.position);
            if (cooldown > 0)
            {
                ArmPosed?.Invoke(true);
                return;
            }
            cooldown = Mathf.Max(0, cooldown + 1f / shotsPerSecond);
            Vector3 direction = target - muzzle.position;
            if (Vector3.Dot(direction, ray.direction) <= 0) direction = ray.direction;
            // Start at the shoulder so a muzzle crossing a wall cannot shoot through it.
            var shot = pool.Get();
            shot.Launch(arm.position, muzzle.position, direction.normalized, shotSpeed,
                        range, shotRadius, transform, pool);
            Fired?.Invoke();
            ArmPosed?.Invoke(true);
        }
    }
}
