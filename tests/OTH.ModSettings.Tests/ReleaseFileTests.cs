using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class ReleaseFileTests
{
    /// <summary>The DLLs are published: the path of the .pdb the compiler writes in each must not name the machine's folders.</summary>
    [Fact]
    public void TheDllHoldsNoFolderOfTheMachine()
    {
        using var reader = new PEReader(File.OpenRead(typeof(SettingSearch).Assembly.Location));
        DebugDirectoryEntry entry = reader.ReadDebugDirectory().Single(candidate => candidate.Type == DebugDirectoryEntryType.CodeView);

        Assert.StartsWith("/_/", reader.ReadCodeViewDebugDirectoryData(entry).Path);
    }
}
