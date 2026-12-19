namespace System.Runtime.CompilerServices;

// The game's UnityEngine.CoreModule interop declares a public NullableAttribute without the constructors the
// compiler needs (CS0656). A type declared in source wins over the imported one, so the compiler uses this one
// (ADR-012).
[AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = false)]
internal sealed class NullableAttribute : Attribute
{
    public NullableAttribute(byte flag)
    {
        NullableFlags = new[] { flag };
    }

    public NullableAttribute(byte[] flags)
    {
        NullableFlags = flags;
    }

    public byte[] NullableFlags { get; }
}
