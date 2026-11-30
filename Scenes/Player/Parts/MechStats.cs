using Godot;
using System;

public struct MechStats
{
    public MechStats() { }

    public float defence;

    // Weight and load
    public float totalWeight;
    public float loadCapacity;

    // Energy
    public float energyCapacity;
    public float energyRecharge;

    // Movement
	public enum MovementModes { TANK, BIPED, QUADRAPED }

	public MovementModes movementMode = MovementModes.TANK;

    public float movementSpeed;
    public float turningSpeed;
    public float boostSpeed;
    public float boostEfficiency;

}
