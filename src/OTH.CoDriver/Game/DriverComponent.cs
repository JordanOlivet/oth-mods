using System;
using UnityEngine;

namespace OTH.CoDriver.Game;

/// <summary>The component Unity calls each frame, which hands the frame to the driver.</summary>
internal sealed class DriverComponent : MonoBehaviour
{
    // Il2Cpp creates the native object and hands its pointer here.
    public DriverComponent(IntPtr handle)
        : base(handle)
    {
    }

    public Driver? Driver { get; set; }

    private void Update()
    {
        Driver?.Update();
    }
}
