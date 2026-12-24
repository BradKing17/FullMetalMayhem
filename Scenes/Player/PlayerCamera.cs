using Godot;
using System;

public partial class PlayerCamera : Camera3D
{
    public Vector3 CheckMousePosition()
    {
        Vector2 mousePos = GetViewport().GetMousePosition();

        Vector3 rayOrigin = ProjectRayOrigin(mousePos);
        Vector3 rayDirection = ProjectRayNormal(mousePos);

        Vector3 rayEnd = rayOrigin + rayDirection * 1000;

        PhysicsRayQueryParameters3D query =
            PhysicsRayQueryParameters3D.Create(rayOrigin, rayEnd);

        var result = GetWorld3D().DirectSpaceState.IntersectRay(query);

        if (result.Count > 0)
        {
            var hit = (GodotObject)result["collider"];

            GD.Print("Hitting: ", hit);
            GD.Print("Position: ", result["position"]);

			return (Vector3)result["position"];
		}
		else
		{
			GD.Print("No hit detected.");
			return Vector3.Zero;
        }
    }
}
