using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

public sealed class TagsModule : AbstractParameterIDModule
{
    private const string _moduleName = "Tags";
    private const string _moduleDisplayName = "Tags";
    private static readonly ERDM_Parameter[] _moduleParameters = new ERDM_Parameter[]
    {
        ERDM_Parameter.LIST_TAGS,
        ERDM_Parameter.ADD_TAG,
        ERDM_Parameter.REMOVE_TAG,
        ERDM_Parameter.CHECK_TAG,
        ERDM_Parameter.CLEAR_TAGS
    };

    public override string DisplayName => _moduleDisplayName;

    /// <summary>The most bytes of one tag (E1.37-5 4.11), counted in UTF-8.</summary>
    public const int MAX_TAG_BYTES = 32;
    /// <summary>How many tags a generated device keeps by default before it answers NR_BUFFER_FULL.</summary>
    public const int DEFAULT_MAX_TAGS = 64;

    /// <summary>How many tags the generated device keeps; one more is answered with NR_BUFFER_FULL (E1.37-5 4.11).</summary>
    public int MaxTags { get; } = DEFAULT_MAX_TAGS;

    private readonly object sync = new object();
    private List<string> tags = new List<string>();
    public IReadOnlyCollection<string> Tags
    {
        get
        {
            IReadOnlyCollection<string> tagList = null;
            if (this.ParentDevice?.TryGetParameterValue(ERDM_Parameter.LIST_TAGS, out object tags) == true)
                if (tags is IReadOnlyCollection<string> _tagList)
                    tagList = _tagList;

            return tagList;
        }
    }
    public TagsModule() : base(
        _moduleName,
        _moduleParameters)
    {
    }
    /// <param name="maxTags">How many tags the generated device can keep (at least 1).</param>
    public TagsModule(int maxTags) : this()
    {
        if (maxTags < 1)
            throw new ArgumentOutOfRangeException(nameof(maxTags), "At least one tag");
        MaxTags = maxTags;
    }
    public TagsModule(AbstractRemoteRDMDevice remoteDevice) : base(
        remoteDevice,
        _moduleName,
        _moduleParameters)
    {
    }

