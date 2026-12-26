using Godot;
using System;
using System.Collections.Generic;

public partial class MapGenerator : Node3D
{
	[Export] public int MapWidth { get; set; } = 100;
	[Export] public int MapHeight { get; set; } = 60;
	[Export] public int RoomCount { get; set; } = 10;
	[Export] public float TileSize { get; set; } = 2.0f;
	[Export] public int CorridorWidth { get; set; } = 2;
	[Export] public int Seed { get; set; } = 7;

	[Export] public float WallHeight { get; set; } = 3.0f;

	private const int MinRoomWidth = 12;
	private const int MaxRoomWidth = 18;
	private const int MinRoomHeight = 10;
	private const int MaxRoomHeight = 14;

	private bool[,] _floor = new bool[0, 0];
	private bool[,] _walls = new bool[0, 0];
	private Node3D _generated;

	private readonly List<Room> _spawnRooms = new();

	[Export] public float PlayerSpawnHeight { get; set; } = 1.0f;

	public bool IsGenerated { get; private set; }
	public event Action GenerationCompleted;

	private sealed class Room
	{
		public int X, Z, Width, Height;
		public Vector2I Center => new(X + Width / 2, Z + Height / 2);
	}

	public override void _Ready()
	{
		GenerateDungeon();
	}

	public void GenerateDungeon()
	{
		 IsGenerated = false;
		_spawnRooms.Clear();
		if (MapWidth <= MaxRoomWidth + 2 || MapHeight <= MaxRoomHeight + 2)
			throw new InvalidOperationException("Map is too small for the configured room sizes.");

		if (_generated is not null)
		{
			RemoveChild(_generated);
			_generated.QueueFree();
		}

		_generated = new Node3D { Name = "GeneratedDungeon" };
		AddChild(_generated);

		var rng = new Random(Seed);
		_floor = new bool[MapHeight, MapWidth];
		_walls = new bool[MapHeight, MapWidth];
		var rooms = new List<Room>();

		for (int i = 0; i < RoomCount; i++)
		{
			bool placed = false;

			for (int attempt = 0; attempt < 500; attempt++)
			{
				int width = rng.Next(MinRoomWidth, MaxRoomWidth + 1);
				int height = rng.Next(MinRoomHeight, MaxRoomHeight + 1);
				int x = rng.Next(1, MapWidth - width - 1);
				int z = rng.Next(1, MapHeight - height - 1);

				bool overlaps = false;
				foreach (Room other in rooms)
				{
					if (x < other.X + other.Width + 2 &&
						x + width + 2 > other.X &&
						z < other.Z + other.Height + 2 &&
						z + height + 2 > other.Z)
					{
						overlaps = true;
						break;
					}
				}

				if (overlaps)
					continue;

				var room = new Room { X = x, Z = z, Width = width, Height = height };
				rooms.Add(room);
				CarveRoom(room);
				placed = true;
				break;
			}

			if (!placed)
				throw new InvalidOperationException(
					$"Could place only {rooms.Count} of {RoomCount} rooms. Try fewer rooms or a larger map.");
		}
		// After the room-placement loop has finished:
			
		   _spawnRooms.AddRange(rooms);

		// Connect each room to its nearest earlier room.
		for (int i = 1; i < rooms.Count; i++)
		{
			Vector2I start = rooms[i].Center;
			Room target = rooms[0];
			int bestDistance = int.MaxValue;

			for (int j = 0; j < i; j++)
			{
				Vector2I center = rooms[j].Center;
				int distance = Math.Abs(center.X - start.X) + Math.Abs(center.Y - start.Y);

				if (distance < bestDistance)
				{
					bestDistance = distance;
					target = rooms[j];
				}
			}
			

			Vector2I end = target.Center;

			if (rng.Next(2) == 0)
			{
				CarveHorizontal(start.X, end.X, start.Y);
				CarveVertical(start.Y, end.Y, end.X);
			}
			else
			{
				CarveVertical(start.Y, end.Y, start.X);
				CarveHorizontal(start.X, end.X, end.Y);
			}
		}

		BuildWallMap();
		BuildMeshesAndCollision();

		IsGenerated = true;
		GenerationCompleted?.Invoke();

		
	}

	private void CarveRoom(Room room)
	{
		for (int z = room.Z; z < room.Z + room.Height; z++)
		for (int x = room.X; x < room.X + room.Width; x++)
			_floor[z, x] = true;
	}

	private void CarveHorizontal(int x1, int x2, int z)
	{
		int start = Math.Min(x1, x2);
		int end = Math.Max(x1, x2);
		int halfWidth = CorridorWidth / 2;

		for (int x = start; x <= end; x++)
		for (int offset = -halfWidth; offset < CorridorWidth - halfWidth; offset++)
			CarveCell(x, z + offset);
	}

	private void CarveVertical(int z1, int z2, int x)
	{
		int start = Math.Min(z1, z2);
		int end = Math.Max(z1, z2);
		int halfWidth = CorridorWidth / 2;

		for (int z = start; z <= end; z++)
		for (int offset = -halfWidth; offset < CorridorWidth - halfWidth; offset++)
			CarveCell(x + offset, z);
	}

