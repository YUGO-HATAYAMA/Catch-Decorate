using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class PlazaCharacterView
    {
        public readonly GameObject Prefab;
        public readonly Transform Root;
        readonly Animator animator;
        readonly Transform visual;
        public void Freeze(bool held) => animator.speed = held ? 0f : 1f;

        // Use the animated body, excluding ornaments such as the cherry balloon.
        public Vector3 CatchCenter(PlazaMotion motion)
        {
            Vector3 offset = motion switch
            {
                PlazaMotion.Shortcake => Vector3.up * 1.55f,
                PlazaMotion.Bird => Vector3.up * 1.05f,
                PlazaMotion.Balloon => new Vector3(0, .8f, -.45f),
                PlazaMotion.Rabbit => Vector3.up * .8f,
                _ => Vector3.zero
            };
            return visual.TransformPoint(offset);
        }
        public readonly float Cycle;

        public PlazaCharacterView(GameObject prefab, Transform parent)
        {
            Prefab = prefab;
            Root = Object.Instantiate(prefab, parent, false).transform;
            visual = Root.Find("Visual") ?? Root.Find("BirdVisual") ?? Root;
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
