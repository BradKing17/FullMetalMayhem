using Godot;
using System;

public partial class HangarSetup : Node3D
{

	[Export]
    public MechLoadout loadout { get; set; }

    [Export]
    public MechAssembler assembly { get; set; }

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		assembly.Build(loadout);	
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
