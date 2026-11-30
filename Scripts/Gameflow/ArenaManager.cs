using Godot;
using System;

public partial class ArenaManager : Node3D
{
	[Export] public Node3D spawnContainer;
	[Export] public Godot.Collections.Array<PackedScene> enemies;

	[Export] public int maxEnemies;
	
	private int currentEnemies;

	[Export] public Timer spawnTimer;

	Global global;

	[Export] private Area3D LevelExit;


	public override void _Ready()
	{
		global = GetNode<Global>("/root/Global");

		Global.map = this;
		Global.enemyScenes = enemies;
		Global.spawnContainer = spawnContainer;

		
		spawnTimer.Timeout += () => StartSpawn();

	}


	public override void _Process(double delta)
	{


	}

	public void StartSpawn()
	{
		if(currentEnemies <= maxEnemies)
		{
			currentEnemies++;
			GD.Print(currentEnemies);
			global.SpawnEnemy();
		}
	}


}
