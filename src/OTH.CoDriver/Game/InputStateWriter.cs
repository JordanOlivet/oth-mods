using System.Runtime.CompilerServices;
using Unity.Collections;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace OTH.CoDriver.Game;

/// <summary>Changes controls of an input device through a state event queued in Unity's Input System (ADR-014).</summary>
internal static class InputStateWriter
{
    // A state event holding the device's current state with those controls changed: the others keep
    // their state, and the Input System's own code finds and writes the control's bits.
    public static void Queue(InputDevice device, params (InputControl Control, float Value)[] changes)
    {
        NativeArray<byte> buffer = StateEvent.From(device, out InputEventPtr eventPtr, Allocator.Temp);
        try
        {
            foreach ((InputControl control, float value) in changes)
            {
                float written = value;
                // The interop's Single wraps one float in a read-only field: the same bits, read as that struct.
                Il2CppSystem.Object boxed = Unsafe.As<float, Il2CppSystem.Single>(ref written).BoxIl2CppObject();
                InputControlExtensions.WriteValueFromObjectIntoEvent(control, eventPtr, boxed);
            }
            InputSystem.QueueEvent(eventPtr);
        }
        finally
        {
            buffer.Dispose();
        }
    }
}