    protected override void OnParentGeneratedDeviceChanged(AbstractGeneratedRDMDevice device)
    {
        lock (sync)
            this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_TAGS, tags.ToArray());
    }

    protected override void ParameterChanged(ERDM_Parameter parameter, object newValue, object index)
    {
        switch (parameter)
        {
            case ERDM_Parameter.LIST_TAGS:
                OnPropertyChanged(nameof(Tags));
                break;
        }
    }
    public override bool IsHandlingParameter(ERDM_Parameter parameter, ERDM_Command command)
    {
        if (ParentGeneratedDevice is null)
            return false;
        switch (parameter)
        {
            case ERDM_Parameter.ADD_TAG:
            case ERDM_Parameter.REMOVE_TAG:
            case ERDM_Parameter.CLEAR_TAGS:
            case ERDM_Parameter.CHECK_TAG:
                return true; // These parameters are handled by this module.
        }
        return false; // LIST_TAGS is answered by the device from the value the module keeps
    }

    protected override RDMMessage handleRequest(RDMMessage message)
    {
        ERDM_Command expected = message.Parameter == ERDM_Parameter.CHECK_TAG ? ERDM_Command.GET_COMMAND : ERDM_Command.SET_COMMAND;
        if (message.Command != expected)
            return response(message, ERDM_NackReason.UNSUPPORTED_COMMAND_CLASS);

        string tag = null;
        if (message.Parameter != ERDM_Parameter.CLEAR_TAGS)
        {
            // E1.37-5 4.10-4.13: any text is a tag, also one of blanks only; there is no tag without data
            if (message.Value is not string text)
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            if (!validateTag(text))
                return response(message, ERDM_NackReason.FORMAT_ERROR);
            tag = text;
        }
        try
        {
#if DEBUG
            if ("GeNeRaTeHaRdWaReFaUlT".Equals(tag) || message.SourceUID.Equals(new UID(0xeeee, 0xf0f0f0f0)))
                throw new System.Exception("Simulated hardware fault for testing purposes.");
#endif
            lock (sync)
            {
                switch (message.Parameter)
                {
                    case ERDM_Parameter.ADD_TAG:
                        // a tag that is there already is acknowledged without a change (E1.37-5 4.11)
                        if (tags.Contains(tag))
                            return response(message);
                        if (tags.Count >= MaxTags)
                            return response(message, ERDM_NackReason.BUFFER_FULL);
                        tags.Add(tag);
                        break;
                    case ERDM_Parameter.REMOVE_TAG:
                        if (!tags.Remove(tag))
                            return response(message, ERDM_NackReason.DATA_OUT_OF_RANGE);
                        break;
                    case ERDM_Parameter.CHECK_TAG:
                        var answer = response(message);
                        answer.ParameterData = tags.Contains(tag) ? new byte[] { 0x01 } : new byte[] { 0x00 };
                        return answer;
                    case ERDM_Parameter.CLEAR_TAGS:
                        tags.Clear();
                        break;
                    default:
                        return response(message, ERDM_NackReason.UNKNOWN_PID);
                }
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_TAGS, tags.ToArray());
            }
            return response(message);
        }
        catch (System.Exception ex)
        {
            Logger?.LogError(ex);
            return response(message, ERDM_NackReason.HARDWARE_FAULT);
        }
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

    private static void checkTag(string tag)
    {
        if (tag is null)
            throw new System.ArgumentNullException(nameof(tag), "Tag can't be null.");
        if (!validateTag(tag))
            throw new System.ArgumentOutOfRangeException(nameof(tag), $"Tag must not exceed {MAX_TAG_BYTES} bytes.");
    }

    public async Task AddTag(string tag) => await TryAddTag(tag);

    /// <summary>Adds <paramref name="tag"/> (ADD_TAG); a remote device reads its tags again afterwards. <c>false</c> if the device refused it.</summary>
    public async Task<bool> TryAddTag(string tag)
    {
        checkTag(tag);
        if (this.ParentGeneratedDevice is not null)
        {
            lock (sync)
            {
                if (tags.Contains(tag))
                    return true;
                if (tags.Count >= MaxTags)
                    return false;
                tags.Add(tag);
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_TAGS, tags.ToArray());
            }
            return true;
        }
        return await setRemote(ERDM_Parameter.ADD_TAG, tag);
    }
    public async Task RemoveTag(string tag) => await TryRemoveTag(tag);

    /// <summary>Removes <paramref name="tag"/> (REMOVE_TAG); a remote device reads its tags again afterwards. <c>false</c> if the device does not have it.</summary>
    public async Task<bool> TryRemoveTag(string tag)
    {
        checkTag(tag);
        if (this.ParentGeneratedDevice is not null)
        {
            lock (sync)
            {
                if (!tags.Remove(tag))
                    return false;
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_TAGS, tags.ToArray());
            }
            return true;
        }
        return await setRemote(ERDM_Parameter.REMOVE_TAG, tag);
    }
    public async Task<bool> CheckTag(string tag)
    {
        checkTag(tag);

        if (this.ParentGeneratedDevice is not null)
        {
            lock (sync)
                return tags.Contains(tag);
        }
        else if (this.ParentRemoteDevice is not null)
        {
            var result = await this.ParentRemoteDevice.RequestParameterWithPayload(ERDM_Command.GET_COMMAND, ERDM_Parameter.CHECK_TAG, tag);
            if (result is bool _boolValue)
                return _boolValue;
        }
        return false;
    }
    public async Task ClearTags() => await TryClearTags();

    /// <summary>Removes all tags (CLEAR_TAGS); a remote device reads its tags again afterwards.</summary>
    public async Task<bool> TryClearTags()
    {
        if (this.ParentGeneratedDevice is not null)
        {
            lock (sync)
            {
                tags.Clear();
                this.ParentGeneratedDevice.setParameterValue(ERDM_Parameter.LIST_TAGS, tags.ToArray());
            }
            return true;
        }
        // the tags of a remote device are kept by the device, the module only reads them
        return await setRemote(ERDM_Parameter.CLEAR_TAGS, null);
    }

    private async Task<bool> setRemote(ERDM_Parameter parameter, string tag)
    {
        if (this.ParentRemoteDevice is null)
            return false;
        bool ok = tag is null
            ? await this.ParentRemoteDevice.SetParameter(parameter)
            : await this.ParentRemoteDevice.SetParameter(parameter, tag);
        if (ok)
            await this.ParentRemoteDevice.RequestParameter(ERDM_Command.GET_COMMAND, ERDM_Parameter.LIST_TAGS);
        return ok;
    }
    private static bool validateTag(string tag)
    {
        return Encoding.UTF8.GetByteCount(tag) <= MAX_TAG_BYTES;
    }
}
