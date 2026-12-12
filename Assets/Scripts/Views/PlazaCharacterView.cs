using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class PlazaCharacterView
    {
        public readonly GameObject Prefab;
        public readonly Transform Root;
        readonly Animator animator;
        public readonly float Cycle;

        public PlazaCharacterView(GameObject prefab, Transform parent)
        {
            Prefab = prefab;
            Root = Object.Instantiate(prefab, parent, false).transform;
            animator = Root.GetComponent<Animator>();
            Cycle = animator.runtimeAnimatorController.animationClips[0].length;
            animator.applyRootMotion = false;
        }

        public void Show(PlazaPath path, bool rabbit)
        {
            Draw(path);
            Root.gameObject.SetActive(true);
            if (Application.isPlaying) animator.Play(0, 0, rabbit ? 0f : Random.value);
        }

        public void Draw(PlazaPath path) => Root.SetLocalPositionAndRotation(path.Position, path.Rotation);
        public void Hide() => Root.gameObject.SetActive(false);
        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(Root.gameObject);
            else Object.DestroyImmediate(Root.gameObject);
        }
    }
}
