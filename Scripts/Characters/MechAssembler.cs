using Godot;
using System;

public partial class MechAssembler : Node3D
{
    private Node3D _coreVisual;
    [Export] private Player player;

    public void Build(MechLoadout loadout)
    {
        ClearAssembly();

        if (loadout == null || loadout.core == null)
            return;

        // Spawn core
        _coreVisual = SpawnPart(loadout.core, this);

        if (_coreVisual == null)
            return;

        // Attach parts to core markers
        AttachToCore(loadout.head, "Head");
        AttachToCore(loadout.arms, "LeftArm");
        AttachToCore(loadout.arms, "RightArm");
        AttachToCore(loadout.legs, "Legs");
        AttachWeaponToArm(loadout.leftWeapon, _coreVisual.GetNodeOrNull<Node3D>("Attachments/LeftArm"), "leftWeapon");
        AttachWeaponToArm(loadout.rightWeapon, _coreVisual.GetNodeOrNull<Node3D>("Attachments/RightArm"), "rightWeapon");
    }

    private void AttachToCore(
        MechPart part,
        string markerName)
    {
        if (part == null)
            return;

        Node3D marker = _coreVisual.GetNodeOrNull<Node3D>(
            $"Attachments/{markerName}"
        );

        if (marker == null)
        {
            GD.PushWarning(
                $"Core is missing attachment: {markerName}"
            );
            return;
        }
       
        SpawnPart(part, marker); 
    }

    private void AttachWeaponToArm(
    WeaponPart weapon,
    Node3D armVisual,
    string weaponName)
{
    if (weapon == null || armVisual == null)
        return;

    Node3D hand = armVisual.GetNodeOrNull<Marker3D>(
        "Arm/Hand"
    );

    if (hand == null)
    {
        GD.PushWarning("Arm is missing Hand attachment!");
        return;
    }
    if(weaponName == "leftWeapon")
    {
        player.primaryWeapon = (WeaponBase)SpawnPart(weapon, hand);
    }
    else if(weaponName == "rightWeapon")
    {
        player.secondaryWeapon = (WeaponBase)SpawnPart(weapon, hand);
    }
}

    private Node3D SpawnPart(
        MechPart part,
        Node parent)
    {
        if (part.visualPart == null)
            return null;

        Node3D visual =
            part.visualPart.Instantiate<Node3D>();

        parent.AddChild(visual);

        visual.Position = Vector3.Zero;
        visual.Rotation = Vector3.Zero;
        visual.Scale = Vector3.One;

        
        GD.Print(visual.Name);
        return visual;
    }

    private void ClearAssembly()
    {
        foreach (Node child in GetChildren())
        {
            child.QueueFree();
        }

        _coreVisual = null;
    }
}
