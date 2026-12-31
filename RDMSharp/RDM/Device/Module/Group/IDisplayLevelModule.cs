namespace RDMSharp.RDM.Device.Module;

/// <summary>The brightness of the display: DISPLAY_LEVEL or a parameter of the manufacturer (e.g. "Display Intensity").</summary>
[ModuleGroup("DisplayLevel", "Display Level")]
public interface IDisplayLevelModule : IModule
{
    /// <summary>The brightness of the display in percent of its full brightness, whatever range the parameter has; <c>null</c> until it is known.</summary>
    double? DisplayLevelPercent { get; }
}
