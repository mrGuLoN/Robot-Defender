using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

public class LutRenderPass : ScriptableRenderPass
{
    private readonly Material _material;
    private LutVolume _volume;

    public LutRenderPass(Material material)
    {
        _material = material;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        _volume = VolumeManager.instance.stack.GetComponent<LutVolume>();
        if (_volume == null || !_volume.IsActive()) return;

        var resourceData = frameData.Get<UniversalResourceData>();
        var source = resourceData.activeColorTexture;
       
        var desc = renderGraph.GetTextureDesc(source);
        desc.name = "_LutTempTarget";
        desc.clearBuffer = false;
        desc.depthBufferBits = 0;
        var destination = renderGraph.CreateTexture(desc);

        if (_volume.use3D.value && _volume.lut3DTexture.value != null)
        {
            _material.SetTexture("_Lut3D", _volume.lut3DTexture.value);
            _material.SetFloat("_Use3D", 1f);
        }
        else
        {
            _material.SetTexture("_Lut2D", _volume.lutTexture.value);
            _material.SetFloat("_Use3D", 0f);
        }

        _material.SetFloat("_Contribution", _volume.contribution.value);
        _material.SetFloat("_LutSize", _volume.lutSize.value);

        var blitParams = new RenderGraphUtils.BlitMaterialParameters(source, destination, _material, 0);
        renderGraph.AddBlitPass(blitParams, "LUT Blit to Temp");

       
        renderGraph.AddBlitPass(
            destination,
            source,
            Vector2.one,        
            Vector2.zero,      
            passName: "LUT Blit Back");
    }
}