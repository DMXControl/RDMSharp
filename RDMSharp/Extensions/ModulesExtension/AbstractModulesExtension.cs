using Microsoft.Extensions.Logging;
using RDMSharp.RDM.Device.Module;
using System;
using System.Collections.Generic;

namespace RDMSharp.Extensions.ModulesExtension;

public abstract class AbstractModulesExtension : IModulesExtension
{
    protected ILogger Logger;
    public abstract string Key { get; }
    public abstract EManufacturer Manufacturer { get; }

    public AbstractModulesExtension()
    {
        Logger = Logging.CreateLogger(this.Key);
    }

    public abstract bool TryGetModules(ERDM_Parameter[] parameters, ushort deviceModelId, uint softwareVersionId, out IReadOnlyCollection<Type> modules);

    public virtual bool TryCreateModuleInstance(Type moduleType, IRDMRemoteDevice remoteDevice, out IParameterIDModule moduleInstance)
    {
        try
        {
            moduleInstance = Activator.CreateInstance(moduleType, remoteDevice) as IParameterIDModule
                ?? throw new InvalidOperationException($"Could not create instance of module type '{moduleType.FullName}'");
            // a serial number from the UID of a device whose UID has none (another model, ...FFFF): no module, no empty place
            if (moduleInstance is AbstractUidSerialNumberModule { SerialNumber: null } withoutSerial)
            {
                withoutSerial.Dispose();
                moduleInstance = null;
                return false;
            }
            // the texts of the choices come from the define: on a model without a define (what the numbers mean there is not known) there is nothing to choose
            if (moduleInstance is AbstractChoiceModule { IdDescriptionPair.Count: 0 } withoutChoices)
            {
                withoutChoices.Dispose();
                moduleInstance = null;
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error creating module instance of type '{ModuleType}'", moduleType.FullName);
            moduleInstance = null;
            return false;
        }
    }
}
