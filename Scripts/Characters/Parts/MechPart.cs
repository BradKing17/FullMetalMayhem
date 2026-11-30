using Godot;
using System;

[GlobalClass]
public partial class MechPart : Resource
{
    [Export] public string partName { get; set; } = "Part";
    [Export] public float defence { get; set; }
	[Export] public float cost { get; set; }
    
    [Export] public PackedScene visualPart { get; set; }

	 public virtual void ApplyStats(ref MechStats stats)
    {
       stats.defence += defence;
    }

}
