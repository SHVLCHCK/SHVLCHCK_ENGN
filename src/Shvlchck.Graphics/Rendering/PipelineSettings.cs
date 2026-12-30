// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What makes one of the engine's pipelines different from the others.</summary>
/// <param name="VertexShader">The name of the HLSL file that places things, without its extension.</param>
/// <param name="FragmentShader">The name of the HLSL file that colors things, without its extension.</param>
internal readonly record struct PipelineSettings(string VertexShader, string FragmentShader)
{
    /// <summary>How many <c>cbuffer</c> blocks the vertex shader has.</summary>
    public uint VertexUniformBufferCount { get; init; }

    /// <summary>How many textures the vertex shader reads.</summary>
    public uint VertexSamplerCount { get; init; }

    /// <summary>How many <c>cbuffer</c> blocks the fragment shader has.</summary>
    public uint FragmentUniformBufferCount { get; init; }

    /// <summary>How many textures the fragment shader reads.</summary>
    public uint SamplerCount { get; init; }

    /// <summary>The kind of pixels in the picture, or null to draw only depth.</summary>
    public SdlGpuTextureFormat? ColorFormat { get; init; }

    /// <summary>True to draw on two pictures of the same kind at once.</summary>
    public bool HasSecondPicture { get; init; }

    /// <summary>The kind of depth, or <see cref="SdlGpuTextureFormat.Invalid"/> for a pass that keeps none.</summary>
    public SdlGpuTextureFormat DepthFormat { get; init; }

    /// <summary>How many samples the picture and its depth keep for each pixel.</summary>
    public SdlGpuSampleCount SampleCount { get; init; }

    /// <summary>True for things that are mixed with what is behind them, and that hide nothing.</summary>
    public bool IsSeeThrough { get; init; }

    /// <summary>True for what replaces the picture behind it, but leaves room for things that come later and are farther away.</summary>
    public bool HidesNothing { get; init; }

    /// <summary>True to add the colors to what is there already, as light does.</summary>
    public bool AddsUp { get; init; }

    /// <summary>True for what is drawn before everything else and is farther away than anything.</summary>
    public bool IsBehindEverything { get; init; }

    /// <summary>True for what is drawn wherever it is on the picture, whatever is in front of it.</summary>
    public bool IgnoresDepth { get; init; }

    /// <summary>True for what is drawn only where something solid is in front of it.</summary>
    public bool ShowsOnlyWhatIsHidden { get; init; }

    /// <summary>True to leave out the triangles that are seen from behind.</summary>
    public bool HidesBacks { get; init; }

    /// <summary>True to leave out the triangles that are seen from the front.</summary>
    public bool HidesFronts { get; init; }

    /// <summary>
    /// True to keep what is nearer or farther than the picture reaches, at the nearest or farthest depth. False cuts it off.
    /// </summary>
    public bool KeepsWhatIsOutOfReach { get; init; }
}
