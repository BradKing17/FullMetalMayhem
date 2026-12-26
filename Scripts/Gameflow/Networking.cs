using Godot;
using GodotPlugins.Game;
using Microsoft.VisualBasic;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;


[GlobalClass]
public partial class Networking : Node
{	


	private ENetMultiplayerPeer enetPeer = new ENetMultiplayerPeer();

	[Export] public Node tubeClient;
	public bool tubeClientEnabled = true;
	private int port = 9999;
	private string ipAddress = "127.0.0.1";

	private readonly HashSet<int> _pendingPlayerIds = new();

	public Node main;

	public override void _Ready()
	{
		Node currentScene = GetTree().CurrentScene;
		tubeClient = currentScene.GetNode<Node>("TubeClient");
	}

	public void CreateTube()
	{
		Multiplayer.PeerConnected += (id) => AddPlayer((int)id);
		Multiplayer.PeerDisconnected += (id) => RemovePlayer((int)id);
		tubeClient.Call("create_session");
		AddPlayer(1);
	}

	public void JoinTube(string sessionId)
	{
		Multiplayer.PeerConnected += (id) => AddPlayer((int)id);
		Multiplayer.PeerDisconnected += (id) => RemovePlayer((int)id);
		Multiplayer.ConnectedToServer += () => OnConnectedToServer();
		tubeClient.Call("join_session", sessionId);
	}
 	public void StartServer()
{
    enetPeer.CreateServer(port, 10);
    Multiplayer.MultiplayerPeer = enetPeer;

    Multiplayer.PeerConnected += (id) => AddPlayer((int)id);
    Multiplayer.PeerDisconnected += (id) => RemovePlayer((int)id);

    AddPlayer(1);

    GD.Print("Server started on port: " + port);
}

	public void JoinServer()
	{
		enetPeer.CreateClient(ipAddress, port);
		Multiplayer.PeerConnected += (id) => AddPlayer((int)id);
		Multiplayer.PeerDisconnected += (id) => RemovePlayer((int)id);
		Multiplayer.ConnectedToServer += () => OnConnectedToServer();
		Multiplayer.MultiplayerPeer = enetPeer;
		GD.Print("Connected to server at: " + ipAddress + ":" + port);
	} 

	public void LeaveServer()
	{
		if(tubeClientEnabled)
		{
			tubeClient.Call("leave_session");
		}
		Multiplayer.MultiplayerPeer.Close();
		Multiplayer.MultiplayerPeer = null;
		GD.Print("Disconnected from server.");
		CleanUpSignals();
		GetTree().ReloadCurrentScene();

	}

	private void OnConnectedToServer()
	{
		AddPlayer(Multiplayer.GetUniqueId());
		GD.Print("Successfully connected to the server.");
	}

	private void AddPlayer(int id)
	{
		Node currentScene = GetTree().CurrentScene;
			var mapGenerator = currentScene.FindChild("MapGenerator", true, false) as MapGenerator;

			if (mapGenerator != null && !mapGenerator.IsGenerated)
			{
				_pendingPlayerIds.Add(id);
				mapGenerator.GenerationCompleted -= OnMapGenerationCompleted;
				mapGenerator.GenerationCompleted += OnMapGenerationCompleted;
				return;
			}

			if (currentScene.HasNode(id.ToString()))
				return;

			GD.Print("Spawning player with ID: " + id);

			var playerScene = GD.Load<PackedScene>("res://Scenes/Player/Player.tscn");
			Player newPlayer = playerScene.Instantiate<Player>();
			newPlayer.Name = id.ToString();
			newPlayer.SetMultiplayerAuthority(id, true);
			currentScene.AddChild(newPlayer, true);

			if (mapGenerator != null)
				newPlayer.GlobalPosition = mapGenerator.GetSpawnPositionForPlayer(id);
    }

	  private void OnMapGenerationCompleted()
    {
        Node currentScene = GetTree().CurrentScene;
        var mapGenerator = currentScene.FindChild("MapGenerator", true, false) as MapGenerator;

        if (mapGenerator != null)
            mapGenerator.GenerationCompleted -= OnMapGenerationCompleted;

        var pendingIds = new List<int>(_pendingPlayerIds);
        _pendingPlayerIds.Clear();

        foreach (int id in pendingIds)
            AddPlayer(id);
    }

