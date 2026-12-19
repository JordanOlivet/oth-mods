using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

namespace OthMods.MissingMembers;

/// <summary>
/// Reads the targets of Harmony's [HarmonyPatch] attributes. Harmony merges the attributes of a patch class with those
/// of each of its methods, so a class attribute can give the type and a method attribute the name.
/// </summary>
internal static class HarmonyPatches
{
    private const string Attribute = "HarmonyLib.HarmonyPatch";

    // HarmonyLib.MethodType: Normal, Getter, Setter, Constructor, StaticConstructor, Enumerator, Async.
    private const int Getter = 1;
    private const int Setter = 2;
    private const int Constructor = 3;
    private const int StaticConstructor = 4;

    private sealed record Target(TypeReference? Type, string? Name, int MethodType, IReadOnlyList<string>? ArgumentTypes);

    public static void Scan(TypeDefinition type, TypeNames names, Action<Reference> found, Action<string> notChecked)
    {
        Target? classTarget = Merge(null, type.CustomAttributes, type.FullName, names, notChecked);
        bool methodTargets = false;
        foreach (MethodDefinition method in type.Methods)
        {
            string location = ReflectionCallScanner.Location(method);
            Target? target = Merge(classTarget, method.CustomAttributes, location, names, notChecked);
            if (ReferenceEquals(target, classTarget))
                continue;
            methodTargets = true;
            Report(target!, location, names, found, notChecked);
        }
        if (classTarget is not null && !methodTargets)
            Report(classTarget, type.FullName, names, found, notChecked);
    }

    /// <summary>The target given by the attributes merged onto <paramref name="outer"/>; outer itself when none.</summary>
    private static Target? Merge(
        Target? outer, IEnumerable<CustomAttribute> attributes, string location, TypeNames names, Action<string> notChecked)
    {
        Target? target = outer;
        foreach (CustomAttribute attribute in attributes.Where(a => a.AttributeType.FullName == Attribute))
        {
            target ??= new Target(null, null, 0, null);
            try
            {
                foreach (CustomAttributeArgument argument in attribute.ConstructorArguments)
                    target = Apply(target, argument, names);
            }
            catch (AssemblyResolutionException error)
            {
                // Cecil needs an enum argument's assembly to read the attribute; one attribute must not stop the mod.
                notChecked($"[HarmonyPatch] in {location}: cannot be read, assembly {error.AssemblyReference.Name} not found");
            }
        }
        return target;
    }

    private static Target Apply(Target target, CustomAttributeArgument argument, TypeNames names) => argument.Value switch
    {
        TypeReference type => target with { Type = type },
        string name => target with { Name = name },
        CustomAttributeArgument[] items when argument.Type.GetElementType().FullName == "System.Type" =>
            target with { ArgumentTypes = items.Select(i => names.Format((TypeReference)i.Value)).ToList() },
        // Ref and out markers change the signature: checking the name only avoids a false report.
        CustomAttributeArgument[] when argument.Type.GetElementType().FullName == "HarmonyLib.ArgumentType" =>
            target with { ArgumentTypes = null },
        int methodType when argument.Type.FullName == "HarmonyLib.MethodType" => target with { MethodType = methodType },
        _ => target,
    };

    private static void Report(Target target, string location, TypeNames names, Action<Reference> found, Action<string> notChecked)
    {
        if (target.Type is null)
        {
            // The target then comes from a TargetMethod() the patch class computes at run time.
            if (target.Name is not null)
                notChecked($"[HarmonyPatch(?, \"{target.Name}\")] in {location}");
            return;
        }
        GameTypeName? type = names.GameType(target.Type);
        if (type is null)
            return;
        Reference reference = target.MethodType switch
        {
            Getter or Setter when target.Name is not null =>
                new Reference(ReferenceKind.Property, type.Name, target.Name, null, location),
            Constructor => new Reference(ReferenceKind.Method, type.Name, ".ctor", target.ArgumentTypes, location),
            StaticConstructor => new Reference(ReferenceKind.Method, type.Name, ".cctor", Array.Empty<string>(), location),
            _ when target.Name is not null =>
                new Reference(ReferenceKind.Method, type.Name, target.Name, target.ArgumentTypes, location),
            _ => Reference.ToType(type.Name, null, location),
        };
        found(reference with { Assembly = type.Assembly });
    }
}
