using RDMSharp.PayloadObject;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>MODULATION_FREQUENCY (E1.37-1 4.10): the PWM or similar frequency, selected from the settings of the device.</summary>
public sealed class ModulationFrequencyModule : AbstractSelectionParameterIDModule<RDMModulationFrequency, RDMModulationFrequencyDescription>
{
    private const string _moduleName = "ModulationFrequency";
    private const string _moduleDisplayName = "Modulation Frequency";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.MODULATION_FREQUENCY,
        ERDM_Parameter.MODULATION_FREQUENCY_DESCRIPTION
    };

    public override string DisplayName => _moduleDisplayName;

    protected override ERDM_Parameter SelectionParameter => ERDM_Parameter.MODULATION_FREQUENCY;
    protected override ERDM_Parameter DescriptionParameter => ERDM_Parameter.MODULATION_FREQUENCY_DESCRIPTION;
    protected override string EntryName => "ModulationFrequency";

    /// <summary>The entries of a generated device, ordered by their ID; <c>null</c> on a remote device.</summary>
    public readonly IReadOnlyCollection<RDMModulationFrequencyDescription> _generatedModulationFrequencys = null;

    /// <param name="initialModulationFrequencyId">The entry selected at the start.</param>
    /// <param name="ModulationFrequencys">The entries, numbered from 1 without gaps.</param>
    public ModulationFrequencyModule(byte initialModulationFrequencyId, params RDMModulationFrequencyDescription[] ModulationFrequencys) : base(
        _moduleName,
        _moduleParameters,
        initialModulationFrequencyId,
        ModulationFrequencys)
    {
        _generatedModulationFrequencys = GeneratedDescriptions;
    }
    public ModulationFrequencyModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override byte IdOf(RDMModulationFrequencyDescription description) => description.ModulationFrequencyId;
    protected override string TextOf(RDMModulationFrequencyDescription description) => description.Description;
    protected override byte CurrentIdOf(RDMModulationFrequency response) => response.ModulationFrequencyId;
    protected override byte CountOf(RDMModulationFrequency response) => response.ModulationFrequencys;
    protected override RDMModulationFrequency CreateResponse(byte currentId, byte count) => new RDMModulationFrequency(currentId, count);

    /// <summary>Selects the entry; on a remote device <c>true</c> when the device accepted it.</summary>
    /// <exception cref="System.ArgumentOutOfRangeException">The device has no such entry.</exception>
    public Task<bool> SetModulationFrequency(byte modulationFrequencyId) => SelectAsync(modulationFrequencyId);
}
