namespace RDMSharp.Metadata.JSON.OneOfTypes
{
    public interface IIntegerType
    {
        string Name { get; }
        string DisplayName { get; }
        bool? RestrictToLabeled { get; }
        string Notes { get; }
        EIntegerType Type { get; }
        ERDM_SensorUnit? Units { get; }
        int? PrefixPower { get; }
        int? PrefixBase { get; }
        double PrefixMultiplyer { get; }

        bool IsInRange(object number);
        object GetMaximum();
        object GetMinimum();
        object Increment(object number);
        /// <summary>The next value in range after <paramref name="number"/>, over gaps between ranges; <c>null</c> when there is none.</summary>
        object IncrementJumpRange(object number);
    }
}