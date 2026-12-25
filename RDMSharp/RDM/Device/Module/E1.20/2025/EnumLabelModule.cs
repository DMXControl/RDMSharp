using RDMSharp.PayloadObject;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// ENUM_LABEL (E1.20-2025): the labels of the values of a parameter that PARAMETER_DESCRIPTION describes with the data type ENUMERATION.
/// The model of a remote device asks for them with the descriptions and gives the define the labels (a choice instead of a number).
/// </summary>
public sealed class EnumLabelModule : AbstractParameterIDModule
{
    private const string _moduleName = "EnumLabel";
    private const string _moduleDisplayName = "Enum Labels";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.ENUM_LABEL };

    public override string DisplayName => _moduleDisplayName;

    private readonly ConcurrentDictionary<ushort, IReadOnlyDictionary<uint, string>> labels = new ConcurrentDictionary<ushort, IReadOnlyDictionary<uint, string>>();

    /// <summary>The labels by PID and value: those of the generated device, or those read by the model of the remote device.</summary>
    public IReadOnlyDictionary<ushort, IReadOnlyDictionary<uint, string>> Labels
        => ParentRemoteDevice?.DeviceModel?.EnumLabels ?? labels;

    /// <summary>A generated device with the labels of its ENUMERATION parameters by PID and value.</summary>
    public EnumLabelModule(IReadOnlyDictionary<ushort, IReadOnlyDictionary<uint, string>> labels) : base(
        _moduleName,
        _moduleParameters)
    {
        foreach (var l in labels ?? new Dictionary<ushort, IReadOnlyDictionary<uint, string>>())
            this.labels[l.Key] = new SortedDictionary<uint, string>(l.Value.ToDictionary(p => p.Key, p => p.Value));
    }
    public EnumLabelModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    /// <summary>Reads one label from the device; <c>null</c> if it has none for the value.</summary>
    public async Task<RDMEnumLabel> Request(ushort pid, uint index)
    {
        if (ParentRemoteDevice is null)
            return labels.TryGetValue(pid, out var known) && known.TryGetValue(index, out string text)
                ? new RDMEnumLabel(pid, index, known.Keys.Max(), text) : null;
        var answer = await ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.ENUM_LABEL, new GetEnumLabelRequest(pid, index));
        return answer as RDMEnumLabel;
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is not null && parameter == ERDM_Parameter.ENUM_LABEL && command == ERDM_Command.GET_COMMAND)
            return true;
        return base.IsHandlingParameter(parameter, command);
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if (message.Parameter == ERDM_Parameter.ENUM_LABEL && message.Command == ERDM_Command.GET_COMMAND)
        {
            if (message.PDL != GetEnumLabelRequest.PDL || message.Value is not GetEnumLabelRequest request)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!labels.TryGetValue(request.Pid, out var known) || !known.TryGetValue(request.EnumIndex, out string text))
                return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
            var answer = response(message);
            answer.ParameterData = new RDMEnumLabel(request.Pid, request.EnumIndex, known.Keys.Max(), text).ToPayloadData();
            return answer;
        }
        return base.handleRequest(message);
    }

    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.SourceUID = request.DestUID;
        message.DestUID = request.SourceUID;
        message.SubDevice = request.SubDevice;
        message.Command = request.Command | ERDM_Command.RESPONSE;
        message.Parameter = request.Parameter;
        return message;
    }
}
