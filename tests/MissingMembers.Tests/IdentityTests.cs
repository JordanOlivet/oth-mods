using System.Linq;
using Xunit;

namespace OthMods.MissingMembers.Tests;

/// <summary>What makes a compiled reference resolve at run time: its assembly, its return type, its exact type.</summary>
public sealed class IdentityTests : System.IDisposable
{
    private readonly GameFolder game = new();

    public void Dispose() => game.Dispose();

    [Fact]
    public void ReportsAMemberWhoseReturnTypeChanged()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", "public class Cam { public float Scale { get; set; } }");
        game.Installed("Assembly-CSharp", "public class Cam { public int Scale { get; set; } }");
        game.Mod("public static class Use { public static float Read() => new Cam().Scale; }", built);

        Finding finding = Assert.Single(game.Result().Missing);

        Assert.Equal("method Cam.get_Scale() : System.Single", finding.Description);
        Assert.Equal(Strings.Of("get_Scale() : System.Int32"), finding.GameHasNow);
    }

    [Fact]
    public void ReportsATypeThatMovedToAnotherAssembly()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", "public class Moved { }");
        game.Installed("Assembly-CSharp", "public class Stayed { }");
        game.Installed("Extra", "public class Moved { }");
        game.Mod("public static class Use { public static object Make() => new Moved(); }", built);

        Finding finding = Assert.Single(game.Result().Missing);

        Assert.Equal("type Moved in Assembly-CSharp", finding.Description);
        Assert.Equal(Strings.Of("Moved in Extra"), finding.GameHasNow);
    }

    [Fact]
    public void KeepsTwoTypesOfTheSameNameInTwoAssemblies()
    {
        const string First = "public class Twin { public void A() { } }";
        var built = game.BuiltAgainst("Assembly-CSharp", First);
        game.Installed("Assembly-CSharp", First);
        game.Installed("Zeta", "public class Twin { public void B() { } }");
        game.Mod("public static class Use { public static void Call() => new Twin().A(); }", built);

        Assert.Empty(game.Result().Missing);
    }

    [Fact]
    public void DoesNotTakeABaseTypeConstructorForARemovedOne()
    {
        var built = game.BuiltAgainst("Assembly-CSharp", """
            public class Vehicle { public Vehicle(int seats) { } }
            public class Truck : Vehicle { public Truck(int seats) : base(seats) { } }
            """);
        game.Installed("Assembly-CSharp", """
            public class Vehicle { public Vehicle(int seats) { } }
            public class Truck : Vehicle { public Truck() : base(2) { } }
            """);
        game.Mod("public static class Use { public static object Make() => new Truck(3); }", built);

        Finding finding = Assert.Single(game.Result().Missing);

        Assert.Equal("method Truck..ctor(System.Int32) : System.Void", finding.Description);
    }
}
