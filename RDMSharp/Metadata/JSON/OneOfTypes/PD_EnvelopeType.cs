using RDMSharp.RDM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace RDMSharp.Metadata.JSON.OneOfTypes
{
    public class PD_EnvelopeType : CommonPropertiesForNamed
    {
        [JsonPropertyName("name")]
        [JsonPropertyOrder(1)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public override string Name { get; }
        [JsonPropertyName("displayName")]
        [JsonPropertyOrder(2)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public override string DisplayName { get; }
        [JsonPropertyName("notes")]
        [JsonPropertyOrder(4)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public override string Notes { get; }
        [JsonPropertyName("resources")]
        [JsonPropertyOrder(5)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public override string[] Resources { get; }

        [JsonPropertyName("type")]
        [JsonPropertyOrder(3)]
        public string Type { get; }

        [JsonPropertyName("length")]
        [JsonPropertyOrder(6)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public byte? Length { get; }


        [JsonConstructor]
        public PD_EnvelopeType(string name,
                               string displayName,
                               string notes,
                               string[] resources,
                               string type,
                               byte? length) : base()
        {
            if (!"pdEnvelope".Equals(type))
                throw new ArgumentException($"Argument {nameof(type)} has to be \"pdEnvelope\"");

            Name = name;
            DisplayName = displayName;
            Notes = notes;
            Resources = resources;
            Type = type;
            Length = length;
        }

        public override string ToString()
        {
            if (Length.HasValue)
                return $"PDL: {Length} ({Length:X2}) {base.ToString()}".Trim();

            return base.ToString();
        }

        /// <summary>The length byte and the parameter data of another parameter: 1 byte, plus up to 255 (or <see cref="Length"/>) bytes.</summary>
        public override PDL GetDataLength()
        {
            if (Length.HasValue)
                return new PDL((uint)Length.Value + 1);
            return new PDL(1, 256);
        }
        public override IEnumerable<byte[]> ParsePayloadToData(DataTree dataTree)
        {
            byte[] pd = dataTree.Value as byte[] ?? Array.Empty<byte>();
            if (pd.Length > byte.MaxValue)
                throw new ArithmeticException($"The parameter data of {Name} has {pd.Length} bytes, an envelope holds 255 at most");
            byte[] data = new byte[pd.Length + 1];
            data[0] = (byte)pd.Length;
            Array.Copy(pd, 0, data, 1, pd.Length);
            return Tools.EncaseData(data);
        }
        /// <summary>The length byte (PDL) and as many bytes of parameter data, as <see cref="byte"/>[].</summary>
        public override DataTree ParseDataToPayload(ref byte[] data)
        {
            List<DataTreeIssue> issueList = new List<DataTreeIssue>();
            if (data.Length == 0)
            {
                issueList.Add(new DataTreeIssue("No length byte of the envelope"));
                return new DataTree(Name, 0, Array.Empty<byte>(), issueList.ToArray());
            }
            int pdl = data[0];
            if (Length.HasValue && pdl != Length.Value)
                issueList.Add(new DataTreeIssue($"The envelope has {pdl} bytes, but {nameof(Length)} is {Length}"));
            if (pdl > data.Length - 1)
            {
                issueList.Add(new DataTreeIssue($"The envelope has {pdl} bytes, but only {data.Length - 1} follow"));
                pdl = data.Length - 1;
            }
            byte[] pd = new byte[pdl];
            Array.Copy(data, 1, pd, 0, pdl);
            data = data.Skip(pdl + 1).ToArray();
            return new DataTree(Name, 0, pd, issueList.Count != 0 ? issueList.ToArray() : null);
        }
    }
}