	private void RemovePlayer(int id)
	{
		if(id == 1)
		{
			LeaveServer();
		}

		GD.Print("Player disconnected with ID: " + id);
		var playerNode = GetTree().CurrentScene.GetNodeOrNull<Node>(new NodePath(id.ToString()));
		if (playerNode != null)
		{
			playerNode.QueueFree();
		}
	}

	public void CleanUpSignals()
	{
		Multiplayer.PeerConnected -= (id) => AddPlayer((int)id);
		Multiplayer.PeerDisconnected -= (id) => RemovePlayer((int)id);
		Multiplayer.ConnectedToServer -= () => OnConnectedToServer();
	}

	private  void ExitTree()
	{
		if(tubeClientEnabled)
		{
			tubeClient.Call("leave_session");
		}
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	public void RequestLoadoutRpc(
		string core,
		string head,
		string leftArm,
		string rightArm,
		string legs,
		string leftWeapon,
		string rightWeapon)
	{
		if (!Multiplayer.IsServer())
			return;

		long senderId = Multiplayer.GetRemoteSenderId();

		// Make sure the player exists.
		Node player = GetTree().CurrentScene.GetNodeOrNull(
			senderId.ToString()
		);

		if (player == null)
			return;

		DistributeLoadout(
			senderId,
			core, head, leftArm, rightArm,
			legs, leftWeapon, rightWeapon
		);
	}

	public void SubmitLoadout(MechLoadout loadout)
	{
		if (loadout == null)
			return;

		string core = GetPath(loadout.core);
		string head = GetPath(loadout.head);
		string leftArm = GetPath(loadout.arms);
		string rightArm = GetPath(loadout.arms);
		string legs = GetPath(loadout.legs);
		string leftWeapon = GetPath(loadout.leftWeapon);
		string rightWeapon = GetPath(loadout.rightWeapon);

		// Host submits directly.
		if (Multiplayer.IsServer())
		{
			DistributeLoadout(
				Multiplayer.GetUniqueId(),
				core, head, leftArm, rightArm,
				legs, leftWeapon, rightWeapon
			);
		}
		else
		{
			// Clients send their loadout to the server.
			RpcId(
				1,
				nameof(RequestLoadoutRpc),
				core, head, leftArm, rightArm,
				legs, leftWeapon, rightWeapon
			);
		}
	}

	private string GetPath(Resource part)
	{
		return part?.ResourcePath ?? "";
	}

	private void DistributeLoadout(
    long peerId,
    string core,
    string head,
    string leftArm,
    string rightArm,
    string legs,
    string leftWeapon,
    string rightWeapon)
	{
		if (!Multiplayer.IsServer())
			return;

		Rpc(
			nameof(ReceiveLoadoutRpc),
			peerId,
			core, head, leftArm, rightArm,
			legs, leftWeapon, rightWeapon
		);
	}

	[Rpc(
    MultiplayerApi.RpcMode.Authority,
    CallLocal = true
)]
	public void ReceiveLoadoutRpc(
		long peerId,
		string core,
		string head,
		string leftArm,
		string rightArm,
		string legs,
		string leftWeapon,
		string rightWeapon)
	{
		Player player = GetTree().CurrentScene
			.GetNodeOrNull<Player>(peerId.ToString());

		if (player == null)
		{
			GD.PrintErr("Could not find player: ", peerId);
			return;
		}

		MechLoadout loadout = new MechLoadout
		{
			core = LoadPart<CorePart>(core),
			head = LoadPart<HeadPart>(head),
			arms = LoadPart<ArmPart>(leftArm),
			legs = LoadPart<LegPart>(legs),
			leftWeapon = LoadPart<WeaponPart>(leftWeapon),
			rightWeapon = LoadPart<WeaponPart>(rightWeapon)
		};

		player.assembly.Build(loadout);

		//player.RecalculateStats(loadout);
	}

	private T LoadPart<T>(string path) where T : Resource
	{
		if (string.IsNullOrEmpty(path))
			return null;

		return ResourceLoader.Load<T>(path);
	}
}
