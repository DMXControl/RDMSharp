using RDMSharp.PayloadObject;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// LOCK_STATE (E1.37-1 3.7), LOCK_STATE_DESCRIPTION (3.8) and LOCK_PIN (3.9).
/// <list type="bullet">
/// <item>Lock state 0x00 is unlocked, the lock states of the device are numbered from 1.</item>
/// <item>SET LOCK_STATE carries the PIN; a device without a PIN ignores it. A device without a PIN has the default PIN 0x0000
/// for LOCK_PIN, so a PIN can be set.</item>
/// <item>While a lock state other than unlocked is active, a generated device refuses SET commands of all other parameters with
/// NR_WRITE_PROTECT (<see cref="IWriteProtection"/>); LOCK_STATE and LOCK_PIN stay settable, so the device can be unlocked.</item>
/// <item>On a remote device a value read from the device only updates the module; only a call of the user sends a SET,
/// and the module shows the new value once the device accepted it.</item>
/// </list>
/// </summary>
public sealed class LockModule : AbstractParameterIDModule, IWriteProtection, ILockModule
{
    private readonly SemaphoreSlim semaphoreSlimLockPin = new SemaphoreSlim(1);
    private readonly SemaphoreSlim semaphoreSlimLockState = new SemaphoreSlim(1);
    private readonly object stateLock = new object();
    private const string _moduleName = "Lock";
    private const string _moduleDisplayName = "Lock";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.LOCK_PIN,
        ERDM_Parameter.LOCK_STATE,
        ERDM_Parameter.LOCK_STATE_DESCRIPTION
    };

    /// <summary>E1.37-1 3.9: the recommended default PIN code of a device.</summary>
    public const ushort DEFAULT_LOCK_PIN = 0x0000;
    private const ushort MAX_LOCK_PIN = 9999;

    public override string DisplayName => _moduleDisplayName;
    /// <summary>A lock state other than unlocked is active.</summary>
    public bool? IsLocked => LockState is byte state ? state != 0 : null;

    private ushort? lockPin;
    /// <summary>
    /// The PIN, <c>null</c> until known (on a generated device: no PIN set, the default PIN 0x0000 is used for LOCK_PIN).
    /// Setting it on a remote device sends a SET with the current PIN; the value changes once the device accepted it.
    /// </summary>
    public ushort? LockPin
    {
        get => lockPin;
        set
        {
            if (value is not ushort pin)
                return;

            if (ParentRemoteDevice is not null)
            {
                if (lockPin == pin)
                    return;
                RunSafe(async () =>
                {
                    // a rejected SET leaves the value as it is: the change notification lets a view show it again
                    if (!await SetLockPin(pin))
                        OnPropertyChanged(nameof(LockPin));
                });
                return;
            }
            if (pin > MAX_LOCK_PIN)
                throw new ArgumentOutOfRangeException(nameof(value), $"Lock Pin must be between 0 and {MAX_LOCK_PIN}! Given: {pin}");
            updateLockPin(pin);
            ParentGeneratedDevice?.setParameterValue(ERDM_Parameter.LOCK_PIN, pin);
        }
    }

    private byte? _lockState;
    /// <summary>
    /// The current lock state, 0x00 is unlocked; <c>null</c> until known.
    /// Setting it on a remote device sends a SET; the value changes once the device accepted it.
    /// </summary>
    public byte? LockState
    {
        get => _lockState;
        set
        {
            if (value is not byte state)
                return;

            if (ParentRemoteDevice is not null)
            {
                if (_lockState == state)
                    return;
                RunSafe(async () =>
                {
                    if (!await SetLockState(state))
                        OnPropertyChanged(nameof(LockState));
                });
                return;
            }
            if (ParentGeneratedDevice is not null)
            {
                applyGeneratedLockState(state);
                return;
            }
            updateLockState(state);
        }
    }
    private byte? count;
    public byte? Count
    {
        get
        {
            return count;
        }
        private set
        {
            bool changed;
            lock (stateLock)
            {
                changed = count != value;
                count = value;
            }
            if (changed)
                OnPropertyChanged();
        }
    }

    private readonly ConcurrentDictionary<byte, string> idDescriptionPair = new ConcurrentDictionary<byte, string>();
    /// <summary>The text of every lock state by its ID; a lock state without a description (yet) has a placeholder text.</summary>
    public IReadOnlyDictionary<byte, string> IdDescriptionPair => idDescriptionPair;

    public readonly IReadOnlyCollection<RDMLockStateDescription> _generatedLockStates = null;

    private readonly byte _initialLockStateId;
    private readonly ushort? _initialLockPin;

    public LockModule(byte initialLockStateId, ushort? initialLockPin = null, params RDMLockStateDescription[] lockStates) : base(
        _moduleName,
        _moduleParameters)
    {
        var list = (lockStates ?? Array.Empty<RDMLockStateDescription>()).Where(ls => ls is not null).ToList();
        var used = new HashSet<byte>();
        foreach (var lockState in list)
            if (!used.Add(lockState.LockStateId))
                throw new ArgumentException($"{lockState.LockStateId} already used as {nameof(lockState.LockStateId)}", nameof(lockStates));

        if (initialLockStateId != 0 && !used.Contains(initialLockStateId))
            throw new ArgumentOutOfRangeException(nameof(initialLockStateId), $"No LockState found with ID: {initialLockStateId}");
        if (initialLockPin > MAX_LOCK_PIN)
            throw new ArgumentOutOfRangeException(nameof(initialLockPin), $"Lock Pin must be between 0 and {MAX_LOCK_PIN}! Given: {initialLockPin}");

        _initialLockStateId = initialLockStateId;
        _initialLockPin = initialLockPin;
        _generatedLockStates = list.OrderBy(ls => ls.LockStateId).ToList().AsReadOnly();
        count = (byte)_generatedLockStates.Count;
        foreach (var lockState in _generatedLockStates)
            idDescriptionPair[lockState.LockStateId] = lockState.Description;
    }
    public LockModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
        if (ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.LOCK_STATE_DESCRIPTION, out object descriptions))
            applyDescriptions(descriptions);
        if (ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.LOCK_PIN, out object pin) && pin is ushort lockPin)
            updateLockPin(lockPin);
        if (ParentRemoteDevice.TryGetParameterValue(ERDM_Parameter.LOCK_STATE, out object val) && val is GetLockStateResponse lockState)
            fillFromRemote(lockState);
    }

    /// <summary>
    /// E1.37-1 3.7: while a lock state other than unlocked is active, the SET of every other parameter is refused.
    /// LOCK_STATE and LOCK_PIN stay settable, otherwise the device could never be unlocked.
    /// A remote device decides this itself, the module of a remote device protects nothing.
    /// </summary>
    public bool IsWriteProtected(ERDM_Parameter parameter)
    {
        if (ParentRemoteDevice is not null)
            return false;
        if (parameter == ERDM_Parameter.LOCK_STATE || parameter == ERDM_Parameter.LOCK_PIN)
            return false;
        return _lockState is byte state && state != 0;
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        if (_generatedLockStates.Count != 0)
        {
            var lockStateDesc = new ConcurrentDictionary<object, object>();
            foreach (var gLockState in _generatedLockStates)
                lockStateDesc.TryAdd(gLockState.LockStateId, gLockState);

            device.setParameterValue(ERDM_Parameter.LOCK_STATE_DESCRIPTION, lockStateDesc);
        }
        if (_initialLockPin is ushort pin)
            LockPin = pin;
        applyGeneratedLockState(_initialLockStateId);
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        if (ParentRemoteDevice is null)
            return;

        switch (parameter)
        {
            case ERDM_Parameter.LOCK_PIN when newValue is ushort pin:
                updateLockPin(pin);
                break;
            case ERDM_Parameter.LOCK_STATE_DESCRIPTION:
                applyDescriptions(newValue);
                break;
            case ERDM_Parameter.LOCK_STATE when newValue is GetLockStateResponse lockStateResponse:
                fillFromRemote(lockStateResponse);
                break;
        }
    }

    private void updateLockPin(ushort pin)
    {
        bool changed;
        lock (stateLock)
        {
            changed = lockPin != pin;
            lockPin = pin;
        }
        if (changed)
            OnPropertyChanged(nameof(LockPin));
    }
    private void updateLockState(byte state)
    {
        bool changed;
        lock (stateLock)
        {
            changed = _lockState != state;
            _lockState = state;
        }
        if (changed)
            OnPropertyChanged(nameof(LockState));
    }

    private bool isGeneratedLockState(byte state) => state == 0 || _generatedLockStates.Any(ls => ls.LockStateId == state);

    private void applyGeneratedLockState(byte state)
    {
        if (!isGeneratedLockState(state))
            throw new ArgumentOutOfRangeException(nameof(state), $"No Lock State found with ID: {state}");
        updateLockState(state);
        ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LOCK_STATE, new GetLockStateResponse(state, count ?? 0));
    }

    /// <summary>A description, or the dictionary of all descriptions read so far, replaces the placeholder texts.</summary>
    private void applyDescriptions(object value)
    {
        bool changed = false;
        if (value is RDMLockStateDescription description)
            changed = setDescription(description);
        else if (value is ConcurrentDictionary<object, object> dict)
            foreach (var entry in dict.Values.OfType<RDMLockStateDescription>())
                changed |= setDescription(entry);
        if (changed)
            OnPropertyChanged(nameof(IdDescriptionPair));
    }
    private bool setDescription(RDMLockStateDescription description)
    {
        if (idDescriptionPair.TryGetValue(description.LockStateId, out string old) && old == description.Description)
            return false;
        idDescriptionPair[description.LockStateId] = description.Description;
        return true;
    }

    /// <summary>The value the device reports: the module shows it, nothing is sent back to the device.</summary>
    private void fillFromRemote(GetLockStateResponse lockStateResponse)
    {
        byte newCount = lockStateResponse.LockStates;
        Count = newCount;

        bool changed = false;
        // every lock state can be selected, also before (or without) its description
        for (int id = 1; id <= newCount; id++)
            changed |= idDescriptionPair.TryAdd((byte)id, $"Lock State {id}");
        foreach (var id in idDescriptionPair.Keys.Where(id => id > newCount || id == 0).ToList())
            changed |= idDescriptionPair.TryRemove(id, out _);
        if (changed)
            OnPropertyChanged(nameof(IdDescriptionPair));

        updateLockState(lockStateResponse.CurrentLockStateId);
    }

    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (parameter == ERDM_Parameter.LOCK_STATE || parameter == ERDM_Parameter.LOCK_PIN)
            return command == ERDM_Command.SET_COMMAND;
        return base.IsHandlingParameter(parameter, command);
    }
    protected override RDMMessage handleRequest(RDMMessage message)
    {
        if ((message.Parameter == ERDM_Parameter.LOCK_STATE || message.Parameter == ERDM_Parameter.LOCK_PIN) && message.Command == ERDM_Command.SET_COMMAND)
        {
            // E1.37-1 3.7 / 3.9: LOCK_STATE has a PDL of 3, LOCK_PIN a PDL of 4
            int pdl = message.Parameter == ERDM_Parameter.LOCK_STATE ? 3 : 4;
            if (message.PDL != pdl)
                return response(message, ERDM_NackReason.FORMAT_ERROR);

            try
            {
                if (message.Value is SetLockStateRequest setLockStateRequest)
                {
                    // E1.37-1 3.9: a PIN code outside of 0000-9999 is a FORMAT_ERROR
                    if (setLockStateRequest.PinCode > MAX_LOCK_PIN)
                        return response(message, ERDM_NackReason.FORMAT_ERROR);

                    // a device without a PIN ignores the PIN of the request
                    if (lockPin is ushort pin && setLockStateRequest.PinCode != pin)
                        return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);

                    if (!isGeneratedLockState(setLockStateRequest.LockStateId))
                        return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);

                    applyGeneratedLockState(setLockStateRequest.LockStateId);
                    return response(message);
                }
                if (message.Value is SetLockPinRequest setLockPinRequest)
                {
                    // E1.37-1 3.9: a PIN code outside of 0000-9999 is a FORMAT_ERROR
                    if (setLockPinRequest.CurrentPinCode > MAX_LOCK_PIN || setLockPinRequest.NewPinCode > MAX_LOCK_PIN)
                        return response(message, ERDM_NackReason.FORMAT_ERROR);

                    // a device without a PIN has the default PIN
                    if (setLockPinRequest.CurrentPinCode != (lockPin ?? DEFAULT_LOCK_PIN))
                        return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);

                    LockPin = setLockPinRequest.NewPinCode;
                    return response(message);
                }
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex);
                return response(message, ERDM_NackReason.HARDWARE_FAULT);
            }
            return response(message, ERDM_NackReason.FORMAT_ERROR);
        }
        return base.handleRequest(message);
    }
    private static RDMMessage response(RDMMessage request, ERDM_NackReason? nack = null)
    {
        var message = nack is ERDM_NackReason reason ? new RDMMessage(reason) : new RDMMessage();
        message.DestUID = request.SourceUID;
        message.SourceUID = request.DestUID;
        message.Parameter = request.Parameter;
        message.Command = ERDM_Command.SET_COMMAND_RESPONSE;
        return message;
    }

    /// <summary>
    /// Sets the lock state, 0x00 unlocks. A remote device gets the known PIN (or the default PIN) with it.
    /// </summary>
    /// <returns><c>true</c> when the lock state was set, <c>false</c> when the remote device rejected it (e.g. a wrong PIN).</returns>
    /// <exception cref="ArgumentOutOfRangeException">The device has no such lock state.</exception>
    public async Task<bool> SetLockState(byte lockState)
    {
        if (ParentGeneratedDevice is not null)
        {
            applyGeneratedLockState(lockState);
            return true;
        }
        if (ParentRemoteDevice is not null)
        {
            if (lockState != 0 && !idDescriptionPair.ContainsKey(lockState))
                throw new ArgumentOutOfRangeException(nameof(lockState), $"No Lock State found with ID: {lockState}");

            await semaphoreSlimLockState.WaitAsync();
            try
            {
                // a rejected lock state (e.g. a wrong PIN) changes nothing
                if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.LOCK_STATE, new SetLockStateRequest(lockPin ?? DEFAULT_LOCK_PIN, lockState)))
                    return false;
                updateLockState(lockState);
                return true;
            }
            finally
            {
                semaphoreSlimLockState.Release();
            }
        }
        updateLockState(lockState);
        return true;
    }

    /// <summary>Sets a new PIN, the known PIN (or the default PIN 0x0000) is sent as current PIN.</summary>
    /// <returns><c>true</c> when the PIN was set, <c>false</c> when the device rejected it.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The PIN is outside of 0000-9999.</exception>
    public Task<bool> SetLockPin(ushort lockPin)
        => SetLockPin(lockPin, this.lockPin ?? DEFAULT_LOCK_PIN);

    /// <summary>Sets a new PIN, the device accepts it only with its current PIN (E1.37-1 3.9).</summary>
    /// <returns><c>true</c> when the PIN was set, <c>false</c> when the device rejected it (e.g. a wrong current PIN).</returns>
    /// <exception cref="ArgumentOutOfRangeException">A PIN is outside of 0000-9999.</exception>
    public async Task<bool> SetLockPin(ushort newPin, ushort currentPin)
    {
        if (newPin > MAX_LOCK_PIN)
            throw new ArgumentOutOfRangeException(nameof(newPin), $"Lock Pin must be between 0 and {MAX_LOCK_PIN}! Given: {newPin}");
        if (currentPin > MAX_LOCK_PIN)
            throw new ArgumentOutOfRangeException(nameof(currentPin), $"Lock Pin must be between 0 and {MAX_LOCK_PIN}! Given: {currentPin}");

        if (ParentRemoteDevice is not null)
        {
            await semaphoreSlimLockPin.WaitAsync();
            try
            {
                if (!await ParentRemoteDevice.SetParameter(ERDM_Parameter.LOCK_PIN, new SetLockPinRequest(newPin, currentPin)))
                    return false;
                updateLockPin(newPin);
                return true;
            }
            finally
            {
                semaphoreSlimLockPin.Release();
            }
        }

        if (ParentGeneratedDevice is not null && currentPin != (lockPin ?? DEFAULT_LOCK_PIN))
            return false;
        LockPin = newPin;
        return true;
    }
}
