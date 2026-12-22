using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace OTH.ModSettings.Core;

/// <summary>Reads the tag a mod attaches to its entry, by the names of its type and fields only (ADR-020).</summary>
internal static class TagReader
{
    public const string TagTypeName = "ModSettingTag";

    /// <summary>
    /// The facts of the first tag of that name, for an entry of that type. The tag is another author's:
    /// <paramref name="warn"/> gets a field of another type or a value the entry cannot take, which is ignored.
    /// </summary>
    public static SettingFacts Read(IEnumerable<object?> tags, Type valueType, Action<string> warn)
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
            Where = Typed<string[]>("Where"),
            CanBeEmpty = Flag("CanBeEmpty"),
            Advanced = Flag("Advanced"),
            Hidden = Flag("Hidden"),
            Restart = Flag("Restart"),
            Choices = Typed<string[]>("Choices") is { } choices && Fit(choices) ? choices : null,
            ChoicesFr = Typed<string[]>("ChoicesFr"),
            Min = Number("Min"),
            Max = Number("Max"),
            Step = Step(),
        };

        object? Field(string name) =>
            tag.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(tag);

        bool Is<T>(string name, out T? value)
        {
            object? given = Field(name);
            value = given is T typed ? typed : default;
            if (given is not null and not T)
            {
                warn($"the tag's field {name} is a {given.GetType().Name}, not a {typeof(T).Name}: ignored");
            }

            return given is T;
        }

        T? Typed<T>(string name)
            where T : class => Is(name, out T? value) ? value : null;

        string? Text(string name) => Typed<string>(name);

        bool? Flag(string name) => Is(name, out bool flag) ? flag : null;

        // Not a number is a field left unsaid.
        double? Number(string name) => Is(name, out double number) && !double.IsNaN(number) ? number : null;

        double? Step()
        {
            double? step = Number("Step");
            if (step is null || (step > 0 && double.IsFinite(step.Value) && (!Setting.IsWhole(valueType) || step.Value % 1 == 0)))
            {
                return step;
            }

            warn($"the tag's step {step} does not suit a {valueType.Name}: ignored");
            return null;
        }

        bool Fit(string[] choices)
        {
            int misfit = Array.FindIndex(choices, choice => choice is null || (Setting.IsNumber(valueType) && !Converts(choice)));
            if (misfit < 0)
            {
                return true;
            }

            warn($"the tag's choice '{choices[misfit]}' is no {valueType.Name}: the choices are ignored");
            return false;
        }

        bool Converts(string choice)
        {
            try
            {
                return Convert.ChangeType(choice, valueType, CultureInfo.InvariantCulture) is not null;
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or InvalidCastException)
            {
                return false;
            }
        }
    }
}
