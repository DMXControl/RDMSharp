namespace RDMSharp.RDM.Device.Module;

/// <summary>What the device does without a DMX signal: DMX_FAIL_MODE of E1.37-1 or a parameter of the manufacturer (e.g. "DMX Loss Behavior").</summary>
[ModuleGroup("DMXFailMode", "DMX Fail Mode")]
public interface IDMXFailModeModule : IModule
{
    /// <summary>What the device does without DMX, as text (e.g. "Hold", "Scene 3"); <c>null</c> until it is known.</summary>
    string FailMode { get; }
}
