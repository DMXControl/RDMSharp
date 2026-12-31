using RDMSharp.Metadata.JSON;
using RDMSharp.Metadata.JSON.OneOfTypes;
using RDMSharp.RDM;
using System;
using System.Linq;

namespace RDMSharp.Metadata;

/// <summary>
/// Result of <see cref="MetadataFactory.ValidatePayload"/>.
/// </summary>
public enum EPayloadValidation
{
    /// <summary>The Parameter Data fits the define (or the define can not be checked).</summary>
    Valid,
    /// <summary>The length does not fit the define: too short, too long, incomplete list item or text too long (NACK FORMAT_ERROR).</summary>
    LengthMismatch,
    /// <summary>A boolean is not 0x00 or 0x01 (NACK DATA_OUT_OF_RANGE).</summary>
    InvalidBoolean,
    /// <summary>
    /// A number is outside the ranges of its define or not one of its labels where the define allows only those (NACK DATA_OUT_OF_RANGE).
    /// Only reported by <see cref="MetadataFactory.ValidatePayloadValues"/>.
    /// </summary>
    OutOfRange
}

/// <summary>A field that can tell whether the raw value in the Parameter Data is one its define allows.</summary>
internal interface IRawValueCheck
{
    /// <summary>Whether the raw value of the field at <paramref name="position"/> is allowed (ranges, restrictToLabeled).</summary>
    bool IsRawValueAllowed(byte[] data, int position, out string reason);
}

public static partial class MetadataFactory
{
    /// <summary>
    /// Lengths the specification allows in addition to the define, the JSON schema can not describe optional fields.
    /// </summary>
    private static readonly (ERDM_Parameter Parameter, Command.ECommandDublicate CommandType, int Length)[] ADDITIONAL_VALID_LENGTHS = new[]
    {
        // E1.20 10.11.6: PDL 0x02 (Scene # only) or 0x08 (Scene # and times)
        (ERDM_Parameter.CAPTURE_PRESET, Command.ECommandDublicate.SetRequest, 2),
    };

    /// <summary>
    /// Some devices answer with a faulty Payload whose meaning is still unambiguous. Such a Payload is completed from the request,
    /// everything else that does not fit the define stays uninterpreted.
    /// <list type="bullet">
    /// <item>E1.37-7 ENDPOINT_RESPONDERS: an ACK without Parameter Data for an endpoint without responders
    /// (seen: Luminex LumiSplit 1.6 FW 7, once it never found a responder on its outputs). It means: no responders,
    /// the endpoint is the requested one, the list change number is unknown (0).</item>
    /// <item>E1.37-4 FTC_FILELIST: complete file entries followed by fewer bytes than one entry (seen: a fixture with FTC version 0.3,
    /// 34 bytes of 0x01 after its two entries). The complete entries are taken, the rest is dropped.</item>
    /// <item>E1.20 DMX_PERSONALITY: a single byte (seen: a splitter without a DMX footprint). It is the current personality,
    /// the number of personalities is unknown (0) and stays the one of the DEVICE_INFO.</item>
    /// </list>
    /// </summary>
    /// <param name="requestData">The Parameter Data of the request the Payload answers</param>
    /// <param name="repaired">The completed Parameter Data, <c>null</c> if it can not be repaired</param>
    /// <param name="note">What was repaired</param>
    public static bool TryRepairPayload(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType, byte[] requestData, byte[] data, out byte[] repaired, out string note)
    {
        repaired = null;
        note = null;
        if (define is null)
            return false;

        // a text at the end with its 0 (or more 0s) after the longest text the define allows, e.g. DEVICE_LABEL with 32 characters
        // and a 0 (33 bytes): the text is taken without the 0s
        if (data is { Length: > 0 } && data[^1] == 0 && lastFieldIsString(define, commandType)
            && ValidatePayload(define, commandType, data, out _) != EPayloadValidation.Valid)
        {
            int end = data.Length;
            while (end > 0 && data[end - 1] == 0)
                end--;
            byte[] trimmed = data.Take(end).ToArray();
            if (ValidatePayload(define, commandType, trimmed, out _) == EPayloadValidation.Valid)
            {
                repaired = trimmed;
                note = $"{data.Length - end} zero bytes after the text dropped";
                return true;
            }
        }

        if (define.ManufacturerID != 0)
            return false;

        if (define.PID == (ushort)ERDM_Parameter.ENDPOINT_RESPONDERS
            && commandType == Command.ECommandDublicate.GetResponse
            && (data?.Length ?? 0) == 0
            && requestData?.Length == 2)
        {
            repaired = new byte[] { requestData[0], requestData[1], 0, 0, 0, 0 };
            note = $"ACK without Parameter Data taken as: endpoint {(requestData[0] << 8) | requestData[1]} has no responders";
            return true;
        }

        if (define.PID == (ushort)ERDM_Parameter.FTC_FILELIST
            && commandType == Command.ECommandDublicate.GetResponse
            && (data?.Length ?? 0) > FTC_FILELIST_ENTRY_LENGTH
            && data.Length % FTC_FILELIST_ENTRY_LENGTH != 0)
        {
            int complete = data.Length / FTC_FILELIST_ENTRY_LENGTH * FTC_FILELIST_ENTRY_LENGTH;
            repaired = data.Take(complete).ToArray();
            note = $"{complete / FTC_FILELIST_ENTRY_LENGTH} complete file entries taken, {data.Length - complete} bytes after them dropped";
            return true;
        }

        if (define.PID == (ushort)ERDM_Parameter.DMX_PERSONALITY
            && commandType == Command.ECommandDublicate.GetResponse
            && data?.Length == 1)
        {
            repaired = new byte[] { data[0], 0 };
            note = $"taken as the current personality {data[0]}, the number of personalities is not told";
            return true;
        }
        return false;
    }

