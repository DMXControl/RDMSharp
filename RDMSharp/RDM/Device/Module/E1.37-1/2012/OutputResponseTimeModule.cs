using RDMSharp.PayloadObject;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>OUTPUT_RESPONSE_TIME (E1.37-1 4.8): how fast the output follows the level, selected from the settings of the device.</summary>
public sealed class OutputResponseTimeModule : AbstractSelectionParameterIDModule<RDMOutputResponseTime, RDMOutputResponseTimeDescription>, IOutputResponseTimeModule
{
    private const string _moduleName = "OutputResponseTime";
    private const string _moduleDisplayName = "Output Response Time";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.OUTPUT_RESPONSE_TIME,
        ERDM_Parameter.OUTPUT_RESPONSE_TIME_DESCRIPTION
    };

    public override string DisplayName => _moduleDisplayName;

    protected override ERDM_Parameter SelectionParameter => ERDM_Parameter.OUTPUT_RESPONSE_TIME;
    protected override ERDM_Parameter DescriptionParameter => ERDM_Parameter.OUTPUT_RESPONSE_TIME_DESCRIPTION;
    protected override string EntryName => "OutputResponseTime";

    /// <summary>The entries of a generated device, ordered by their ID; <c>null</c> on a remote device.</summary>
    public readonly IReadOnlyCollection<RDMOutputResponseTimeDescription> _generatedOutputResponseTimes = null;

    /// <param name="initialOutputResponseTimeId">The entry selected at the start.</param>
    /// <param name="outputResponseTimes">The entries, numbered from 1 without gaps.</param>
    public OutputResponseTimeModule(byte initialOutputResponseTimeId, params RDMOutputResponseTimeDescription[] outputResponseTimes) : base(
        _moduleName,
        _moduleParameters,
        initialOutputResponseTimeId,
        outputResponseTimes)
    {
        _generatedOutputResponseTimes = GeneratedDescriptions;
    }
    public OutputResponseTimeModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override byte IdOf(RDMOutputResponseTimeDescription description) => description.OutputResponseTimeId;
    protected override string TextOf(RDMOutputResponseTimeDescription description) => description.Description;
    protected override byte CurrentIdOf(RDMOutputResponseTime response) => response.CurrentResponseTimeId;
    protected override byte CountOf(RDMOutputResponseTime response) => response.ResponseTimes;
    protected override RDMOutputResponseTime CreateResponse(byte currentId, byte count) => new RDMOutputResponseTime(currentId, count);

    /// <summary>Selects the entry; on a remote device <c>true</c> when the device accepted it.</summary>
    /// <exception cref="System.ArgumentOutOfRangeException">The device has no such entry.</exception>
    public Task<bool> SetOutputResponseTime(byte outputResponseTimeId) => SelectAsync(outputResponseTimeId);
}
