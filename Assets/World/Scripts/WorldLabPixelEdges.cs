using UnityEngine;

namespace FastForwardHero.World
{
    [RequireComponent(typeof(Camera))]
    public sealed class WorldLabPixelEdges : MonoBehaviour
    {
        [SerializeField] private Shader edgeShader;
        private Material edgeMaterial;

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!edgeShader || !edgeShader.isSupported)
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (!edgeMaterial)
                edgeMaterial = new Material(edgeShader) { hideFlags = HideFlags.HideAndDontSave };

            // The WorldLab camera covers 540 world dots vertically at 16:9.
            var rig = GetComponent<VillageCamera>();
            int cell = rig ? rig.CellSize : 1;
            edgeMaterial.SetFloat("_Cell", cell);
            edgeMaterial.SetFloat("_DotSize", Mathf.Max(1f, cell * source.height / 540f));
            Graphics.Blit(source, destination, edgeMaterial);
        }

        private void OnDisable()
        {
            if (edgeMaterial)
                Destroy(edgeMaterial);
            edgeMaterial = null;
        }
    }
}
