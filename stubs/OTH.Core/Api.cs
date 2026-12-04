using System;

// The members of OTH Mod Manager 1.5.3's public API that the plugin calls, with their exact names and
// signatures; the bodies are empty because this assembly is never loaded (ADR-005).

namespace OverTheHillPlus.Core.Manager
{
    public sealed class ModInfo
    {
        public string Id;
        public string Name;
        public string Description;
        public string Version;
        public Action DrawSimple;
    }
}

namespace OverTheHillPlus.Api
{
    using OverTheHillPlus.Core.Manager;

    public static class Mods
    {
        public static bool Register(ModInfo info) => throw new NotSupportedException();

        public static bool IsEnabled(string id) => throw new NotSupportedException();
    }

    public static class Page
    {
        public static class Row
        {
            public static void Choice(string label, string hint, int index, string[] labels, Action<int> set, bool enabled = true) => throw new NotSupportedException();
        }
    }
}
