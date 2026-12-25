using System;

namespace RDMSharp
{
    public readonly struct ParameterUpdatedBag
    {
        public readonly ERDM_Parameter Parameter;
        public readonly object Index;
        public readonly DateTime Timestamp;
        public ParameterUpdatedBag(in ERDM_Parameter parameter, in object index = null)
            : this(parameter, index, DateTime.UtcNow)
        {
        }
        /// <param name="timestamp">When the parameter was read last; <see cref="DateTime.MinValue"/> makes it due at once.</param>
        public ParameterUpdatedBag(in ERDM_Parameter parameter, in object index, in DateTime timestamp)
        {
            Parameter = parameter;
            Index = index;
            Timestamp = timestamp;
        }
        public override string ToString()
        {
            if (Index == null)
                return $"{Parameter} [{Timestamp}]";

            return $"{Parameter} ({Index}) [{Timestamp}]";
        }
    }
}