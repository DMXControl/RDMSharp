namespace RDMSharp.RDM.Device.Module;

/// <summary>The universe a device without endpoints takes from the network, in a parameter of the manufacturer (with endpoints: ENDPOINT_TO_UNIVERSE of E1.37-7).</summary>
[ModuleGroup("NetworkUniverse", "Network Universe")]
public interface IUniverseModule : IModule
{
    /// <summary>The universe as the device tells it; <c>null</c> until it is known.</summary>
    ushort? Universe { get; }
}
