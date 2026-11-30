using Godot;
using Godot.Collections;
using System;
using System.Diagnostics.CodeAnalysis;

public partial class EnemyBase : CharacterBody3D
{

	[Export] private float health = 100.0f;

	[Export] private Player target;

	[Export] private float speed = 10.0f;

	[Export] private float damageRate = 0.2f;
	[Export] private float damage = 1.0f;

	private Vector3 knockback = Vector3.Zero;
	private float knockbackDecay = 25.0f;

	[Export] private Area3D hitbox;
	private NavigationAgent3D _navigationAgent;

	[Export] private AnimationPlayer animPlayer;
	[Export] private Label3D healthLabel;
	Global global;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		global = GetNode<Global>("/root/Global");
		_navigationAgent = GetNode<NavigationAgent3D>("NavigationAgent3D");

		_navigationAgent.PathDesiredDistance = 0.5f;
		_navigationAgent.TargetDesiredDistance = 2.5f;

		_navigationAgent.TargetReached += OnTargetReached;
		hitbox.BodyEntered += DealDamage;

	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		float targetDist = 10000;
		Array<Node> players = GetTree().GetNodesInGroup("Players");
		foreach (Player player in players)
		{		
			var newDist = (player.GlobalPosition - GlobalPosition).Length();
			if(newDist < targetDist)
			{
				targetDist = newDist;
				target = player;
			}
		}

		//Vector3 direction = GlobalPosition.DirectionTo(target.GlobalPosition);
		//	Velocity = direction * speed;
		if(target != null)
		{
			Vector3 currentAgentPosition = GlobalTransform.Origin;
			Vector3 nextPathPosition = _navigationAgent.GetNextPathPosition();
			if(nextPathPosition != GlobalPosition)
			{
				LookAt(nextPathPosition);
			}
			_navigationAgent.TargetPosition = target.Position;
			Velocity = currentAgentPosition.DirectionTo(nextPathPosition) * speed;
		}

		knockback = knockback.MoveToward(Vector3.Zero, knockbackDecay * (float)delta);

		MoveAndSlide();

	}
	
	public void OnTargetReached()
	{
		animPlayer.Play("attack-melee-left");
	}

	public void ApplyKnockback(Vector3 source, float force)
	{
		Vector3 direction = source.DirectionTo(GlobalPosition);
        direction.Y = 0;
        direction = direction.Normalized();

        knockback = direction * force;

        // Optional: add a small vertical hop on impact
        Vector3 currentVelocity = Velocity;
        Velocity = currentVelocity;
    
	}
	public void DealDamage(Node3D body)
	{
		if(body is Player)
		{
			body.Call("TakeDamage", damage);
		}
	}
	public void TakeDamage(float damage)
	{
		if (!Multiplayer.IsServer())
			return;


		health -= damage;
		healthLabel.Text = health.ToString();
		if (health <= 0)
		{
			Die();
		}
	}

	public void Die()
	{
		if (!Multiplayer.IsServer())
			return;

		global.points++;

		global.Rpc(nameof(global.UpdatePoints), global.points);

		QueueFree();
	}

}
