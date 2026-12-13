using RDMSharp.PayloadObject;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// DMX_PERSONALITY_ID (E1.37-5): a fixed ID of each personality (major and minor), the same for a personality in every
/// software version, so a console can tell a personality again even if its number changed.
/// </summary>
public sealed class DMXPersonalityIdModule : AbstractParameterIDModule
{
    private const string _moduleName = "DMXPersonalityId";
    private const string _moduleDisplayName = "DMX Personality IDs";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[] { ERDM_Parameter.DMX_PERSONALITY_ID };

    public override string DisplayName => _moduleDisplayName;

    private readonly IReadOnlyCollection<RDMPersonalityId> _generated;

    /// <summary>The IDs known so far, by personality.</summary>
    public IReadOnlyCollection<RDMPersonalityId> Ids
    {
        get
        {
            if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.DMX_PERSONALITY_ID, out object value) == true
                && value is ConcurrentDictionary<object, object> dict)
                return dict.Values.OfType<RDMPersonalityId>().OrderBy(i => i.PersonalityId).ToList().AsReadOnly();
            return _generated ?? new List<RDMPersonalityId>().AsReadOnly();
        }
    }

    /// <summary>The description of a personality (DMX_PERSONALITY_DESCRIPTION), <c>null</c> if not known.</summary>
    public string PersonalityName(byte personality)
    {
        if (ParentDevice?.GetAllParameterValues().TryGetValue(ERDM_Parameter.DMX_PERSONALITY_DESCRIPTION, out object value) == true
            && value is ConcurrentDictionary<object, object> dict && dict.TryGetValue(personality, out object description)
            && description is RDMDMXPersonalityDescription d && !string.IsNullOrWhiteSpace(d.Description))
            return d.Description;
        return null;
    }

    /// <summary>A generated device with the IDs of its personalities.</summary>
    public DMXPersonalityIdModule(params RDMPersonalityId[] ids) : base(
        _moduleName,
        _moduleParameters)
    {
        _generated = (ids ?? new RDMPersonalityId[0]).ToList().AsReadOnly();
    }
    public DMXPersonalityIdModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        var dict = new ConcurrentDictionary<object, object>();
        foreach (var id in _generated)
            dict[id.PersonalityId] = id;
        device.setParameterValue(ERDM_Parameter.DMX_PERSONALITY_ID, dict);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (parameter == ERDM_Parameter.DMX_PERSONALITY_ID)
            OnPropertyChanged(nameof(Ids));
    }
}
