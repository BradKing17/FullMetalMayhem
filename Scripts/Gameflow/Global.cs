using Godot;
using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

[GlobalClass]
public partial class Global : Node
{
	private Dictionary<long, Player> players = new();
	public static string userName = "";
	public static  Node3D map;
	public static  Node3D spawnContainer;
	public int points = 0;

	public static Godot.Collections.Array<PackedScene> enemyScenes;
	private int enemiesSpawned = 0;

	
	private readonly RandomNumberGenerator rng = new();

    public override void _Ready()
    {
        points = 0;
    }


	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void ShootProjectile(Vector3 pos, Vector3 direction, PackedScene projectile)
	{
		var bullet = projectile.Instantiate<RigidBody3D>();

		spawnContainer.AddChild(bullet, true);
		bullet.GlobalPosition = pos;
		bullet.ApplyCentralImpulse(direction * 100);
	}
	
	public void ShootRay(Vector3 pos, Vector3 direction, Vector2 spread, float damage)
	{
		    direction = direction.Normalized();

		float randomX = rng.RandfRange(-spread.X, spread.X);
		float randomY = rng.RandfRange(-spread.Y, spread.Y);

		// Create perpendicular directions around the ray.
		Vector3 right = direction.Cross(Vector3.Up).Normalized();

		// Handle the rare case where direction is straight up/down.
		if (right.LengthSquared() < 0.001f)
			right = direction.Cross(Vector3.Right).Normalized();

		Vector3 up = right.Cross(direction).Normalized();

		// Apply random spread.
		Vector3 randDirection = (
			direction
			+ right * Mathf.Tan(Mathf.DegToRad(randomX))
			+ up * Mathf.Tan(Mathf.DegToRad(randomY))
		).Normalized();

		Vector3 end = pos + randDirection * 100.0f;

		var query = PhysicsRayQueryParameters3D.Create(pos, end);

		var spaceState = GetViewport()
			.GetWorld3D()
			.DirectSpaceState;

		var result = spaceState.IntersectRay(query);


        if (result.Count > 0)
        {
            GodotObject hit = result["collider"].AsGodotObject();

            Vector3 hitPosition = (Vector3)result["position"];

			if(hit is EnemyBase)
			{
				hit.Call("TakeDamage", damage);
			}
            GD.Print("Hit: ", hit);
            GD.Print("Position: ", hitPosition);
			CreateTracer(pos, hitPosition);
			
        }
		else
		{
			CreateTracer(pos, end);
		}
	}

	private async void CreateTracer(
    Vector3 start,
    Vector3 end)
	{
		Vector3 direction = (end - start).Normalized();
		float distance = start.DistanceTo(end);

		if (distance < 0.01f)
			return;

		// Tracer appearance.
		float tracerLength = 0.4f;
		float thickness = 0.2f;
		float travelTime = 0.1f;

		var tracer = new MeshInstance3D();

		var mesh = new BoxMesh();
		mesh.Size = new Vector3(
			thickness,
			thickness,
			tracerLength
		);

		tracer.Mesh = mesh;

		var material = new StandardMaterial3D();
		material.ShadingMode =
			BaseMaterial3D.ShadingModeEnum.Unshaded;

		material.AlbedoColor = Colors.Gold;
		material.EmissionEnabled = true;
		material.Emission = Colors.Gold;

		tracer.MaterialOverride = material;

		tracer.TopLevel = true;
		GetTree().CurrentScene.AddChild(tracer);

		double elapsed = 0.0;

		while (elapsed < travelTime)
		{
			float t = (float)(elapsed / travelTime);

			// Move the tracer's front along the bullet path.
			Vector3 head = start.Lerp(end, t);

			// Keep the tracer behind its front.
			Vector3 center = head - direction * tracerLength / 2.0f;

			tracer.GlobalPosition = center;

			// BoxMesh length is along local Z.
			tracer.LookAt(head + direction, Vector3.Up);

			elapsed += GetProcessDeltaTime();

			await ToSignal(
				GetTree(),
				SceneTree.SignalName.ProcessFrame
			);
		}

		tracer.QueueFree();
	}




	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void SpawnExplosionEffect(Vector3 position, string effectPath)
	{
		var effect = GD.Load<PackedScene>(effectPath);

		if (effect == null)
		{
			GD.PrintErr("Could not load explosion: " + effectPath);
			return;
		}

		var explosion = effect.Instantiate<Node3D>();

		GetTree().CurrentScene.AddChild(explosion);

		explosion.GlobalPosition = position;

		explosion.Connect(
			"finished",
			Callable.From(explosion.QueueFree)
		);

		explosion.Call("play");
	}

	public void SpawnEnemy()
	{
		enemiesSpawned++;	
		if (!Multiplayer.IsServer())
		{
			return;
		}
		var enemy = enemyScenes.PickRandom();

		EnemyBase spawnedEnemy = enemy.Instantiate<EnemyBase>();
		spawnedEnemy.Name = "Enemy_" + enemiesSpawned;

		spawnContainer.AddChild(spawnedEnemy);
		int positionX = GD.RandRange(-50, 50);
		int positionZ = GD.RandRange(-50, 50);
		spawnedEnemy.Position = new Vector3(positionX, 0, positionZ);
	}
  

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void UpdatePoints(int newPoints)
	{
		points = newPoints;

		GD.Print("Current points: " + points);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	public void RequestRespawn()
	{
		// Only the server should handle respawns
		if (!Multiplayer.IsServer())
			return;

		int peerId = (int)Multiplayer.GetRemoteSenderId();

		// Find the player's node
		Node playerNode = GetNodeOrNull(peerId.ToString());

		if (playerNode == null)
			return;

		Player player = playerNode as Player;

		if (player == null)
			return;

		RespawnPlayer(player);
	}

	public async void RespawnPlayer(Player player)
	{
		int peerId = player.GetMultiplayerAuthority();

		GD.Print(peerId + " has died");

		player.Rpc(nameof(Player.SetDeadState), true);

		await ToSignal(
			GetTree().CreateTimer(3.0f),
			SceneTreeTimer.SignalName.Timeout
		);

		player.SetStats();

		player.Show();

		player.RpcId(
			peerId,
			nameof(Player.RespawnOnClient),
			new Vector3(20, 0, 0)
		);
	}

}
