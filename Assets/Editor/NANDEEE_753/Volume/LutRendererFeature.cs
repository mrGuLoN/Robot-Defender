using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class LutRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private Shader shader;
    private Material _material;
    private LutRenderPass _pass;

    public override void Create()
    {
        if (shader == null)
        {
            Debug.LogError("LutRendererFeature: Shader is not assigned.");
            return;
        }

        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new LutRenderPass(_material)
        {
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var volume = VolumeManager.instance.stack.GetComponent<LutVolume>();
        if (volume == null || !volume.IsActive() || _material == null)
            return;

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(_material);
    }
}