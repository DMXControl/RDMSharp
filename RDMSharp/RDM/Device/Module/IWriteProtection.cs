using RDMSharp;

namespace RDMSharp.RDM.Device.Module;

/// <summary>A module that can forbid SET commands of other parameters (e.g. a lock state).</summary>
public interface IWriteProtection
{
    /// <summary>Whether a SET of <paramref name="parameter"/> is refused with WRITE_PROTECT now.</summary>
    bool IsWriteProtected(ERDM_Parameter parameter);
}
