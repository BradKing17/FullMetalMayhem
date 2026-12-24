using Godot;
using System;

[GlobalClass]
public partial class MechLoadout : Resource
{
    [Export] public CorePart core { get; set; }

    [Export] public HeadPart head { get; set; }

    [Export] public ArmPart arms { get; set; }

    [Export] public LegPart legs { get; set; }

    [Export] public WeaponPart leftWeapon { get; set; }

    [Export] public WeaponPart rightWeapon { get; set; }
}

