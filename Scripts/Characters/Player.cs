using Godot;
using System;

public partial class Player : CharacterBody3D
{
	
	//Setup
	[Export] private PlayerCamera playerCamera;
	[Export] private bool camAlignedMovement = false;
	[Export] private Node3D playerMesh;
	[Export] private AnimationTree animTree;

	//Stats
	[Export] public MechStats stats;
	[Export] private float speed = 5.0f; // To be replaced by stats.speed
	[Export] private float rotationSpeed = 5.0f; // To be replaced by stats.rotationSpeed
	[Export] private float maxHealth = 100.0f; // To be replaced by stats.maxHealth
	[Export] private float health = 100.0f;

	//State
	[Export] public bool immobilized = false;

	//Loadout
	[Export] public MechLoadout loadout { get; set; }
    [Export] public MechAssembler assembly { get; set; }
	[Export] public WeaponBase primaryWeapon;
	[Export] public WeaponBase secondaryWeapon;

	[Export] public string PrimaryWeaponPath { get; set; } = "";

	[Export] public string SecondaryWeaponPath { get; set; } = "";

	//UI
	[Export] private Label3D namePlate;
	[Export] private Label sessionIdLabel;
	[Export] private Control menu;
	[Export] private Button leaveGameButton;
	
	//Globals
	Networking networking;
	Global global;

	public override void _EnterTree()
	{
		SetMultiplayerAuthority((int)int.Parse(Name));
	}
	public override void _Ready()
	{
		menu.Hide();
		global = GetNode<Global>("/root/Global");
		networking = GetNode<Networking>("/root/Networking");
		GD.Print(Name);
		namePlate.Text = "Player " + Name;
		sessionIdLabel.Text = (string)networking.tubeClient.Get("session_id");
		GD.Print((string)networking.tubeClient.Get("session_id"));
		networking.SubmitLoadout(loadout);
		UpdateWeaponReferences();



		leaveGameButton.Pressed += () => networking.LeaveServer();
	

		if(IsMultiplayerAuthority())
		{
			
			playerCamera.Current = true;
		}
		else
		{
			playerCamera.Current = false;
			SetProcess(false);
			SetPhysicsProcess(false);
		}

			assembly.Build(loadout);
		
	}

	public void SetStats()
	{	
		health = maxHealth;
	}


    public override void _Process(double delta)
    {
        base._Process(delta);

		if(Input.IsActionJustPressed("pause"))
		{
			OpenMenu(menu.Visible);
		}
		if(Input.IsActionPressed("fire"))
		{
			if(primaryWeapon != null)
			{
				primaryWeapon.Shoot(playerCamera.CheckMousePosition());
			}
		}
		if(Input.IsActionPressed("altfire"))
		{
			if(secondaryWeapon != null)
			{
				secondaryWeapon.Shoot(playerCamera.CheckMousePosition());
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if(!IsMultiplayerAuthority())
		{
			return;
		}
		if(!immobilized)
		{
			//Movement
			Vector3 velocity = Velocity;

			
			if (!IsOnFloor())
			{
				velocity += GetGravity() * (float)delta;
			}

			
			Vector2 inputDir = Input.GetVector("left", "right", "forward", "backward");
			Vector3 direction;

			//Tank Movement and Rotation
			if(stats.movementMode == MechStats.MovementModes.TANK)
			{

				direction = -(playerMesh.Transform.Basis * new Vector3(0, 0, inputDir.Y)).Normalized();
	
				if (direction != Vector3.Zero)
				{
					velocity.X = direction.X * speed;
					velocity.Z = direction.Z * speed;
				}
				else
				{
					velocity.X = Mathf.MoveToward(Velocity.X, 0, speed);
					velocity.Z = Mathf.MoveToward(Velocity.Z, 0, speed);
				}

				playerMesh.RotateY(rotationSpeed * inputDir.X * (float)delta);
				
			}
			else // Biped Movement and rotation
			{
				if(!camAlignedMovement)
				{
					direction = -(playerMesh.Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();
				}
				else
				{
					direction = (playerCamera.Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();
				}
				if (direction != Vector3.Zero)
				{
					velocity.X = direction.X * speed;
					velocity.Z = direction.Z * speed;
				}
				else
				{
					velocity.X = Mathf.MoveToward(Velocity.X, 0, speed);
					velocity.Z = Mathf.MoveToward(Velocity.Z, 0, speed);
				}


				//Rotation ----------------------------------------------
				if (playerCamera == null) return;

				Vector2 mousePos = GetViewport().GetMousePosition();
				Vector3 rayOrigin = playerCamera.ProjectRayOrigin(mousePos);
				Vector3 rayDir = playerCamera.ProjectRayNormal(mousePos);

				// Create a flat horizontal plane at the player's current Y height
				Plane groundPlane = new Plane(Vector3.Up, GlobalPosition.Y);
				Vector3? intersection = groundPlane.IntersectsRay(rayOrigin, rayDir);
				
				
				if (intersection.HasValue)
				{
					Vector3 lookTarget = new Vector3(intersection.Value.X, GlobalPosition.Y, intersection.Value.Z);
					

					//playerMesh.LookAt(lookTarget, Vector3.Up);

					Vector3 lookDirection = (GlobalPosition - lookTarget).Normalized();
					float targetAngle = Mathf.Atan2(-lookDirection.X, -lookDirection.Z);
					playerMesh.GlobalRotation = new Vector3(
						playerMesh.GlobalRotation.X,
						Mathf.LerpAngle(playerMesh.GlobalRotation.Y, targetAngle, rotationSpeed * (float)delta),
						playerMesh.GlobalRotation.Z
					);
				}
			}

			Velocity = velocity;
			var speedRatio = velocity.Length()/speed;
		//	animTree.Set("parameters/Locomotion/blend_position", speedRatio);

			

			MoveAndSlide();
		}
	}

	public void OpenMenu(bool isVisible)
	{
		menu.Visible = !isVisible;
		immobilized = menu.Visible;
		if(menu.Visible)
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
		else
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
	}

	public void TakeDamage(float damage)
	{
		if (!Multiplayer.IsServer())
		return;

		health -= damage;
		GD.Print(health);

		if (health <= 0)
		{
			Die();
		}
	}

	public void Die()
	{
		if (Multiplayer.IsServer())
		{
			global.RespawnPlayer(this);
		}
		else
		{
			global.RpcId(
				1,
				nameof(Global.RequestRespawn)
			);
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	public void SetDeadState(bool dead)
	{
		immobilized = dead;

		if (dead)
		{
			CollisionLayer = 0;
			CollisionMask = 0;
			Hide();
		}
		else
		{
			CollisionLayer = 1;
			CollisionMask = 1;
			Show();
		}
	}
		

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
	public void RespawnOnClient(Vector3 spawnPosition)
	{
		GD.Print("Respawned");

		immobilized = false;

		GlobalPosition = spawnPosition;
		Rpc(nameof(SetDeadState), false);
	}

	public void UpdateWeaponReferences()
	{
		if (!string.IsNullOrEmpty(PrimaryWeaponPath))
		{
			primaryWeapon = GetNodeOrNull<WeaponBase>(PrimaryWeaponPath);
		}
		else
		{
			primaryWeapon = null;
		}

		if (!string.IsNullOrEmpty(SecondaryWeaponPath))
		{
			secondaryWeapon = GetNodeOrNull<WeaponBase>(SecondaryWeaponPath);
		}
		else
		{
			secondaryWeapon = null;
		}
	}
}
