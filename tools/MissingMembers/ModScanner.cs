using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace OthMods.MissingMembers;

/// <summary>What a mod uses of the game, and the reflection calls whose target could not be read.</summary>
internal sealed record ModScan(IReadOnlyList<Reference> References, IReadOnlyList<string> NotChecked);

/// <summary>Reads a mod assembly: its compiled references, its Harmony patch attributes and its reflection calls.</summary>
internal static class ModScanner
{
    // Where references found only in the metadata tables (a signature, a base type) are said to be used.
    private const string Metadata = "(signatures)";

    /// <param name="searchDirectories">Where Cecil finds the assemblies an attribute's enum argument needs.</param>
    /// <param name="isGameType">Whether the game has a type of that index name, in any assembly.</param>
    public static ModScan Scan(string path, TypeNames names, Func<string, bool> isGameType, IEnumerable<string> searchDirectories)
    {
        using var resolver = new DefaultAssemblyResolver();
        foreach (string directory in searchDirectories.Where(Directory.Exists))
            resolver.AddSearchDirectory(directory);
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var module = ModuleDefinition.ReadModule(
            new MemoryStream(File.ReadAllBytes(path)), new ReaderParameters { AssemblyResolver = resolver });

        var references = new List<Reference>();
        var notChecked = new List<string>();
        var reflection = new ReflectionCallScanner(new ReflectionTargets(names, isGameType, references.Add, notChecked.Add));
        List<TypeDefinition> types = module.Types.SelectMany(WithNested).ToList();
        foreach (MethodDefinition method in types.SelectMany(t => t.Methods).Where(m => m.HasBody))
        {
            string location = ReflectionCallScanner.Location(method);
            foreach (Instruction instruction in method.Body.Instructions)
                AddOperand(instruction.Operand, names, location, references);
            reflection.Scan(method);
        }
        foreach (TypeDefinition type in types)
            HarmonyPatches.Scan(type, names, references.Add, notChecked.Add);

        // A type whose members the code uses is placed by them: its entry in the type table adds nothing.
        var seen = references
            .SelectMany(r => new[] { r.Describe(), Reference.ToType(r.TypeName, r.Assembly, r.Location).Describe() })
            .ToHashSet();
        foreach (TypeReference type in module.GetTypeReferences())
            AddIfUnseen(TypeReferenceOf(type, names, Metadata), seen, references);
        foreach (MemberReference member in module.GetMemberReferences())
            AddIfUnseen(MemberReferenceOf(member, names, Metadata), seen, references);
        return new ModScan(references, notChecked.Distinct().ToList());
    }

    private static void AddOperand(object? operand, TypeNames names, string location, List<Reference> references)
    {
        Reference? reference = operand switch
        {
            TypeReference type => TypeReferenceOf(type, names, location),
            MemberReference member => MemberReferenceOf(member, names, location),
            _ => null,
        };
        if (reference is not null)
            references.Add(reference);
    }

    private static void AddIfUnseen(Reference? reference, HashSet<string> seen, List<Reference> references)
    {
        if (reference is not null && seen.Add(reference.Describe()))
            references.Add(reference);
    }

    private static Reference? TypeReferenceOf(TypeReference type, TypeNames names, string location)
    {
        GameTypeName? game = names.GameType(ElementOf(type));
        return game is null ? null : Reference.ToType(game.Name, game.Assembly, location);
    }

    private static Reference? MemberReferenceOf(MemberReference member, TypeNames names, string location)
    {
        if (member is GenericInstanceMethod generic)
            member = generic.ElementMethod;
        // The runtime supplies the members of multi-dimensional arrays: no assembly declares them.
        if (member.DeclaringType is null or ArrayType)
            return null;
        GameTypeName? type = names.GameType(member.DeclaringType);
        if (type is null)
            return null;
        return member switch
        {
            MethodReference method => new Reference(ReferenceKind.Method, type.Name, method.Name,
                method.Parameters.Select(p => names.Format(p.ParameterType)).ToList(), location)
            {
                Assembly = type.Assembly,
                ValueType = names.Format(method.ReturnType),
            },
            FieldReference field => new Reference(ReferenceKind.Field, type.Name, field.Name, null, location)
            {
                Assembly = type.Assembly,
                ValueType = names.Format(field.FieldType),
            },
            _ => null,
        };
    }

    /// <summary>The named type under arrays, pointers and by-reference markers.</summary>
    private static TypeReference ElementOf(TypeReference type)
    {
        while (type is TypeSpecification { ElementType: not null } specification and not GenericInstanceType)
            type = specification.ElementType;
        return type;
    }

    private static IEnumerable<TypeDefinition> WithNested(TypeDefinition type) =>
        type.NestedTypes.SelectMany(WithNested).Prepend(type);
}
