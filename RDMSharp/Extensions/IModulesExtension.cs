using RDMSharp.RDM.Device.Module;
using System;
using System.Collections.Generic;

namespace RDMSharp.Extensions;

public interface IModulesExtension
{
    string Key { get; }
    EManufacturer Manufacturer { get; }

    /// <summary>The types of the modules for the parameters of a device.</summary>
    /// <param name="parameters">The parameters the device supports.</param>
    /// <param name="deviceModelId">The model: a manufacturer can use one PID for different things, depending on the model.</param>
    /// <param name="softwareVersionId">The software version, if the meaning of a PID depends on it.</param>
    /// <param name="modules">The types, each is created with <see cref="TryCreateModuleInstance"/>.</param>
    bool TryGetModules(ERDM_Parameter[] parameters, ushort deviceModelId, uint softwareVersionId, out IReadOnlyCollection<Type> modules);
    bool TryCreateModuleInstance(Type moduleType, IRDMRemoteDevice remoteDevice, out IParameterIDModule moduleInstance);
}