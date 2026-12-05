using UnityEngine;

namespace SnowyLib
{
    [System.Serializable]
    public class RendererMaterial
    {
        public Renderer renderer;
        public int materialIndex = 0;

        public RendererMaterial(Renderer renderer, int materialIndex = 0)
        {
            this.renderer = renderer;
            this.materialIndex = materialIndex;
        }
    }
}
