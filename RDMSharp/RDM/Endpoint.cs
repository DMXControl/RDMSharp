using RDMSharp.RDM.Device.Module;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

[assembly: InternalsVisibleTo("RDMSharpTests")]
namespace RDMSharp;

public class Endpoint : INotifyPropertyChanged, IEquatable<Endpoint>
{
    public event PropertyChangedEventHandler PropertyChanged;

    public readonly ushort EndpointId;
    public readonly ERDM_EndpointType Type;

    private string lable;
    public string Lable
    {
        get { return lable; }
        set
        {
            if (lable == value)
                return;

            lable = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Lable)));
        }
    }

    private bool? identify;
    public bool? Identify
    {
        get { return identify; }
        set
        {
            if (identify == value)
                return;
            identify = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Identify)));
        }
    }

    private ushort? universe;
    public ushort? Universe
    {
        get { return universe; }
        set
        {
            if (universe == value)
                return;
            universe = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Universe)));
        }
    }

    private ERDM_EndpointMode? mode;
    public ERDM_EndpointMode? Mode
    {
        get { return mode; }
        set
        {
            if (mode == value)
                return;
            mode = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Mode)));
        }
    }

    private bool? rdmTraffic;
    public bool? RDMTraffic
    {
        get { return rdmTraffic; }
        set
        {
            if (rdmTraffic == value)
                return;
            rdmTraffic = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(RDMTraffic)));
        }
    }

    private ERDM_DiscoveryState? discoveryState;
    public ERDM_DiscoveryState? DiscoveryState
    {
        get { return discoveryState; }
        set
        {
            if (discoveryState == value)
                return;
            discoveryState = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(DiscoveryState)));
        }
    }

    private ushort? discoveryStateCount;
    public ushort? DiscoveryStateCount
    {
        get { return discoveryStateCount; }
        set
        {
            if (discoveryStateCount == value)
                return;
            discoveryStateCount = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(DiscoveryStateCount)));
        }
    }

    private bool? backgroundDiscovery;
    public bool? BackgroundDiscovery
    {
        get { return backgroundDiscovery; }
        set
        {
            if (backgroundDiscovery == value)
                return;
            backgroundDiscovery = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(BackgroundDiscovery)));
        }
    }

    private byte? timing;
    public byte? Timing
    {
        get { return timing; }
        set
        {
            if (timing == value)
                return;
            timing = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Timing)));
        }
    }

    // read by the device (answers) and changed by the endpoint at the same time: every access is under the lock
    private readonly HashSet<UID> responders = new HashSet<UID>();
    private readonly object respondersLock = new object();
    /// <summary>The responders on the endpoint, a snapshot.</summary>
    public IReadOnlyCollection<UID> Responders
    {
        get
        {
            lock (respondersLock)
                return responders.ToArray();
        }
    }
    protected void AddResponder(UID responder)
    {
        addResponder(responder, countChange: true);
    }
    protected void RemoveResponder(UID responder)
    {
        removeResponder(responder, countChange: true);
    }
    /// <summary>
    /// <paramref name="countChange"/>: the endpoint itself changed its list (E1.37-7 6.13: the List Change Number is incremented).
    /// A controller only follows the list of the device and takes the number from the device.
    /// </summary>
    private protected void addResponder(UID responder, bool countChange)
    {
        lock (respondersLock)
        {
            if (!responders.Add(responder))
                return;
        }
        if (countChange)
            ResponderListChanged++;
        this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Responders)));
    }
    private protected void removeResponder(UID responder, bool countChange)
    {
        lock (respondersLock)
        {
            if (!responders.Remove(responder))
                return;
        }
        if (countChange)
            ResponderListChanged++;
        this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(Responders)));
    }
    /// <summary>
    /// What a SET of DISCOVERY_STATE (E1.37-7 6.8, Table A-2) does on a simulated endpoint, which has no line of its own: the
    /// responders it knows are the ones it finds. A full discovery clears the Endpoint Device List and fills it again, an
    /// incremental one keeps it. The discovery ends at once: NOT_ACTIVE with the number of responders found as the Device Count.
    /// DISCOVERY_NOT_ACTIVE only ends a running discovery, a manufacturer specific state is taken as it is.
    /// </summary>
    internal void RunDiscovery(ERDM_DiscoveryState state, ushort maxDeviceCount)
    {
        if (state != ERDM_DiscoveryState.FULL && state != ERDM_DiscoveryState.INCREMENTAL)
        {
            DiscoveryState = state;
            return;
        }
        DiscoveryState = state;
        UID[] found;
        lock (respondersLock)
            found = responders.ToArray();
        if (state == ERDM_DiscoveryState.FULL && found.Length != 0)
        {
            foreach (var uid in found)
                removeResponder(uid, countChange: false);
            foreach (var uid in found)
                addResponder(uid, countChange: false);
            // the list was cleared and filled again: one change
            ResponderListChanged++;
        }
        DiscoveryStateCount = (ushort)Math.Min(found.Length, maxDeviceCount);
        DiscoveryState = ERDM_DiscoveryState.NOT_ACTIVE;
    }
    /// <summary>The endpoint knows <paramref name="responder"/>: it is on the endpoint or the endpoint has its binding and control fields.</summary>
    public bool KnowsResponder(UID responder)
    {
        lock (respondersLock)
        {
            if (responders.Contains(responder))
                return true;
        }
        return bindingControlFields.ContainsKey(responder);
    }
    protected void SetBindingControlField(UID uid, ushort controlField, UID bindingUid)
    {
        bindingControlFields.AddOrUpdate(uid, new BindingControlField(uid, controlField, bindingUid), (k, v) => new BindingControlField(uid, controlField, bindingUid));
    }
    protected void RemoveBindingControlField(UID uid)
    {
        bindingControlFields.TryRemove(uid, out _);
    }

    private uint responderListChanged;
    public uint ResponderListChanged
    {
        get { return responderListChanged; }
        protected set
        {
            if (responderListChanged == value)
                return;
            responderListChanged = value;
            this.PropertyChanged?.InvokeFailSafe(this, new PropertyChangedEventArgs(nameof(ResponderListChanged)));
        }
    }

    private readonly ConcurrentDictionary<UID, BindingControlField> bindingControlFields = new ConcurrentDictionary<UID, BindingControlField>();

    public IReadOnlyDictionary<UID, BindingControlField> BindingControlFields
    {
        get { return bindingControlFields; }
    }

    public Endpoint(in ushort endpointId, in ERDM_EndpointType type)
    {
        this.EndpointId = endpointId;
        this.Type = type;
    }
    internal protected Endpoint(in ushort endpointId,
        in ERDM_EndpointType type,
        in string lable) : this(endpointId, type)
    {
        Lable = lable;
    }

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Endpoint: {this.EndpointId}");
        sb.AppendLine($"Lable: {this.Lable}");
        //sb.AppendLine($"CurrentIP: {this.CurrentIP}/{this.CurrentSubnetMask}");
        //sb.AppendLine($"MACAddress: {this.MACAddress}");
        //sb.AppendLine($"DHCP: {this.DHCP}");
        //sb.AppendLine($"ZeroConf: {this.ZeroConf}");

        return sb.ToString();
    }

    public override bool Equals(object obj)
    {
        return obj is Endpoint other && Equals(other);
    }

    public bool Equals(Endpoint other)
    {
        return other is not null &&
               EndpointId == other.EndpointId &&
               Lable == other.Lable &&
               Identify == other.Identify;
    }

    /// <summary>
    /// Only of the Endpoint ID: the other values compared by <see cref="Equals(Endpoint)"/> change while the endpoint is in a
    /// dictionary or set, its hash code must not (equal endpoints still have the same ID, so the same hash code).
    /// </summary>
    public override int GetHashCode()
    {
        return EndpointId.GetHashCode();
    }

    public readonly struct BindingControlField
    {
        public readonly UID Uid;
        public readonly ushort ControlField;
        public readonly UID BindingUid;

        public BindingControlField(in UID uid, in ushort controlField, in UID bindingUid)
        {
            this.Uid = uid;
            this.ControlField = controlField;
            this.BindingUid = bindingUid;
        }
    }
}

