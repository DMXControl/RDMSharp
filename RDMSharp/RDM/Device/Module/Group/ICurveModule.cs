namespace RDMSharp.RDM.Device.Module;

/// <summary>The curve of the dimmer: CURVE of E1.37-1 or a parameter of the manufacturer (e.g. "Dimmer Curve").</summary>
[ModuleGroup("Curve", "Dimmer Curve")]
public interface ICurveModule : ISelectionModule
{
}