    private static bool lastFieldIsString(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType)
    {
        define.GetCommand(commandType, out Command? cmd);
        if (cmd is not Command command)
            return false;
        OneOfTypes? last = command.SingleField ?? command.ListOfFields?.LastOrDefault();
        return last.HasValue && resolve(last.Value) is StringType;
    }

    /// <summary>FileID, Capabilities, FileDescription (32) and FileSuffix (6) of an entry of FTC_FILELIST.</summary>
    private const int FTC_FILELIST_ENTRY_LENGTH = 1 + 4 + 32 + 6;

    /// <summary>
    /// Checks the Parameter Data against the define before it is parsed, so a faulty Payload is not interpreted:
    /// <list type="bullet">
    /// <item>the length has to fit the fields of the define (fixed sizes, PDL range, complete list items, text length),</item>
    /// <item>a boolean may only be 0x00 or 0x01.</item>
    /// </list>
    /// A layout that can not be checked (e.g. a variable field in front of other fields) is reported as <see cref="EPayloadValidation.Valid"/>.
    /// </summary>
    /// <param name="reason">Why the Parameter Data does not fit, <c>null</c> if it is valid</param>
    public static EPayloadValidation ValidatePayload(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType, byte[] data, out string reason)
        => validatePayload(define, commandType, data, false, out reason);

    /// <summary>
    /// As <see cref="ValidatePayload"/>, and the numbers of the request also have to fit the define: inside its ranges, and one of its
    /// labels where it allows only those (restrictToLabeled). Meant for requests a device receives (e.g. a SET of DMX_START_ADDRESS 0 or 513
    /// is <see cref="EPayloadValidation.OutOfRange"/>); answers of devices are not checked this way, a device may report other values.
    /// </summary>
    public static EPayloadValidation ValidatePayloadValues(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType, byte[] data, out string reason)
        => validatePayload(define, commandType, data, true, out reason);