public class RemoteEndpoint : Endpoint
{
    private readonly EndpointsModule _module;
    public new IReadOnlyCollection<UID> Responders
    {
        get { return base.Responders; }
        internal set
        {
            // the list of the device: the List Change Number is the one of the device (ENDPOINT_RESPONDER_LIST_CHANGE), it is not counted here
            var wanted = new HashSet<UID>(value ?? Array.Empty<UID>());
            foreach (UID uid in wanted)
                addResponder(uid, countChange: false);

            foreach (UID uid in base.Responders) // a snapshot: the set can be changed while iterating
                if (!wanted.Contains(uid))
                    removeResponder(uid, countChange: false);
        }
    }

    public new uint ResponderListChanged
    {
        get { return base.ResponderListChanged; }
        internal set { base.ResponderListChanged = value; }
    }

    public RemoteEndpoint(in EndpointsModule module, in ushort endpointId, in ERDM_EndpointType type) : base(endpointId, type)
    {
        _module = module;
    }
    internal new void AddResponder(UID responder)
    {
        addResponder(responder, countChange: false);
    }
    internal new void RemoveResponder(UID responder)
    {
        removeResponder(responder, countChange: false);
    }
    public async Task<bool> SetMode(ERDM_EndpointMode mode)
    {
        if (Mode.HasValue && _module is not null)
            return await _module.SetMode(this.EndpointId, mode);
        return false;
    }
    public async Task<bool> SetDiscoveryState(ERDM_DiscoveryState discoveryState)
    {
        if (DiscoveryState.HasValue && _module is not null)
            return await _module.SetDiscoveryState(this.EndpointId, discoveryState);
        return false;
    }
    public async Task<bool> SetUniverse(ushort universe)
    {
        if (Universe.HasValue && _module is not null)
            return await _module.SetUniverse(this.EndpointId, universe);
        return false;
    }
    public async Task<bool> SetRDMTraffic(bool rdmTraffic)
    {
        if (RDMTraffic.HasValue && _module is not null)
            return await _module.SetRDMTraffic(this.EndpointId, rdmTraffic);
        return false;
    }
    public async Task<bool> SetIdentify(bool identify)
    {
        if (Identify.HasValue && _module is not null)
            return await _module.SetIdentify(this.EndpointId, identify);
        return false;
    }
    public async Task<bool> SetBackgroundDiscovery(bool backgroundDiscovery)
    {
        if (BackgroundDiscovery.HasValue && _module is not null)
            return await _module.SetBackgroundDiscovery(this.EndpointId, backgroundDiscovery);
        return false;
    }
    public async Task<bool> SetTiming(byte timing)
    {
        if (Timing.HasValue && _module is not null)
            return await _module.SetTiming(this.EndpointId, timing);
        return false;
    }
    /// <summary>The name of the endpoint, at most 32 characters.</summary>
    public async Task<bool> SetLabel(string label)
        => _module is not null && await _module.SetLabel(this.EndpointId, label);

    /// <summary>The control field and the binding UID the endpoint knows of <paramref name="responder"/>; <c>null</c> without an answer.</summary>
    public async Task<PayloadObject.GetBindingAndControlFieldsResponse> GetBindingControlFields(UID responder)
        => _module is null ? null : await _module.GetBindingControlFields(this.EndpointId, responder);
}