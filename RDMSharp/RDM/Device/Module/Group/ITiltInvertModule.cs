namespace RDMSharp.RDM.Device.Module;

/// <summary>The direction of the tilt movement: TILT_INVERT or a parameter of the manufacturer.</summary>
[ModuleGroup("TiltInvert", "Tilt Invert")]
public interface ITiltInvertModule : IModule
{
    /// <summary>The tilt movement is inverted; <c>null</c> until it is known.</summary>
    bool? TiltInvert { get; }
}
