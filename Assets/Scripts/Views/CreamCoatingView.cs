using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class CreamCoatingView
    {
        readonly MeshRenderer[] layers;
        readonly MaterialPropertyBlock props = new();
        static readonly int Coverage = Shader.PropertyToID("_Coverage");

        public CreamCoatingView(Transform root, Material material)
        {
            var meshes = root.GetComponentsInChildren<MeshFilter>();
            layers = new MeshRenderer[meshes.Length];
            for (int i = 0; i < meshes.Length; i++)
            {
                var layer = new GameObject("Cream");
                layer.transform.SetParent(meshes[i].transform, false);
                layer.AddComponent<MeshFilter>().sharedMesh = meshes[i].sharedMesh;
                var renderer = layer.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                layers[i] = renderer;
            }
        }

        public void Decorate(ToppingFlight.Flavor flavor)
        {
            props.SetFloat("_Flavor", (int)flavor);
            Show(100);
        }

        internal void SetSpotlight(float strength)
        {
            props.SetFloat("_CakeLight", strength);
            Show(100);
        }

        public void Show(float percent)
        {
            props.SetFloat(Coverage, percent * .01f);
            foreach (var layer in layers) layer.SetPropertyBlock(props);
        }
    }
}
