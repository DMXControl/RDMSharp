using RDMSharp.PayloadObject;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// The dimmer of E1.37-1: DIMMER_INFO (the limits of the levels, the resolution, split levels), MINIMUM_LEVEL and MAXIMUM_LEVEL.
/// <list type="bullet">
/// <item>A device can support a part of them only (e.g. DIMMER_INFO and MAXIMUM_LEVEL): the value of a parameter it does not
/// support stays <c>null</c>.</item>
/// <item>The levels are 16-bit values, the limits are inclusive. A device with a <see cref="RDMDimmerInfo.LevelsResolution"/> of
/// fewer than 16 bits uses the most significant bits: a generated device truncates the lower bits of a SET, so a GET returns them
/// as 0 (E1.37-1 4.2).</item>
/// <item>On a generated device a SET outside the limits is answered with DATA_OUT_OF_RANGE. Without split levels the decreasing
/// minimum is the increasing one.</item>
/// </list>
/// </summary>
public sealed class DimmerModule : AbstractParameterIDModule
{
    private const string _moduleName = "Dimmer";
    private const string _moduleDisplayName = "Dimmer";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.DIMMER_INFO,
        ERDM_Parameter.MINIMUM_LEVEL,
        ERDM_Parameter.MAXIMUM_LEVEL
    };

    public override string DisplayName => _moduleDisplayName;

    private readonly RDMDimmerInfo _generatedInfo;
    private readonly RDMMinimumLevel _initialMinimumLevel;
    private readonly ushort _initialMaximumLevel;

    /// <summary>The limits and the resolution of the levels, <c>null</c> until known.</summary>
    public RDMDimmerInfo Info => valueOf(ERDM_Parameter.DIMMER_INFO) as RDMDimmerInfo ?? _generatedInfo;

    /// <summary>The minimum level, increasing and decreasing, and whether the output stays on below it; <c>null</c> until known.</summary>
    public RDMMinimumLevel MinimumLevel => valueOf(ERDM_Parameter.MINIMUM_LEVEL) as RDMMinimumLevel;

    /// <summary>The maximum level, <c>null</c> until known.</summary>
    public ushort? MaximumLevel
    {
        get
        {
            object value = valueOf(ERDM_Parameter.MAXIMUM_LEVEL);
            if (value is ushort level)
                return level;
            if (value is IConvertible convertible)
            {
                try
                {
                    return Convert.ToUInt16(convertible, CultureInfo.InvariantCulture);
                }
                catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
                {
                }
            }
            return null;
        }
    }

    /// <param name="info">The limits and the resolution of the levels.</param>
    /// <param name="minimumLevel">The initial minimum level, the lower limit if <c>null</c>.</param>
    /// <param name="maximumLevel">The initial maximum level, the upper limit if <c>null</c>.</param>
    public DimmerModule(RDMDimmerInfo info, RDMMinimumLevel minimumLevel = null, ushort? maximumLevel = null) : base(
        _moduleName,
        _moduleParameters)
    {
        _generatedInfo = info ?? throw new ArgumentNullException(nameof(info));
        _initialMinimumLevel = toResolution(info, normalize(info, minimumLevel ?? new RDMMinimumLevel(info.MinimumLevelLowerLimit, info.MinimumLevelLowerLimit, false)));
        _initialMaximumLevel = toResolution(info, maximumLevel ?? info.MaximumLevelUpperLimit);
        if (!IsValidMinimumLevel(info, _initialMinimumLevel))
            throw new ArgumentOutOfRangeException(nameof(minimumLevel), $"The minimum level has to be between {info.MinimumLevelLowerLimit} and {info.MinimumLevelUpperLimit}");
        if (!IsValidMaximumLevel(info, _initialMaximumLevel))
            throw new ArgumentOutOfRangeException(nameof(maximumLevel), $"The maximum level has to be between {info.MaximumLevelLowerLimit} and {info.MaximumLevelUpperLimit}");
    }
    public DimmerModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>Both minimum levels are within the limits of <paramref name="info"/>.</summary>
    public static bool IsValidMinimumLevel(RDMDimmerInfo info, RDMMinimumLevel level)
        => level is not null
        && inRange(level.MinimumLevelIncrease, info.MinimumLevelLowerLimit, info.MinimumLevelUpperLimit)
        && inRange(level.MinimumLevelDecrease, info.MinimumLevelLowerLimit, info.MinimumLevelUpperLimit);

    /// <summary>The maximum level is within the limits of <paramref name="info"/>.</summary>
    public static bool IsValidMaximumLevel(RDMDimmerInfo info, ushort level)
        => inRange(level, info.MaximumLevelLowerLimit, info.MaximumLevelUpperLimit);

    private static bool inRange(ushort value, ushort lower, ushort upper) => value >= lower && value <= upper;

    /// <summary>Without split levels the decreasing minimum is the increasing one.</summary>
    private static RDMMinimumLevel normalize(RDMDimmerInfo info, RDMMinimumLevel level)
    {
        if (info.MinimumLevelSplitLevelsSupported || level.MinimumLevelDecrease == level.MinimumLevelIncrease)
            return level;
        return new RDMMinimumLevel(level.MinimumLevelIncrease, level.MinimumLevelIncrease, level.OnBelowMinimum);
    }

    /// <summary>
    /// E1.37-1 4.2: a device that uses fewer than 16 bits of a level uses the most significant bits, the lower bits of a SET are
    /// truncated and a GET pads them with 0.
    /// </summary>
    private static ushort toResolution(RDMDimmerInfo info, ushort level)
    {
        int unusedBits = 16 - Math.Clamp((int)info.LevelsResolution, 1, 16);
        return (ushort)(level & (0xFFFF << unusedBits));
    }
    private static RDMMinimumLevel toResolution(RDMDimmerInfo info, RDMMinimumLevel level)
    {
        ushort increase = toResolution(info, level.MinimumLevelIncrease);
        ushort decrease = toResolution(info, level.MinimumLevelDecrease);
        if (increase == level.MinimumLevelIncrease && decrease == level.MinimumLevelDecrease)
            return level;
        return new RDMMinimumLevel(increase, decrease, level.OnBelowMinimum);
    }

    private object valueOf(ERDM_Parameter parameter)
    {
        if (ParentDevice is null)
            return null;
        return ParentDevice.GetAllParameterValues().TryGetValue(parameter, out object value) ? value : null;
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        device.setParameterValue(ERDM_Parameter.DIMMER_INFO, _generatedInfo);
        device.setParameterValue(ERDM_Parameter.MINIMUM_LEVEL, _initialMinimumLevel);
        device.setParameterValue(ERDM_Parameter.MAXIMUM_LEVEL, _initialMaximumLevel);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.DIMMER_INFO:
                OnPropertyChanged(nameof(Info));
                break;
            case ERDM_Parameter.MINIMUM_LEVEL:
                OnPropertyChanged(nameof(MinimumLevel));
                break;
            case ERDM_Parameter.MAXIMUM_LEVEL:
                OnPropertyChanged(nameof(MaximumLevel));
                break;
        }
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (command == ERDM_Command.SET_COMMAND && (parameter == ERDM_Parameter.MINIMUM_LEVEL || parameter == ERDM_Parameter.MAXIMUM_LEVEL))
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        var info = Info;
        switch (message.Parameter)
        {
            case ERDM_Parameter.MINIMUM_LEVEL:
                if (message.Value is not RDMMinimumLevel minimum)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                minimum = toResolution(info, normalize(info, minimum));
                if (!IsValidMinimumLevel(info, minimum))
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.MINIMUM_LEVEL, minimum);
                return response(message);

            case ERDM_Parameter.MAXIMUM_LEVEL:
                if (message.Value is not IConvertible convertible)
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                ushort maximum;
                try
                {
                    maximum = Convert.ToUInt16(convertible, CultureInfo.InvariantCulture);
                }
                catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
                {
                    return response(message, ERDM_NackReason.FORMAT_ERROR);
                }
                maximum = toResolution(info, maximum);
                if (!IsValidMaximumLevel(info, maximum))
                    return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.MAXIMUM_LEVEL, maximum);
                return response(message);
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.DestUID = request.SourceUID;
        message.SourceUID = request.DestUID;
        message.Parameter = request.Parameter;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        return message;
    }

    /// <summary>Sets the minimum level; without split levels <paramref name="decreasing"/> is the increasing one.</summary>
    public async Task<bool> SetMinimumLevel(ushort increasing, ushort decreasing, bool onBelowMinimum)
    {
        var level = new RDMMinimumLevel(increasing, decreasing, onBelowMinimum);
        if (Info is RDMDimmerInfo info)
        {
            level = normalize(info, level);
            // the remote device truncates itself, it gets the level as given
            if (ParentGeneratedDevice is not null)
                level = toResolution(info, level);
            if (!IsValidMinimumLevel(info, level))
                throw new ArgumentOutOfRangeException(nameof(increasing), $"The minimum level has to be between {info.MinimumLevelLowerLimit} and {info.MinimumLevelUpperLimit}");
        }
        if (ParentGeneratedDevice is not null)
        {
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.MINIMUM_LEVEL, level);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.MINIMUM_LEVEL, level);
        return false;
    }

    public async Task<bool> SetMaximumLevel(ushort level)
    {
        if (ParentGeneratedDevice is not null && Info is RDMDimmerInfo resolution)
            level = toResolution(resolution, level);
        if (Info is RDMDimmerInfo info && !IsValidMaximumLevel(info, level))
            throw new ArgumentOutOfRangeException(nameof(level), $"The maximum level has to be between {info.MaximumLevelLowerLimit} and {info.MaximumLevelUpperLimit}");
        if (ParentGeneratedDevice is not null)
        {
            ParentGeneratedDevice.setParameterValue(ERDM_Parameter.MAXIMUM_LEVEL, level);
            return true;
        }
        if (ParentRemoteDevice is not null)
            return await ParentRemoteDevice.SetParameter(ERDM_Parameter.MAXIMUM_LEVEL, level);
        return false;
    }
}