	private void CarveCell(int x, int z)
	{
		if (x >= 0 && x < MapWidth && z >= 0 && z < MapHeight)
			_floor[z, x] = true;
	}

	private void BuildWallMap()
	{
		for (int z = 0; z < MapHeight; z++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (_floor[z, x])
				continue;

			_walls[z, x] =
				IsFloor(x - 1, z) || IsFloor(x + 1, z) ||
				IsFloor(x, z - 1) || IsFloor(x, z + 1);
		}
	}

	private bool IsFloor(int x, int z) =>
		x >= 0 && x < MapWidth && z >= 0 && z < MapHeight && _floor[z, x];

	private void BuildMeshesAndCollision()
	{
		var floorTool = new SurfaceTool();
		floorTool.Begin(Mesh.PrimitiveType.Triangles);

		var wallTool = new SurfaceTool();
		wallTool.Begin(Mesh.PrimitiveType.Triangles);

		for (int z = 0; z < MapHeight; z++)
		for (int x = 0; x < MapWidth; x++)
		{
			float worldX = (x + 0.5f) * TileSize;
			float worldZ = (z + 0.5f) * TileSize;

			if (_floor[z, x])
				AddFloorTile(floorTool, worldX, worldZ);

			if (_walls[z, x])
				AddBox(wallTool,
					new Vector3(worldX, WallHeight / 2.0f, worldZ),
					new Vector3(TileSize, WallHeight, TileSize));
		}

		ArrayMesh floorMesh = floorTool.Commit();
		ArrayMesh wallMesh = wallTool.Commit();

		var floorMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.25f, 0.30f, 0.26f)
		};
		var wallMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0.35f, 0.35f, 0.38f)
		};

		AddMeshAndCollision(floorMesh, floorMaterial, "Floor");
		AddMeshAndCollision(wallMesh, wallMaterial, "Walls");
	}

	private void AddMeshAndCollision(ArrayMesh mesh, Material material, string nodeName)
	{
		if (mesh.GetSurfaceCount() == 0)
			return;

		var meshInstance = new MeshInstance3D
		{
			Name = nodeName,
			Mesh = mesh,
			MaterialOverride = material
		};
		_generated!.AddChild(meshInstance);

		var body = new StaticBody3D { Name = $"{nodeName}Collision" };
		var collision = new CollisionShape3D
		{
			Shape = new ConcavePolygonShape3D { Data = mesh.GetFaces() }
		};
		body.AddChild(collision);
		_generated.AddChild(body);
	}

	private void AddFloorTile(SurfaceTool tool, float centerX, float centerZ)
	{
		float half = TileSize / 2.0f;
		float y = 0.0f;

		Vector3 a = new(centerX - half, y, centerZ - half);
		Vector3 b = new(centerX - half, y, centerZ + half);
		Vector3 c = new(centerX + half, y, centerZ + half);
		Vector3 d = new(centerX + half, y, centerZ - half);

		AddQuad(tool, a, b, c, d);
	}

	private void AddBox(SurfaceTool tool, Vector3 center, Vector3 size)
	{
		Vector3 h = size / 2.0f;
		float x0 = center.X - h.X, x1 = center.X + h.X;
		float y0 = center.Y - h.Y, y1 = center.Y + h.Y;
		float z0 = center.Z - h.Z, z1 = center.Z + h.Z;

		AddQuad(tool, new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), new(x1, y0, z1));
		AddQuad(tool, new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0), new(x0, y0, z0));
		AddQuad(tool, new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0));
		AddQuad(tool, new(x0, y0, z1), new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1));
		AddQuad(tool, new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1), new(x0, y0, z1));
		AddQuad(tool, new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), new(x1, y0, z0));
	}

	private static void AddQuad(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
	{
		Vector3 normal = (b - a).Cross(c - a).Normalized();

		// Reverse triangle winding so Godot renders the intended front faces.
		tool.SetNormal(normal);
		tool.AddVertex(a);
		tool.SetNormal(normal);
		tool.AddVertex(c);
		tool.SetNormal(normal);
		tool.AddVertex(b);

		tool.SetNormal(normal);
		tool.AddVertex(a);
		tool.SetNormal(normal);
		tool.AddVertex(d);
		tool.SetNormal(normal);
		tool.AddVertex(c);
	}

	public Vector3 GetSpawnPositionForPlayer(int playerId)
	{
		if (_spawnRooms.Count == 0)
			return GlobalPosition + new Vector3(0, PlayerSpawnHeight, 0);

		int roomIndex = (int)((Math.Max(1, playerId) - 1L) % _spawnRooms.Count);
		Vector2I center = _spawnRooms[roomIndex].Center;

		Vector3 localPosition = new Vector3(
			(center.X + 0.5f) * TileSize,
			PlayerSpawnHeight,
			(center.Y + 0.5f) * TileSize
		);

		return ToGlobal(localPosition);
	}
}
