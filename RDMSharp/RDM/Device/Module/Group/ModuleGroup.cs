using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.RDM.Device.Module;

/// <summary>
/// Marks an interface that several modules with the same meaning implement: the module of the ESTA parameter and the ones of the
/// manufacturers that have a parameter of their own for it (e.g. <see cref="ICurveModule"/>: CURVE and the "Dimmer Curve" of a
/// manufacturer). A controller shows them together under <see cref="Name"/>, e.g. in one column; the modules keep their own names.
/// </summary>
[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
public sealed class ModuleGroupAttribute : Attribute
{
    /// <summary>The name of the group: the <see cref="IModule.Name"/> of the module of the ESTA parameter, if there is one.</summary>
    public string Name { get; }
    public string DisplayName { get; }

    public ModuleGroupAttribute(string name, string displayName)
    {
        Name = name;
        DisplayName = displayName;
    }
}

/// <summary>The group a module belongs to: the interface with a <see cref="ModuleGroupAttribute"/> it implements.</summary>
public sealed class ModuleGroup
{
    private static readonly ConcurrentDictionary<Type, ModuleGroup> groups = new();

    public Type Interface { get; }
    public string Name { get; }
    public string DisplayName { get; }

    /// <summary>A group whose interface has no <see cref="ModuleGroupAttribute"/>, e.g. one of a project that does not reference this library.</summary>
    public ModuleGroup(Type type, string name, string displayName)
    {
        ArgumentNullException.ThrowIfNull(type);
        Interface = type;
        Name = name;
        DisplayName = displayName;
    }

    /// <summary>The group of <paramref name="module"/>, <c>null</c> if it belongs to none.</summary>
    public static ModuleGroup Of(IModule module) => module is null ? null : Of(module.GetType());

    /// <summary>The group of a type of modules or of the interface itself, <c>null</c> if it belongs to none.</summary>
    public static ModuleGroup Of(Type type) => type is null ? null : groups.GetOrAdd(type, find);

    private static ModuleGroup find(Type type)
    {
        IEnumerable<Type> interfaces = type.IsInterface ? type.GetInterfaces().Prepend(type) : type.GetInterfaces();
        foreach (var candidate in interfaces.OrderBy(i => i.FullName, StringComparer.Ordinal))
            if (candidate.GetCustomAttributes(typeof(ModuleGroupAttribute), false).FirstOrDefault() is ModuleGroupAttribute attribute)
                return new ModuleGroup(candidate, attribute.Name, attribute.DisplayName);
        return null;
    }

    /// <summary>
    /// The module that stands for the group on a device with several of them (e.g. CURVE and a curve of the manufacturer): the one of
    /// the ESTA parameter, else the one with the lowest parameter.
    /// </summary>
    public IModule Leading(IEnumerable<IModule> modules)
        => modules.Where(Interface.IsInstanceOfType)
            .OrderBy(m => string.Equals(m.Name, Name, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(m => m is IParameterIDModule { SupportedParameters.Count: > 0 } parameters ? parameters.SupportedParameters.Min(p => (ushort)p) : ushort.MaxValue)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .FirstOrDefault();

    public override string ToString() => DisplayName;
}
