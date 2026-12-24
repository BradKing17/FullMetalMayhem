using Godot;
using System;

[GlobalClass]
public partial class CorePart : MechPart
{
    [Export] public float energyCapacity;
    [Export] public float energyRecharge;

     public override void ApplyStats(ref MechStats stats)
    {
        base.ApplyStats(ref stats);
        stats.energyCapacity += energyCapacity;
        stats.energyRecharge += energyRecharge;
    }
}
