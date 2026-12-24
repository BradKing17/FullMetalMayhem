using Godot;
using System;

[GlobalClass]
public partial class ArmPart : MechPart
{
    [Export] public float stability { get; set; }

    public override void ApplyStats(ref MechStats stats)
    {
        base.ApplyStats(ref stats);

        stats.stability += stability;
    }
}
