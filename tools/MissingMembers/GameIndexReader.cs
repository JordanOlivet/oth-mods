using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace OthMods.MissingMembers;

/// <summary>Reads the game's types and members from BepInEx's interop assemblies.</summary>
internal static class GameIndexReader
{
    public static (GameIndex Index, NameMapper Mapper) Read(string interopDirectory)
    {
        var modules = new List<ModuleDefinition>();
        try
        {
            foreach (string path in Directory.EnumerateFiles(interopDirectory)
                .Where(p => string.Equals(Path.GetExtension(p), ".dll", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal))
            {
                modules.Add(ReadModule(path));
            }
            List<TypeDefinition> types = modules.SelectMany(m => m.Types).SelectMany(WithNested).ToList();
            var mapper = new NameMapper(
                modules.Select(m => m.Assembly.Name.Name).ToHashSet(),
                types.Where(t => !t.IsNested).Select(t => t.Namespace).ToHashSet());
            var names = new TypeNames(mapper);
            var index = new GameIndex();
            foreach (TypeDefinition type in types)
                Add(index, names, type);
            return (index, mapper);
        }
        finally
        {
            foreach (ModuleDefinition module in modules)
                module.Dispose();
        }
    }

    private static void Add(GameIndex index, TypeNames names, TypeDefinition type)
    {
        GameType entry = index.AddType(
            type.Module.Assembly.Name.Name, names.Format(type), type.BaseType is null ? null : names.GameType(type.BaseType));
        foreach (MethodDefinition method in type.Methods)
            entry.AddMethod(method.Name, method.Parameters.Select(p => names.Format(p.ParameterType)).ToList(), names.Format(method.ReturnType));
        foreach (FieldDefinition field in type.Fields)
            entry.AddField(field.Name, names.Format(field.FieldType));
        foreach (PropertyDefinition property in type.Properties)
            entry.Properties.Add(property.Name);
    }

    /// <summary>A game file that is not an assembly makes the whole index wrong, so the run stops on it.</summary>
    private static ModuleDefinition ReadModule(string path)
    {
        try
        {
            return ModuleDefinition.ReadModule(path, new ReaderParameters { ReadSymbols = false });
        }
        catch (BadImageFormatException error)
        {
            throw new InvalidDataException($"{path} is not a .NET assembly; BepInEx regenerates its interop at the next launch", error);
        }
    }

    private static IEnumerable<TypeDefinition> WithNested(TypeDefinition type) =>
        type.NestedTypes.SelectMany(WithNested).Prepend(type);
}
