namespace RDMSharp.RDM.Device.Module;

/// <summary>The lock of the display and the keys: LOCK_STATE of E1.37-1 or a parameter of the manufacturer (e.g. "Display Lock").</summary>
[ModuleGroup("Lock", "Lock")]
public interface ILockModule : IModule
{
    /// <summary>The device is locked (also only a part of it); <c>null</c> until it is known.</summary>
    bool? IsLocked { get; }
}
