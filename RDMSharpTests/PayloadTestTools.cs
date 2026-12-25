using RDMSharp.Metadata;

namespace RDMSharpTests;

/// <summary>
/// Builds request payloads with the existing metadata parsing logic (the same way a remote device does),
/// so tests don't have to build the bytes by hand.
/// </summary>
internal static class PayloadTestTools
{
    /// <summary>
    /// The Parameter Data of a SET request for <paramref name="parameter"/> with <paramref name="value"/>.
    /// </summary>
    public static byte[] SetRequestData(ERDM_Parameter parameter, object value)
    {
        var parameterBag = new ParameterBag(parameter);
        var dataTreeBranch = DataTreeBranch.FromObject(value, null, parameterBag, ERDM_Command.SET_COMMAND);
        return MetadataFactory.SetRequestMessageData(parameterBag, dataTreeBranch).SelectMany(data => data).ToArray();
    }

    /// <summary>
    /// The Parameter Data of a GET request for <paramref name="parameter"/> with an index (e.g. the PID for METADATA_JSON).
    /// </summary>
    public static byte[] GetRequestData(ERDM_Parameter parameter, object index)
    {
        var parameterBag = new ParameterBag(parameter);
        var dataTreeBranch = DataTreeBranch.FromObject(index, null, parameterBag, ERDM_Command.GET_COMMAND);
        return MetadataFactory.GetRequestMessageData(parameterBag, dataTreeBranch).SelectMany(data => data).ToArray();
    }

    /// <summary>
    /// The Parameter Data of a GET response for <paramref name="parameter"/> with <paramref name="value"/>.
    /// </summary>
    public static byte[] GetResponseData(ERDM_Parameter parameter, object value)
    {
        var parameterBag = new ParameterBag(parameter);
        var dataTreeBranch = DataTreeBranch.FromObject(value, null, parameterBag, ERDM_Command.GET_COMMAND_RESPONSE);
        return MetadataFactory.GetResponseMessageData(parameterBag, dataTreeBranch).SelectMany(data => data).ToArray();
    }

    /// <summary>
    /// The payload object of a GET response for <paramref name="parameter"/> from its Parameter Data, e.g. as a real device sent it
    /// (also outside of the define, the parser only notes that).
    /// </summary>
    public static T ParseGetResponse<T>(ERDM_Parameter parameter, byte[] data)
    {
        var define = MetadataFactory.GetDefine(new ParameterBag(parameter));
        return (T)MetadataFactory.ParseDataToPayload(define, RDMSharp.Metadata.JSON.Command.ECommandDublicate.GetResponse, data).ParsedObject;
    }
}
