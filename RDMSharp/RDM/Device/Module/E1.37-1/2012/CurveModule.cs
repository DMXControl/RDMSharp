using RDMSharp.PayloadObject;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>CURVE (E1.37-1 4.6): the dimmer curve, selected from the curves of the device.</summary>
public sealed class CurveModule : AbstractSelectionParameterIDModule<RDMCurve, RDMCurveDescription>, ICurveModule
{
    private const string _moduleName = "Curve";
    private const string _moduleDisplayName = "Curve";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.CURVE,
        ERDM_Parameter.CURVE_DESCRIPTION
    };

    public override string DisplayName => _moduleDisplayName;

    protected override ERDM_Parameter SelectionParameter => ERDM_Parameter.CURVE;
    protected override ERDM_Parameter DescriptionParameter => ERDM_Parameter.CURVE_DESCRIPTION;
    protected override string EntryName => "Curve";

    /// <summary>The entries of a generated device, ordered by their ID; <c>null</c> on a remote device.</summary>
    public readonly IReadOnlyCollection<RDMCurveDescription> _generatedCurves = null;

    /// <param name="initialCurveId">The entry selected at the start.</param>
    /// <param name="curves">The entries, numbered from 1 without gaps.</param>
    public CurveModule(byte initialCurveId, params RDMCurveDescription[] curves) : base(
        _moduleName,
        _moduleParameters,
        initialCurveId,
        curves)
    {
        _generatedCurves = GeneratedDescriptions;
    }
    public CurveModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override byte IdOf(RDMCurveDescription description) => description.CurveId;
    protected override string TextOf(RDMCurveDescription description) => description.Description;
    protected override byte CurrentIdOf(RDMCurve response) => response.CurrentCurveId;
    protected override byte CountOf(RDMCurve response) => response.Curves;
    protected override RDMCurve CreateResponse(byte currentId, byte count) => new RDMCurve(currentId, count);

    /// <summary>Selects the entry; on a remote device <c>true</c> when the device accepted it.</summary>
    /// <exception cref="System.ArgumentOutOfRangeException">The device has no such entry.</exception>
    public Task<bool> SetCurve(byte curveId) => SelectAsync(curveId);
}
