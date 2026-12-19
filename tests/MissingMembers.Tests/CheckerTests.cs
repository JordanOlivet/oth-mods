using System.Linq;
using Xunit;

namespace OthMods.MissingMembers.Tests;

public class CheckerTests
{
    private static GameIndex Game()
    {
        var index = new GameIndex();
        GameType vehicle = index.AddType("Game", "Vehicle", null);
        vehicle.AddMethod("Honk", Strings.Of("System.Int32"), "System.Void");
        vehicle.Properties.Add("Speed");
        GameType car = index.AddType("Game", "Car", new GameTypeName("Game", "Vehicle"));
        car.AddMethod("Drive", Strings.Of("System.Single", "System.Boolean"), "System.Void");
        car.AddField("fuel", "System.Single");
        return index;
    }

    private static Reference Method(string type, string name, params string[] parameters) =>
        new(ReferenceKind.Method, type, name, parameters, "Mod.Use");

    [Fact]
    public void FindsAMemberDeclaredOnABaseType()
    {
        Assert.Empty(Checker.Check(Game(), new[]
        {
            Method("Car", "Honk", "System.Int32"),
            new Reference(ReferenceKind.Property, "Car", "Speed", null, "Mod.Use"),
            new Reference(ReferenceKind.Field, "Car", "fuel", null, "Mod.Use"),
        }));
    }

    [Fact]
    public void AcceptsAnyOverloadWhenNoParametersAreGiven()
    {
        Assert.Empty(Checker.Check(Game(), new[] { new Reference(ReferenceKind.Method, "Car", "Drive", null, "Mod.Use") }));
    }

    [Fact]
    public void ReportsOneFindingPerReferenceWithEachPlaceOnce()
    {
        var references = new[]
        {
            Method("Car", "Drive", "System.Single") with { Location = "Mod.A" },
            Method("Car", "Drive", "System.Single") with { Location = "Mod.B" },
            Method("Car", "Drive", "System.Single") with { Location = "Mod.A" },
        };

        Finding finding = Assert.Single(Checker.Check(Game(), references));

        Assert.Equal("method Car.Drive(System.Single)", finding.Description);
        Assert.Equal(Strings.Of("Mod.A", "Mod.B"), finding.Locations);
        Assert.Equal(Strings.Of("Drive(System.Single, System.Boolean) : System.Void"), finding.GameHasNow);
    }

    [Fact]
    public void ReportsAMemberOfAMissingTypeAsThatType()
    {
        var findings = Checker.Check(Game(), new[] { Reference.ToType("Truck", null, "Mod.A"), Method("Truck", "Tow") with { Location = "Mod.B" } });

        Finding finding = Assert.Single(findings);
        Assert.Equal("type Truck", finding.Description);
        Assert.Equal(Strings.Of("Mod.A", "Mod.B"), finding.Locations.ToArray());
    }
}
