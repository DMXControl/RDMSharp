using RDMSharp.Metadata.JSON.Converter;
using RDMSharp.RDM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace RDMSharp.Metadata.JSON.OneOfTypes
{
    [JsonConverter(typeof(OneOfTypesConverter))]
    public readonly struct OneOfTypes
    {
        public readonly CommonPropertiesForNamed ObjectType;
        public readonly BitFieldType BitFieldType { get; }
        public readonly BytesType BytesType { get; }
        public readonly BooleanType BooleanType { get; }
        public readonly IntegerType<byte> IntegerType_UInt8 { get; }
        public readonly IntegerType<sbyte> IntegerType_Int8 { get; }
        public readonly IntegerType<ushort> IntegerType_UInt16 { get; }
        public readonly IntegerType<short> IntegerType_Int16 { get; }
        public readonly IntegerType<uint> IntegerType_UInt32 { get; }
        public readonly IntegerType<int> IntegerType_Int32 { get; }
        public readonly IntegerType<ulong> IntegerType_UInt64 { get; }
        public readonly IntegerType<long> IntegerType_Int64 { get; }
#if NET7_0_OR_GREATER
        public readonly IntegerType<UInt128> IntegerType_UInt128 { get; }
        public readonly IntegerType<Int128> IntegerType_Int128 { get; }
#endif
        public readonly ReferenceType? ReferenceType { get; }
        public readonly ListType ListType { get; }
        public readonly CompoundType CompoundType { get; }
        public readonly StringType StringType { get; }
        public readonly PD_EnvelopeType PD_EnvelopeType { get; }

        public OneOfTypes(BitFieldType bitFieldType)
        {
            BitFieldType = bitFieldType;
            ObjectType = bitFieldType;
        }
        public OneOfTypes(BytesType bytesType)
        {
            BytesType = bytesType;
            ObjectType = bytesType;
        }
        public OneOfTypes(BooleanType booleanType)
        {
            BooleanType = booleanType;
            ObjectType = booleanType;
        }
        public OneOfTypes(IntegerType<byte> integerType_UInt8)
        {
            IntegerType_UInt8 = integerType_UInt8;
            ObjectType = integerType_UInt8;
        }
        public OneOfTypes(IntegerType<sbyte> integerType_Int8)
        {
            IntegerType_Int8 = integerType_Int8;
            ObjectType = integerType_Int8;
        }
        public OneOfTypes(IntegerType<ushort> integerType_UInt16)
        {
            IntegerType_UInt16 = integerType_UInt16;
            ObjectType = integerType_UInt16;
        }
        public OneOfTypes(IntegerType<short> integerType_Int16)
        {
            IntegerType_Int16 = integerType_Int16;
            ObjectType = integerType_Int16;
        }
        public OneOfTypes(IntegerType<uint> integerType_UInt32)
        {
            IntegerType_UInt32 = integerType_UInt32;
            ObjectType = integerType_UInt32;
        }
        public OneOfTypes(IntegerType<int> integerType_Int32)
        {
            IntegerType_Int32 = integerType_Int32;
            ObjectType = integerType_Int32;
        }
        public OneOfTypes(IntegerType<ulong> integerType_UInt64)
        {
            IntegerType_UInt64 = integerType_UInt64;
            ObjectType = integerType_UInt64;
        }
        public OneOfTypes(IntegerType<long> integerType_Int64)
        {
            IntegerType_Int64 = integerType_Int64;
            ObjectType = integerType_Int64;
        }
#if NET7_0_OR_GREATER
        public OneOfTypes(IntegerType<UInt128> integerType_UInt128)
        {
            IntegerType_UInt128 = integerType_UInt128;
            ObjectType = integerType_UInt128;
        }
        public OneOfTypes(IntegerType<Int128> integerType_Int128)
        {
            IntegerType_Int128 = integerType_Int128;
            ObjectType = integerType_Int128;
        }
#endif
        public OneOfTypes(ReferenceType referenceType)
        {
            ReferenceType = referenceType;
        }
        public OneOfTypes(StringType stringType)
        {
            StringType = stringType;
            ObjectType = stringType;
        }
        public OneOfTypes(ListType listType)
        {
            ListType = listType;
            ObjectType = listType;
        }
        public OneOfTypes(CompoundType compoundType)
        {
            CompoundType = compoundType;
            ObjectType = compoundType;
        }
        public OneOfTypes(PD_EnvelopeType pdEnvelopeType)
        {
            PD_EnvelopeType = pdEnvelopeType;
            ObjectType = pdEnvelopeType;
        }

        public bool IsEmpty()
        {
            return getObjectType() == null;
        }
        public PDL GetDataLength()
        {
            return getObjectType()?.GetDataLength() ?? new PDL();
        }
        public IEnumerable<byte[]> ParsePayloadToData(DataTree dataTree)
        {
            return getObjectType().ParsePayloadToData(dataTree);
        }
        public DataTree ParseDataToPayload(ref byte[] data)
        {
            return getObjectType().ParseDataToPayload(ref data);
        }

        /// <summary>
        /// Parses the field at <paramref name="index"/> of a sequence of fields (fields of a Command or subtypes of a Compound).
        /// A field without a fixed length (e.g. variable <c>bytes</c>) normally consumes all remaining data.
        /// If all following fields have a fixed length (e.g. a trailing 2 byte <c>packet_crc</c>),
        /// the variable field only gets the data in front of these trailing fields.
        /// </summary>
        internal static DataTree ParseFieldDataToPayload(OneOfTypes[] fields, int index, ref byte[] data)
        {
            OneOfTypes field = fields[index];
            if (!field.GetDataLength().Value.HasValue
                && tryGetFixedLengthOfFields(fields, index + 1, out uint trailingLength)
                && trailingLength != 0
                && data.Length >= trailingLength)
            {
                int fieldLength = data.Length - (int)trailingLength;
                byte[] fieldData = data.Take(fieldLength).ToArray();
                byte[] trailingData = data.Skip(fieldLength).ToArray();
                DataTree dataTree = field.ParseDataToPayload(ref fieldData);
                if (fieldData.Length != 0)
                {
                    // The variable field did not consume its whole range (e.g. more data than maxLength).
                    // The rest is discarded, so the following fixed fields are still read at the right position.
                    dataTree = addIssue(dataTree, new DataTreeIssue($"{fieldData.Length} Byte(s) between {dataTree.Name} and the following fixed length fields were not consumed and are ignored"));
                }
                data = trailingData;
                return dataTree;
            }
            return field.ParseDataToPayload(ref data);
        }
        private static DataTree addIssue(DataTree dataTree, DataTreeIssue issue)
        {
            DataTreeIssue[] issues = (dataTree.Issues ?? Array.Empty<DataTreeIssue>()).Append(issue).ToArray();
            if (dataTree.Children != null)
                return new DataTree(dataTree.Name, dataTree.Index, dataTree.Children, issues, dataTree.IsCompound, dataTree.IsList);
            return new DataTree(dataTree.Name, dataTree.Index, dataTree.Value, issues, dataTree.Unit, dataTree.Labels, dataTree.IsCompound, dataTree.IsList);
        }
        private static bool tryGetFixedLengthOfFields(OneOfTypes[] fields, int startIndex, out uint length)
        {
            length = 0;
            for (int i = startIndex; i < fields.Length; i++)
            {
                if (fields[i].IsEmpty())
                    return false;
                PDL pdl = fields[i].GetDataLength();
                if (!pdl.Value.HasValue)
                    return false;
                length += pdl.Value.Value;
            }
            return true;
        }
        private CommonPropertiesForNamed getObjectType()
        {
            return ObjectType ?? ReferenceType?.ReferencedObject;
        }

        public bool TryGetLabeledIntegerTypes(out LabeledIntegerType[] labeledIntegerTypes)
        {
            labeledIntegerTypes = null;
            if (IntegerType_UInt8 is not null)
                labeledIntegerTypes = IntegerType_UInt8.Labels;
            else if (IntegerType_Int8 is not null)
                labeledIntegerTypes = IntegerType_Int8.Labels;
            else if (IntegerType_UInt16 is not null)
                labeledIntegerTypes = IntegerType_UInt16.Labels;
            else if (IntegerType_Int16 is not null)
                labeledIntegerTypes = IntegerType_Int16.Labels;
            else if (IntegerType_UInt32 is not null)
                labeledIntegerTypes = IntegerType_UInt32.Labels;
            else if (IntegerType_Int32 is not null)
                labeledIntegerTypes = IntegerType_Int32.Labels;
            else if (IntegerType_UInt64 is not null)
                labeledIntegerTypes = IntegerType_UInt64.Labels;
            else if (IntegerType_Int64 is not null)
                labeledIntegerTypes = IntegerType_Int64.Labels;

#if NET7_0_OR_GREATER
            else if (IntegerType_UInt128 is not null)
                labeledIntegerTypes = IntegerType_UInt128.Labels;
            else if (IntegerType_Int128 is not null)
                labeledIntegerTypes = IntegerType_Int128.Labels;
            else
                labeledIntegerTypes = null;
#endif

            return labeledIntegerTypes is not null;
        }
        public bool TryGetLabeledBooleanTypes(out LabeledBooleanType[] labeledBooleanTypes)
        {
            labeledBooleanTypes = null;
            if (BooleanType is not null)
                labeledBooleanTypes =  BooleanType.Labels;
            return labeledBooleanTypes is not null;
        }

        public override string ToString()
        {
            return getObjectType()?.ToString();
        }
    }
}