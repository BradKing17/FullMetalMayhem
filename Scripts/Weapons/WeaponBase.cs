using Godot;
using System;
using System.ComponentModel;

public partial class WeaponBase : Node3D
{

	[Export] private float fireRate = 0.5f;
	[Export] private Vector2 spread = new Vector2(5.0f, 1.0f);
	[Export] private float rayDamage = 10.0f;
	private double cooldown = 0.0f;
	[Export] private int ammo = 100;

	//[Export] private bool isFullAuto = false;

	private bool canFire = true;

	[Export] private bool isRaycast = false;

	[Export] private PackedScene projectile;
	[Export] private Node3D muzzle;

	Global global;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		global = GetNode<Global>("/root/Global");
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if(canFire == false)
		{
			if(cooldown > 0.0)
			{
				cooldown -= delta;
			}
			if(cooldown <= 0.0)
			{
				cooldown = fireRate;
				canFire = true;
			}
		}
	}

	public void Shoot(Vector3 shootPos)
{
    if (!canFire || ammo <= 0)
        return;

    canFire = false;
    cooldown = fireRate;

    Vector3 direction = (shootPos - muzzle.GlobalPosition).Normalized();

    if (Multiplayer.IsServer())
    {
        ServerShoot(muzzle.GlobalPosition, direction);
    }
    else
    {
        RpcId(1, nameof(RequestShoot),
            muzzle.GlobalPosition,
            direction);
    }
}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void RequestShoot(Vector3 pos, Vector3 direction)
	{
		if (!Multiplayer.IsServer())
			return;

		ServerShoot(pos, direction);
	}
	private void ServerShoot(Vector3 pos, Vector3 direction)
	{
		if (!Multiplayer.IsServer())
			return;

		if (ammo <= 0)
			return;

		ammo--;

		if (isRaycast)
		{
			global.ShootRay(
				muzzle.GlobalPosition,
				direction,
				spread,
				rayDamage
			);
		}
		else
		{
			global.ShootProjectile(
				pos,
				direction,
				projectile
			);
		}
	}
}
