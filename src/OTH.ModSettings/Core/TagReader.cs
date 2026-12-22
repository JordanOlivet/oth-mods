using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OTH.ModSettings.Core;

/// <summary>Reads the tag a mod attaches to its entry, by the names of its type and fields only (ADR-020).</summary>
internal static class TagReader
{
    public const string TagTypeName = "ModSettingTag";

    /// <summary>The facts of the first tag of that name; <paramref name="warn"/> gets a field of another type.</summary>
    public static SettingFacts Read(IEnumerable<object?> tags, Action<string> warn)
    {
        object? tag = tags.FirstOrDefault(candidate => candidate?.GetType().Name == TagTypeName);
        if (tag is null)
        {
            return SettingFacts.None;
        }

        return new SettingFacts
        {
            Name = Text("Name"),
            NameFr = Text("NameFr"),
            DescriptionFr = Text("DescriptionFr"),
            SectionFr = Text("SectionFr"),
            Kind = Text("Kind"),
            Where = Field("Where") is string[] places ? places : null,
            CanBeEmpty = Flag("CanBeEmpty"),
            Advanced = Flag("Advanced"),
            Hidden = Flag("Hidden"),
            Restart = Flag("Restart"),
            Choices = Field("Choices") is string[] choices ? choices : null,
            ChoicesFr = Field("ChoicesFr") is string[] choicesFr ? choicesFr : null,
            Min = Number("Min"),
            Max = Number("Max"),
            Step = Number("Step"),
        };

        object? Field(string name) =>
            tag.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(tag);

        T? Typed<T>(string name)
            where T : class
        {
            object? value = Field(name);
            if (value is not null and not T)
            {
                warn($"the tag's field {name} is a {value.GetType().Name}, not a {typeof(T).Name}: ignored");
            }

            return value as T;
        }

        string? Text(string name) => Typed<string>(name);

        bool? Flag(string name) => Typed<object>(name) is bool flag ? flag : null;

        double? Number(string name) => Typed<object>(name) is double number && !double.IsNaN(number) ? number : null;
    }
}
