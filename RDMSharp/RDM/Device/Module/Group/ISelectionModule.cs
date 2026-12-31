using System.Collections.Generic;
using System.Threading.Tasks;

namespace RDMSharp.RDM.Device.Module;

/// <summary>A setting that is one of a few numbered choices with a text for each, whatever parameter it comes from.</summary>
public interface ISelectionModule : IModule
{
    /// <summary>The number of the choice, <c>null</c> until it is known. Numbers mean something on one device only: compare devices by <see cref="CurrentText"/>.</summary>
    byte? CurrentId { get; }
    /// <summary>The text of every choice by its number.</summary>
    IReadOnlyDictionary<byte, string> IdDescriptionPair { get; }
    /// <summary>The text of the choice (its number, if it has no text), <c>null</c> until it is known.</summary>
    string CurrentText => CurrentId is byte id ? IdDescriptionPair.TryGetValue(id, out string text) ? text : id.ToString() : null;
    /// <summary>Sets the choice; on a remote device <c>true</c> when the device accepted it.</summary>
    Task<bool> SetValueAsync(byte id);
}
