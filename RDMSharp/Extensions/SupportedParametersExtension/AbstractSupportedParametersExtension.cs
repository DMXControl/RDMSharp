using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.Extensions.SupportedParametersExtension;

public abstract class AbstractSupportedParametersExtension : ISupportedParametersExtension
{
    protected ILogger Logger;
    public abstract string Key { get; }
    public abstract EManufacturer Manufacturer { get; }
    public abstract ERDM_Parameter[] BlueprintModelParameters { get; }
    public abstract ERDM_Parameter[] BlueprintModelPersonalityParameters { get; }
    public abstract ERDM_Parameter[] ManufacturerInternalParameters { get; }

    private ConcurrentDictionary<IRDMDeviceModel, Func<ERDM_Parameter[], Task>> _handlers = new();

    protected AbstractSupportedParametersExtension()
    {
        Logger = Logging.CreateLogger(Key);
    }

    protected void registerHandler(IRDMDeviceModel deviceModel, Func<ERDM_Parameter[], Task> handler)
    {
        _handlers.TryAdd(deviceModel, handler);
    }
    protected void unregisterHandler(IRDMDeviceModel deviceModel)
    {
        _handlers.TryRemove(deviceModel, out _);
    }
    protected Func<ERDM_Parameter[], Task> getHandler(IRDMDeviceModel deviceModel)
    {
        _handlers.TryGetValue(deviceModel, out var handler);
        return handler;
    }

    public async Task RegisterAddSupportedParametersHandler(IRDMDeviceModel deviceModel, Func<ERDM_Parameter[], Task> handler)
    {
        registerHandler(deviceModel, handler);
        await registerAddSupportedParametersHandler(deviceModel, handler);
    }
    protected virtual async Task registerAddSupportedParametersHandler(IRDMDeviceModel deviceModel, Func<ERDM_Parameter[], Task> handler)
    {
        await Task.CompletedTask;
    }

    public abstract bool TryGetParameterName(ERDM_Parameter parameter, out string name);

    public abstract bool TryGetParameterUpdateTimeMilliseconds(ERDM_Parameter parameter, out int milliseconds);

    /// <inheritdoc cref="ISupportedParametersExtension.IsSensorInUse"/>
    public virtual bool IsSensorInUse(AbstractRDMDevice device, Sensor sensor) => true;

    private static readonly string[] wirelessWords = ["wireless", "radio", "crmx", "w-dmx", "wdmx"];
    private static readonly string[] signalWords = ["signal", "strength", "quality", "rssi"];

    /// <summary>
    /// The sensor tells how well a wireless signal is received, by its description (E1.20 has no sensor type for it),
    /// for <see cref="IsSensorInUse"/>.
    /// </summary>
    protected internal static bool IsWirelessSignal(Sensor sensor)
        => sensor?.Description is string description
           && wirelessWords.Any(w => description.Contains(w, StringComparison.OrdinalIgnoreCase))
           && signalWords.Any(w => description.Contains(w, StringComparison.OrdinalIgnoreCase));

    /// <summary>The device told 0 (or <c>false</c>) for the parameter; <c>false</c> as long as it told nothing, for <see cref="IsSensorInUse"/>.</summary>
    protected internal static bool IsOff(AbstractRDMDevice device, ERDM_Parameter parameter)
        => device is not null
           && device.TryGetParameterValue(parameter, out object value)
           && value is IConvertible and not string
           && Convert.ToInt64(value) == 0;
}