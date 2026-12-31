namespace RDMSharp.RDM.Device.Module;

/// <summary>The orientation of the display: DISPLAY_INVERT or a parameter of the manufacturer (e.g. "Display Orientation").</summary>
[ModuleGroup("DisplayInvert", "Display Invert")]
public interface IDisplayInvertModule : IModule
{
    /// <summary>The orientation of the display; <c>null</c> until it is known.</summary>
    ERDM_DisplayInvert? DisplayInvert { get; }
}
