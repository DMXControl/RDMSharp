using System.Collections.Concurrent;
using System.ComponentModel;

namespace RDMSharp.RDM.Device;

public class SupportedParameterMetadata : INotifyPropertyChanged
{
    public readonly ERDM_Parameter Parameter;
    public readonly bool IsNonBlueprint;
    public readonly bool IsBlueprintModel;
    public readonly bool IsBlueprintModelPersonality;

    public readonly bool IsManufacturerInternal;

    public event PropertyChangedEventHandler PropertyChanged;

    private bool _isSupported = true;
    public bool IsSupported
    {
        get
        {
            return _isSupported;
        }
        private set
        {
            if (_isSupported == value)
                return;
            _isSupported = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSupported)));
        }
    }
    private readonly ConcurrentDictionary<UID, int> silentReports = new();
    private bool _isSilent;
    /// <summary>
    /// The devices of the model do not answer this parameter while they answer everything else: a faulty implementation ignores a parameter it does not
    /// support instead of a NACK with UNKNOWN_PID. It is only set when it is confirmed (a second device of the model did not answer, or the same device
    /// the second time), because a device that is too busy drops requests as well. It is withdrawn as soon as a device answers the parameter.
    /// </summary>
    public bool IsSilent
    {
        get
        {
            return _isSilent;
        }
        private set
        {
            if (_isSilent == value)
                return;
            _isSilent = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSilent)));
        }
    }
    internal void ReportSilent(UID uid)
    {
        int reports = silentReports.AddOrUpdate(uid, 1, (_, count) => count + 1);
        if (silentReports.Count >= 2 || reports >= 2)
            IsSilent = true;
    }
    /// <summary>A GET of the parameter was answered: the device supports GET, whatever a NACK of another request says.</summary>
    private volatile bool getAnswered;

    internal void ReportAnswered(bool get = false)
    {
        if (get && !getAnswered)
        {
            getAnswered = true;
            // a NACK UNSUPPORTED_COMMAND_CLASS before (e.g. for an index the device does not have) did not mean GET
            if (UnsupportedCommandClasses.HasFlag(ERDM_CommandClass.GET))
                UnsupportedCommandClasses &= ~ERDM_CommandClass.GET;
        }
        // called for every answer: nothing to do for almost all of them
        if (silentReports.IsEmpty && !IsSilent)
            return;
        silentReports.Clear();
        IsSilent = false;
    }

    private ERDM_CommandClass _unsupportedCommandClasses = ERDM_CommandClass.NONE;
    public ERDM_CommandClass UnsupportedCommandClasses
    {
        get
        {
            return _unsupportedCommandClasses;
        }
        private set
        {
            if (_unsupportedCommandClasses == value)
                return;
            _unsupportedCommandClasses = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UnsupportedCommandClasses)));
        }
    }

    public bool IsManufacturerSpecific
    {
        get
        {
            return ((int)Parameter & 0x8000) != 0;
        }
    }

    private object _parameterDescription = null;
    public object ParameterDescription
    {
        get
        {
            return _parameterDescription;
        }
        private set
        {
            if (_parameterDescription is not null)
                return;
            _parameterDescription = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ParameterDescription)));
        }
    }

    private string _name = null;
    public string Name
    {
        get
        {
            return _name;
        }
        private set
        {
            if (_name is not null)
                return;
            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    private int? _parameterUpdateTimeMilliseconds = null;
    public int ParameterUpdateTimeMilliseconds
    {
        get
        {
            return _parameterUpdateTimeMilliseconds ?? -1;
        }
        internal set
        {
            if (_parameterUpdateTimeMilliseconds.HasValue)
                return;
            _parameterUpdateTimeMilliseconds = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ParameterUpdateTimeMilliseconds)));
        }
    }

    private readonly ConcurrentDictionary<int, ERDM_NackReason> NackReasons = new();

    private SupportedParameterMetadata(
        in ERDM_Parameter parameter,
        in bool blueprintModel = false,
        in bool blueprintModelPersonality = false,
        in bool manufacturerInternal = false)
    {
        Parameter = parameter;
        IsBlueprintModel = blueprintModel;
        IsBlueprintModelPersonality = blueprintModelPersonality;
        IsNonBlueprint = !blueprintModel && !blueprintModelPersonality;
        IsManufacturerInternal = manufacturerInternal;
    }

    public static SupportedParameterMetadata Create(
        in ERDM_Parameter parameter,
        in bool manufacturerInternal = false)
    {
        return new SupportedParameterMetadata(parameter, manufacturerInternal: manufacturerInternal);
    }
    public static SupportedParameterMetadata CreateBlueprintModel(
        in ERDM_Parameter parameter,
        in bool manufacturerInternal = false)
    {
        return new SupportedParameterMetadata(parameter, blueprintModel: true, manufacturerInternal: manufacturerInternal);
    }
    public static SupportedParameterMetadata CreateBlueprintModelPersonality(
        in ERDM_Parameter parameter,
        in bool manufacturerInternal = false)
    {
        return new SupportedParameterMetadata(parameter, blueprintModelPersonality: true, manufacturerInternal: manufacturerInternal);
    }

    internal void HandleNack(RDMMessage message)
    {
        if (message.NackReason.HasValue)
        {
            NackReasons.TryAdd(NackReasons.Count, message.NackReason.Value);
            switch (message.NackReason.Value)
            {
                case ERDM_NackReason.UNKNOWN_PID:
                    this.IsSupported = false;
                    break;
                case ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS:
                    // devices answer an index they do not have with it too (GLP FR-1, CURVE_DESCRIPTION): after an answered GET it is not GET
                    if (message.Command == ERDM_Command.GET_COMMAND_RESPONSE && !getAnswered)
                        this.UnsupportedCommandClasses |= ERDM_CommandClass.GET;
                    if (message.Command == ERDM_Command.SET_COMMAND_RESPONSE)
                        this.UnsupportedCommandClasses |= ERDM_CommandClass.SET;
                    break;
            }
        }
    }

    /// <summary>
    /// The commands the device says it supports for the parameter (SUPPORTED_PARAMETERS_ENHANCED, E1.20-2025): the others are taken as
    /// not supported before the device is asked. What a NACK showed before stays.
    /// </summary>
    internal void SetSupportedCommands(bool get, bool set)
    {
        UnsupportedCommandClasses |= (get ? ERDM_CommandClass.NONE : ERDM_CommandClass.GET) | (set ? ERDM_CommandClass.NONE : ERDM_CommandClass.SET);
    }

    /// <summary>The device answers a GET of the parameter packed into PACKED_PID_SUB (SUPPORTED_PARAMETERS_ENHANCED, E1.20-2025).</summary>
    public bool PackedSubGetSupported { get; private set; }
    /// <summary>The device answers a GET of the parameter packed into PACKED_PID_INDEX (SUPPORTED_PARAMETERS_ENHANCED, E1.20-2025).</summary>
    public bool PackedIndexGetSupported { get; private set; }
    internal void SetPackedSupport(bool subGet, bool indexGet)
    {
        PackedSubGetSupported = subGet;
        PackedIndexGetSupported = indexGet;
    }

    internal void SetParameterDescription(object parameterDescription)
    {
        ParameterDescription = parameterDescription;
    }

    internal void SetName(string name)
    {
        Name = name;
    }

    internal void SetParameterUpdateTime(int milliseconds)
    {
        ParameterUpdateTimeMilliseconds = milliseconds;
    }

    public sealed override string ToString()
    {
        return $"Parameter: {Parameter}, IsSupported: {IsSupported}, IsBlueprintModel: {IsBlueprintModel}, IsBlueprintModelPersonality: {IsBlueprintModelPersonality}, IsNonBlueprint: {IsNonBlueprint}, IsManufacturerInternal: {IsManufacturerInternal}";
    }
}