using System;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

/// <summary>The component Unity calls each frame, which hands the frame to the mod.</summary>
internal sealed class TuningComponent : MonoBehaviour
{
    // Il2Cpp creates the native object and hands its pointer here.
    public TuningComponent(IntPtr handle)
        : base(handle)
    {
    }

    // A managed type Il2Cpp cannot hold: hidden, or the injection warns at load.
    [HideFromIl2Cpp]
    public TuningFrame? Frame { get; set; }

    private void Update()
    {
        Frame?.Update();
    }
}
