using UnityEngine;
using UnityEngine.Pool;

namespace CatchAndDecorate.Views
{
    public sealed class CreamShotView : MonoBehaviour
    {
        readonly RaycastHit[] hits = new RaycastHit[16];
        Transform owner;
        IObjectPool<CreamShotView> pool;
        Vector3 direction;
        float speed, remaining, radius, impactTime;

        public void Launch(Vector3 shoulder, Vector3 muzzle, Vector3 aim, float velocity,
                           float range, float size, Transform player, IObjectPool<CreamShotView> source)
        {
            pool = source;
            owner = player;
            direction = aim;
            speed = velocity;
            remaining = range;
            radius = size;
            impactTime = 0;
            transform.localScale = Vector3.one * size;
            transform.SetPositionAndRotation(shoulder, Quaternion.FromToRotation(Vector3.up, aim));
            Sweep(muzzle - shoulder);
        }

        void Update()
        {
            if (!owner) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            if (impactTime > 0)
            {
                impactTime -= dt;
                if (impactTime <= 0) pool.Release(this);
                return;
            }
            float step = Mathf.Min(remaining, speed * dt);
            remaining -= step;
            if (!Sweep(direction * step) && remaining <= 0) pool.Release(this);
        }

        bool Sweep(Vector3 displacement)
        {
            float length = displacement.magnitude;
            if (length < .00001f) return false;
            int count = Physics.SphereCastNonAlloc(transform.position, radius,
                displacement / length, hits, length, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(owner) || !CreamTarget.BlocksShot(hits[i].collider)) continue;
                if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
            }
            if (nearest < 0)
            {
                transform.position += displacement;
                return false;
            }
            var hit = hits[nearest];
            var target = hit.collider.GetComponentInParent<CreamTarget>();
            if (target) target.Hit();
            transform.SetPositionAndRotation(hit.point + hit.normal * (.08f * radius),
                Quaternion.FromToRotation(Vector3.up, hit.normal));
            transform.localScale = new Vector3(1.6f, .4f, 1.6f) * radius;
            impactTime = .36f;
            return true;
        }
    }
}
