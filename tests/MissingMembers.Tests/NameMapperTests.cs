using System.Collections.Generic;
using Xunit;

namespace OthMods.MissingMembers.Tests;

public class NameMapperTests
{
    private static readonly NameMapper Mapper = new(
        new HashSet<string> { "Assembly-CSharp", "Fusion.Runtime", "Il2Cppmscorlib" },
        new HashSet<string> { "", "VehiclePhysics", "FunCore.Managers", "Il2CppSystem" });

    [Theory]
    [InlineData("Assembly-CSharp", "Assembly-CSharp")]
    [InlineData("Il2CppFusion.Runtime", "Fusion.Runtime")]
    [InlineData("Il2Cppmscorlib", "Il2Cppmscorlib")]
    [InlineData("Il2CppInterop.Runtime", null)]
    [InlineData("MelonLoader", null)]
    public void MapsAnAssemblyNameToTheInteropAssembly(string name, string? expected)
    {
        Assert.Equal(expected, Mapper.GameAssembly(name));
    }

    [Theory]
    [InlineData("Il2Cpp", "")]
    [InlineData("Il2CppVehiclePhysics", "VehiclePhysics")]
    [InlineData("Il2CppFunCore.Managers", "FunCore.Managers")]
    [InlineData("Il2CppSystem", "Il2CppSystem")]
    [InlineData("VehiclePhysics", "VehiclePhysics")]
    [InlineData("Il2CppInterop.Runtime", "Il2CppInterop.Runtime")]
    public void MapsANamespace(string name, string expected)
    {
        Assert.Equal(expected, Mapper.Namespace(name));
    }

    [Theory]
    [InlineData("Il2CppVehiclePhysics.Wheel+Hub", "VehiclePhysics.Wheel/Hub")]
    [InlineData("Car", "Car")]
    [InlineData("Il2Cpp.Car", "Car")]
    public void MapsAReflectionTypeName(string name, string expected)
    {
        Assert.Equal(expected, Mapper.TypeName(name));
    }
}
