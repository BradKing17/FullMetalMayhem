using Godot;
using System;

[GlobalClass]
public partial class LegPart : MechPart
{
    [Export] public float movementSpeed { get; set; }
    [Export] public float turningSpeed { get; set; }
    [Export] public float boostSpeed { get; set; }
    [Export] public float boostEfficiency { get; set; }

    [Export] public MechStats.MovementModes movementMode { get; set; } = MechStats.MovementModes.TANK;

        public override void ApplyStats(ref MechStats stats)
    {
        base.ApplyStats(ref stats);

        stats.movementMode = movementMode;
        stats.movementSpeed += movementSpeed;
        stats.turningSpeed += turningSpeed;
    }
}
