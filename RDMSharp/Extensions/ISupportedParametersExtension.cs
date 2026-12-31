using System;
using System.Threading.Tasks;

namespace RDMSharp.Extensions;

public interface ISupportedParametersExtension
{
    string Key { get; }
    EManufacturer Manufacturer { get; }

    ERDM_Parameter[] BlueprintModelParameters { get; }
    ERDM_Parameter[] BlueprintModelPersonalityParameters { get; }
    ERDM_Parameter[] ManufacturerInternalParameters { get; }

    Task RegisterAddSupportedParametersHandler(IRDMDeviceModel deviceModel, Func<ERDM_Parameter[], Task> handler);

    bool TryGetParameterName(ERDM_Parameter parameter, out string name);
    bool TryGetParameterUpdateTimeMilliseconds(ERDM_Parameter parameter, out int milliseconds);

    /// <summary>
    /// <c>false</c> while the device does not use what the sensor measures, e.g. the signal of its wireless receiver while it takes its
    /// DMX from the cable: the value then says nothing about the state of the device. <c>true</c> as long as this is not known.
    /// </summary>
    bool IsSensorInUse(AbstractRDMDevice device, Sensor sensor) => true;
}