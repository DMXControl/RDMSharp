using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>A number a manufacturer has in a parameter of its own, whatever size the parameter has.</summary>
public interface INumberModule : IParameterIDModule
{
    string DisplayName { get; }
    /// <summary>The number of the device, <c>null</c> until it is known.</summary>
    uint? Number { get; }
    uint MinNumber { get; }
    uint MaxNumber { get; }
    /// <summary>Sends the number to the device; <c>true</c> when the device accepted it.</summary>
    Task<bool> SetNumberAsync(uint number);
}
