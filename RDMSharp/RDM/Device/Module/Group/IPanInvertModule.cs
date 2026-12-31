namespace RDMSharp.RDM.Device.Module;

/// <summary>The direction of the pan movement: PAN_INVERT or a parameter of the manufacturer.</summary>
[ModuleGroup("PanInvert", "Pan Invert")]
public interface IPanInvertModule : IModule
{
    /// <summary>The pan movement is inverted; <c>null</c> until it is known.</summary>
    bool? PanInvert { get; }
}
