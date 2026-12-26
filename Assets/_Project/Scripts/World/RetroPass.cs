using UnityEngine;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht
{
    /// <summary>
    /// Der Retro-Filter über dem fertigen Bild (nach DLSS/FSR, sonst würde der das Muster wieder glattbügeln):
    /// verlaufende Farben und zitternde Zeilen wie vom Band, oder grobe Pixel mit Punktraster wie auf der PS1.
    /// </summary>
    public class RetroPass : ScriptableRenderPass
    {
        public readonly Material material;

        public RetroPass(Material material)
        {
            this.material = material;
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph graph, UnityEngine.Rendering.ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            var source = resources.activeColorTexture;
            var description = graph.GetTextureDesc(source);
            description.name = "_RetroColor";
            description.clearBuffer = false;
            var target = graph.CreateTexture(description);
            graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, target, material, 0), "Retro-Filter");
            resources.cameraColor = target;
        }
    }
}
