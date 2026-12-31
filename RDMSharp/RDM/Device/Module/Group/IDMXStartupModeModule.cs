namespace RDMSharp.RDM.Device.Module;

/// <summary>What the device does after it is switched on: DMX_STARTUP_MODE of E1.37-1 or a parameter of the manufacturer (e.g. "Startup Mode").</summary>
[ModuleGroup("DMXStartupMode", "DMX Startup Mode")]
public interface IDMXStartupModeModule : IModule
{
    /// <summary>What the device does after it is switched on, as text; <c>null</c> until it is known.</summary>
    string StartupMode { get; }
}
