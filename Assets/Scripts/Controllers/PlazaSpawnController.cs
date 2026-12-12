using System.Collections.Generic;
using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;

namespace CatchAndDecorate
{
    [DisallowMultipleComponent]
    public sealed class PlazaSpawnController : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Species
        {
            public PlazaMotion motion;
            public GameObject prefab;
            [Min(1)] public int unlockLevel = 1;
            [Min(1)] public float lifetime = 25f;
            [Min(.1f)] public float speed = 2f;
        }

        [SerializeField, Min(1)] int level = 1;
        [SerializeField, Range(1, 10)] int maxActive = 5;
        [SerializeField, Min(.2f)] float spawnInterval = 2f;
        [SerializeField] Species[] species = System.Array.Empty<Species>();

        sealed class Actor
        {
            public Species Kind;
            public PlazaPath Path;
            public PlazaCharacterView View;
        }

        readonly List<Actor> active = new();
        readonly List<PlazaCharacterView> idle = new();
        float wait;
        bool first = true;

        public void SetLevel(int value) => level = Mathf.Max(1, value);

        void Update() => Tick(Time.deltaTime);

        void Tick(float dt)
        {
            if (dt <= 0) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var a = active[i];
                if (a.Path.Age + dt >= a.Kind.lifetime || a.Kind.unlockLevel > level || i >= maxActive)
                {
                    Recycle(i);
                    continue;
                }
                a.Path.Advance(dt);
                a.View.Draw(a.Path);
            }
            // Age the spawn timer only while a slot is available.
            if (active.Count >= maxActive) return;
            wait -= dt;
            if (wait > 0) return;
            wait = Mathf.Max(.2f, spawnInterval);
            Species selected = null;
            int count = 0;
            foreach (var kind in species)
            {
                if (kind == null || !kind.prefab || level < kind.unlockLevel) continue;
                if (Random.Range(0, ++count) == 0) selected = kind;
            }
            if (selected == null) return;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                var point = PlazaPath.Spawn(selected.motion, first);
                if (active.Exists(a => (a.Path.Position - point).sqrMagnitude < 12.25f)) continue;
                var view = Rent(selected.prefab);
                var path = new PlazaPath(selected.motion, point, selected.speed, view.Cycle);
                view.Show(path, selected.motion == PlazaMotion.Rabbit);
                active.Add(new Actor { Kind = selected, Path = path, View = view });
                first = false;
                return;
            }
        }

        PlazaCharacterView Rent(GameObject prefab)
        {
            for (int i = idle.Count - 1; i >= 0; i--)
            {
                var view = idle[i];
                if (view.Prefab != prefab) continue;
                idle.RemoveAt(i);
                return view;
            }
            return new PlazaCharacterView(prefab, transform);
        }

        void Recycle(int index)
        {
            var view = active[index].View;
            active.RemoveAt(index);
            view.Hide();
            if (idle.Count >= maxActive)
            {
                idle[0].Dispose();
                idle.RemoveAt(0);
            }
            idle.Add(view);
        }

        void OnDisable()
        {
            while (active.Count > 0) Recycle(active.Count - 1);
            first = true;
            wait = 0;
        }

        void OnDestroy()
        {
            foreach (var item in idle)
                if (item.Root) item.Dispose();
        }

        void OnDrawGizmosSelected()
        {
            var rect = PlazaPath.Area;
            var previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(rect.center.x, PlazaPath.Floor + 7, rect.center.y),
                new Vector3(rect.width, 14, rect.height));
            Gizmos.matrix = previous;
        }
    }
}
