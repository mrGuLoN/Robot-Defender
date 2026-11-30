using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable, VolumeComponentMenu("Post-processing/Custom/LUT Color Grading")]
public class LutVolume : VolumeComponent, IPostProcessComponent
{
    [Tooltip("2D LUT strip (width = size*size, height = size)")]
    public TextureParameter lutTexture = new TextureParameter(null);

    [Tooltip("Optional 3D LUT texture")]
    public Texture3DParameter lut3DTexture = new Texture3DParameter(null);

    [Tooltip("Use 3D LUT instead of 2D strip")]
    public BoolParameter use3D = new BoolParameter(false);

    [Range(0f, 1f)]
    [Tooltip("Blend between original color and LUT result")]
    public ClampedFloatParameter contribution = new ClampedFloatParameter(1f, 0f, 1f);

    [Tooltip("LUT size (e.g. 32 for 32x32x32)")]
    public ClampedIntParameter lutSize = new ClampedIntParameter(32, 16, 64);

    public bool IsActive() => (use3D.value ? lut3DTexture.value != null : lutTexture.value != null);
    public bool IsTileCompatible() => false;
}