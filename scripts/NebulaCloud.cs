using Godot;

// Enemies can't see ships in here from far away, but shields recharge slowly.
public partial class NebulaCloud : Node2D
{
	[Export]
	public float Radius = 380f;
}
