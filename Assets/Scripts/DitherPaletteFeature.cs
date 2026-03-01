using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DitherPaletteFeature : ScriptableRendererFeature
{
    class DitherPalettePass : ScriptableRenderPass
    {
        private Material material;
        private RTHandle source;

        public DitherPalettePass(Material mat)
        {
            material = mat;
        }

        public void SetTarget(RTHandle colorHandle)
        {
            source = colorHandle;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (material == null) return;

            CommandBuffer cmd = CommandBufferPool.Get("DitherPalette");

            Blitter.BlitCameraTexture(cmd, source, source, material, 0);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }

    public Material material;
    private DitherPalettePass pass;

    public override void Create()
    {
        pass = new DitherPalettePass(material);
        pass.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (material == null)
            return;

        pass.SetTarget(renderer.cameraColorTargetHandle);
        renderer.EnqueuePass(pass);
    }
}