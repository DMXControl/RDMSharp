using System;
using System.Collections.Generic;
using System.Linq;

namespace RDMSharp.Metadata;

#pragma warning disable CS8632
public readonly struct DataTree : IEquatable<DataTree>
{
    public readonly string Name;
    public readonly uint Index;
    public readonly object? Value;
    public readonly string? Unit;
    public readonly bool IsCompound;
    public readonly bool IsList;
    public readonly DataTreeValueLabel[]? Labels;
    public readonly DataTree[]? Children;
    public readonly DataTreeIssue[]? Issues;

    private DataTree(string name, uint index, DataTreeIssue[]? issues = null, bool isCompound = false, bool isList = false)
    {
        Name = name;
        Index = index;
        Issues = issues;
        IsCompound = isCompound;
        IsList = isList;
    }
    public DataTree(DataTree dataTree, uint index) : this(dataTree.Name, index, dataTree.Issues, dataTree.IsCompound, dataTree.IsList)
    {
        Value = dataTree.Value;
        Unit = dataTree.Unit;
        Labels = dataTree.Labels;
        Children = dataTree.Children;
    }
    public DataTree(string name, uint index, object value, DataTreeIssue[]? issues = null, string unit = null, DataTreeValueLabel[] labels = null, bool isCompound = false, bool isList = false) : this(name, index, issues, isCompound, isList)
    {
        if (value is IEnumerable<DataTree> || value is DataTree[] children)
            throw new ArgumentException($"Use other Constructor if you use {nameof(Children)}");

        Value = value;
        Unit = unit;
        Labels = labels;
    }

    public DataTree(string name, uint index, DataTree[] children, DataTreeIssue[]? issues = null, bool isCompound = false, bool isList = false) : this(name, index, issues, isCompound, isList)
    {
        Children = children;
    }

    public override string ToString()
    {
        return $"[{Index}] {Name}: {Value}{Unit}";
    }

    public override bool Equals(object obj)
    {
        return obj is DataTree tree && Equals(tree);
    }

    public bool Equals(DataTree other)
    {
        return Name == other.Name &&
               Index == other.Index &&
               valueEquals(Value, other.Value) &&
               compairArrays(this, other);

        // a byte[] value (bytes field) is compared by its content, not by its reference
        static bool valueEquals(object a, object b)
            => a is byte[] ba && b is byte[] bb ? ba.SequenceEqual(bb) : EqualityComparer<object>.Default.Equals(a, b);

        bool compairArrays(DataTree _this, DataTree other)
        {
            if (_this.Children != null)
            {
                if (!_this.Children.SequenceEqual(other.Children))
                    return false;
            }
            else if (other.Children != null)
                return false;
            if (_this.Issues != null)
            {
                if (!_this.Issues.SequenceEqual(other.Issues))
                    return false;
            }
            else if (other.Issues != null)
                return false;

            return true;
        }
    }

    public override int GetHashCode()
    {
        // only what Equals compares by value: Children and Issues are arrays, their hash code would be the one of the reference
        return HashCode.Combine(Name, Index, Value is byte[] ? null : Value);
    }

    public static bool operator ==(DataTree left, DataTree right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(DataTree left, DataTree right)
    {
        return !(left == right);
    }
}
#pragma warning restore CS8632