    private static EPayloadValidation validatePayload(MetadataJSONObjectDefine define, Command.ECommandDublicate commandType, byte[] data, bool checkValues, out string reason)
    {
        reason = null;
        data ??= Array.Empty<byte>();
        if (define is null)
            return EPayloadValidation.Valid;

        define.GetCommand(commandType, out Command? cmd);
        if (cmd is null || !cmd.HasValue)
            return EPayloadValidation.Valid; // nothing known to check against

        Command command = cmd.Value;
        if (ADDITIONAL_VALID_LENGTHS.Any(a => (ushort)a.Parameter == define.PID && define.ManufacturerID == 0 && a.CommandType == commandType && a.Length == data.Length))
            return EPayloadValidation.Valid;

        if (command.GetIsEmpty())
        {
            if (data.Length == 0)
                return EPayloadValidation.Valid;
            reason = $"PDL {data.Length}, the define has no Parameter Data";
            return EPayloadValidation.LengthMismatch;
        }

        PDL pdl = command.GetDataLength();
        if (!pdl.IsValid(data.Length))
        {
            reason = pdl.Value.HasValue
                ? $"PDL {data.Length}, the define needs {pdl.Value}"
                : $"PDL {data.Length}, the define allows {pdl.MinLength} - {pdl.MaxLength}";
            return EPayloadValidation.LengthMismatch;
        }

        OneOfTypes[] fields = command.SingleField.HasValue ? new[] { command.SingleField.Value } : command.ListOfFields ?? Array.Empty<OneOfTypes>();
        try
        {
            int position = 0;
            var result = validateFields(fields.Select(resolve).ToArray(), data, ref position, true, checkValues, ref reason);
            if (result != EPayloadValidation.Valid)
                return result;
        }
        catch (NotSupportedException)
        {
            reason = null; // the layout can not be checked
        }
        return EPayloadValidation.Valid;
    }

    private static CommonPropertiesForNamed resolve(OneOfTypes oneOf)
    {
        if (oneOf.ObjectType is not null)
            return oneOf.ObjectType;
        if (oneOf.ReferenceType.HasValue)
            return oneOf.ReferenceType.Value.ReferencedObject;
        return null;
    }

    /// <param name="mayTakeRest">The last field may be a variable field that takes the rest of the data (only at the end of the Parameter Data).</param>
    private static EPayloadValidation validateFields(CommonPropertiesForNamed[] fields, byte[] data, ref int position, bool mayTakeRest, bool checkValues, ref string reason)
    {
        for (int i = 0; i < fields.Length; i++)
        {
            var field = fields[i] ?? throw new NotSupportedException();
            bool takesRest = mayTakeRest && i == fields.Length - 1;
            switch (field)
            {
                case BooleanType:
                case LabeledBooleanType:
                    if (position + 1 > data.Length)
                    {
                        reason = $"PDL {data.Length}, {field.Name} is missing";
                        return EPayloadValidation.LengthMismatch;
                    }
                    if (data[position] > 1)
                    {
                        reason = $"Boolean {field.Name} is 0x{data[position]:X2}, only 0x00 and 0x01 are valid";
                        return EPayloadValidation.InvalidBoolean;
                    }
                    position++;
                    break;

                case CompoundType compound:
                    {
                        var result = validateFields(compound.Subtypes.Select(resolve).ToArray(), data, ref position, takesRest, checkValues, ref reason);
                        if (result != EPayloadValidation.Valid)
                            return result;
                        break;
                    }

                case ListType list:
                    {
                        if (!takesRest)
                            throw new NotSupportedException();
                        var item = resolve(list.ItemType) ?? throw new NotSupportedException();
                        var itemFields = item is CompoundType itemCompound ? itemCompound.Subtypes.Select(resolve).ToArray() : new[] { item };
                        // the number of items is limited by the PDL of the list (min/max items x size of an item), checked before
                        while (position < data.Length)
                        {
                            var result = validateFields(itemFields, data, ref position, false, checkValues, ref reason);
                            if (result != EPayloadValidation.Valid)
                                return result;
                        }
                        break;
                    }

                default:
                    {
                        PDL size = field.GetDataLength();
                        uint? fixedSize = size.Value ?? (size.MinLength.HasValue && size.MinLength == size.MaxLength ? size.MinLength : null);
                        if (fixedSize.HasValue)
                        {
                            if (position + fixedSize.Value > data.Length)
                            {
                                reason = $"PDL {data.Length}, {field.Name} needs {fixedSize} bytes, but only {data.Length - position} are left";
                                return EPayloadValidation.LengthMismatch;
                            }
                            if (checkValues && field is IRawValueCheck check && !check.IsRawValueAllowed(data, position, out string valueReason))
                            {
                                reason = valueReason;
                                return EPayloadValidation.OutOfRange;
                            }
                            position += (int)fixedSize.Value;
                            break;
                        }
                        // a variable field (e.g. a text) takes the rest of the data, its length is covered by the PDL of the define
                        if (!takesRest)
                            throw new NotSupportedException();
                        position = data.Length;
                        break;
                    }
            }
        }
        return EPayloadValidation.Valid;
    }
}
