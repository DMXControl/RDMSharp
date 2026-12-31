using System.Globalization;
using System.Text.RegularExpressions;

namespace RDMSharp.RDM.Device.Module;

/// <summary>The frequency the output is modulated with: MODULATION_FREQUENCY of E1.37-1 or a parameter of the manufacturer (e.g. "PWM Frequency", "Refresh Rate").</summary>
[ModuleGroup("ModulationFrequency", "Modulation Frequency")]
public interface IModulationFrequencyModule : IModule
{
    /// <summary>The frequency in Hz; <c>null</c> until it is known, or when the device tells no frequency (e.g. "Off").</summary>
    double? Frequency { get; }

    /// <summary>The frequency in the text of the current choice; <c>null</c> without a text, a number alone is no frequency.</summary>
    static double? HertzOf(ISelectionModule selection)
        => selection.CurrentId is byte id && selection.IdDescriptionPair.TryGetValue(id, out string text) ? HertzOf(text) : null;

    /// <summary>The frequency in the text of a choice, in Hz: "900Hz", "1.2K", "15 kHz", "65882.33"; <c>null</c> for any other text.</summary>
    static double? HertzOf(string text)
    {
        var match = Regex.Match(text ?? string.Empty, @"^\s*(\d+(?:\.\d+)?)\s*(k?)(?:hz)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * (match.Groups[2].Length != 0 ? 1000 : 1) : null;
    }
}
