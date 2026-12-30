using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class CakeRevealView : MonoBehaviour
    {
        Light spot;
        Material pool, stars;
        CreamCoatingView coating;
        float elapsed, duration;

        internal static void RoundGorilla(Transform model)
        {
            var hips = model.Find("Hips");
            var chest = hips.Find("Chest");
            if (!chest.Find("LeftShoulder") || !chest.Find("RightShoulder")) return;
            model.GetComponent<GorillaMotionView>()?.CancelActions();
            model.localScale *= .66f;
            chest.Find("Head").localScale *= 1.23f;
            foreach (var body in new[] { hips, chest })
            {
                var shape = body.Find("BodyShape");
                if (shape) shape.localScale = Vector3.Scale(shape.localScale, new Vector3(1.32f, .96f, 1.18f));
            }
            foreach (var side in new[] { "Left", "Right" })
            {
                var shoulder = chest.Find(side + "Shoulder");
                shoulder.localScale *= .72f;
                var leg = hips.Find(side + "Hip");
                if (leg) leg.localScale *= .65f;
            }
            float bottom = float.PositiveInfinity;
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
                bottom = Mathf.Min(bottom, mesh.bounds.min.y);
            if (float.IsFinite(bottom))
                model.position += Vector3.up * (model.parent.position.y - bottom);
        }

        internal void Play(CreamCoatingView view, float seconds)
        {
            coating = view;
            duration = seconds;
            var rig = new GameObject("Cake spotlight").transform;
            rig.SetParent(transform, false);
            rig.position = transform.position + Vector3.up * 4;
            rig.rotation = Quaternion.Euler(90, 0, 0);
            spot = rig.gameObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 5.5f;
            spot.spotAngle = 37;
            spot.innerSpotAngle = 24;
            spot.color = new Color(1, .89f, .72f);
            spot.intensity = 0;

            var shader = Resources.Load<Shader>("CakeLightPool");
            if (!shader) return;
            pool = new Material(shader);
            var floor = new GameObject("Light pool").transform;
            floor.SetParent(rig, false);
            floor.localPosition = Vector3.forward * 3.97f;
            floor.localScale = new Vector3(12, 12, 1);
            AddQuad(floor.gameObject, pool);

            stars = new Material(shader);
            stars.SetFloat("_Stars", 1);
            var glints = new GameObject("Cake sparkles").transform;
            glints.SetParent(rig, false);
            glints.position = transform.position + Vector3.up * 1.1f;
            glints.localScale = Vector3.one * 3.2f;
            AddQuad(glints.gameObject, stars);
        }

        static void AddQuad(GameObject obj, Material material)
        {
            obj.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.5f);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float strength = Mathf.SmoothStep(0, 1, Mathf.Min(t / .09f, (1 - t) / .22f));
            spot.intensity = 14 * strength;
            if (pool) pool.SetFloat("_Strength", strength);
            if (stars)
            {
                stars.SetFloat("_Strength", strength);
                stars.SetFloat("_Progress", t);
            }
            coating.SetSpotlight(strength);
            if (t >= 1) Destroy(this);
        }

        void OnDisable()
        {
            if (spot) Destroy(spot.gameObject);
            if (pool) Destroy(pool);
            if (stars) Destroy(stars);
            if (coating != null && transform.Find("Model")) coating.SetSpotlight(0);
            enabled = false;
        }
    }
}
