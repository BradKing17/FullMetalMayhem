using Godot;
using System;

[GlobalClass]
public partial class MechStats : Resource
{
    public MechStats() { }

    public float defence;

    // Weight and load
    public float totalWeight;
    public float loadCapacity;

    public float stability;

    // Energy
    public float energyCapacity;
    public float energyRecharge;

    // Movement
	public enum MovementModes { TANK, BIPED, QUADRAPED }

	[Export] public MovementModes movementMode = MovementModes.BIPED;

    public float movementSpeed;
    public float turningSpeed;
    public float boostSpeed;
    public float boostEfficiency;

}
