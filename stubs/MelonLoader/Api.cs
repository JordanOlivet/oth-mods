using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using MelonLoader.Preferences;

namespace MelonLoader
{
    public sealed class MelonInfoAttribute : Attribute
    {
        public string Name => throw new NotSupportedException();

        public string Version => throw new NotSupportedException();

        public string Author => throw new NotSupportedException();
    }

    public abstract class MelonBase
    {
        public MelonInfoAttribute Info => throw new NotSupportedException();
    }

    public abstract class MelonTypeBase<T> : MelonBase
        where T : MelonTypeBase<T>
    {
        public static ReadOnlyCollection<T> RegisteredMelons => throw new NotSupportedException();
    }

    public abstract class MelonMod : MelonTypeBase<MelonMod>
    {
    }

    public static class MelonPreferences
    {
        public static readonly List<MelonPreferences_Category> Categories = null!;
    }

    public class MelonPreferences_Category
    {
        public readonly List<MelonPreferences_Entry> Entries = null!;

        internal MelonPreferences_Category()
        {
        }

        public string Identifier => throw new NotSupportedException();

        public bool IsHidden => throw new NotSupportedException();

        public void SaveToFile(bool printmsg = true) => throw new NotSupportedException();
    }

    public abstract class MelonPreferences_Entry
    {
        public string Identifier => throw new NotSupportedException();

        public string DisplayName => throw new NotSupportedException();

        public string? Description => throw new NotSupportedException();

        public bool IsHidden => throw new NotSupportedException();

        public ValueValidator? Validator => throw new NotSupportedException();

        public abstract object? BoxedValue { get; set; }

        public abstract Type GetReflectedType();
    }
}

namespace MelonLoader.Preferences
{
    public abstract class ValueValidator
    {
    }

    public interface IValueRange
    {
        object MinValue { get; }

        object MaxValue { get; }
    }
}
