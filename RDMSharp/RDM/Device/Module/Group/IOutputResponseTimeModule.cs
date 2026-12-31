namespace RDMSharp.RDM.Device.Module;

/// <summary>How fast the output follows a new level: OUTPUT_RESPONSE_TIME of E1.37-1 or a parameter of the manufacturer (e.g. "Dimmer Speed").</summary>
[ModuleGroup("OutputResponseTime", "Output Response Time")]
public interface IOutputResponseTimeModule : ISelectionModule
{
}
