using Godot;

// A small broken vent in a wall that leaks coolant all the time. Inside its cloud the
// rules of a nebula count. It never changes, so nothing about it is sent. Its position
// is where the wall ends, and down is away from the wall.
public partial class WallVent : Node2D
{
	public const float Radius = 170f;

	// From the wall to the middle of the cloud
	private const float Reach = 105f;

	private const int Puffs = 26;

	private static readonly Color GrateColor = new(0.16f, 0.17f, 0.19f);
	private static readonly Color SlotColor = new(0.05f, 0.05f, 0.06f);
	private static readonly Color CoolColor = new(0.75f, 0.95f, 1.15f);

	public bool Covers(Vector2 point) => ToGlobal(new Vector2(0f, Reach)).DistanceTo(point) < Radius;

	public override void _Ready()
	{
		var cloud = Effects.Load("res://weapons/effects/smoke_cloud.tscn").Instantiate<CpuParticles2D>();

		cloud.Position = new Vector2(0f, Reach);
		cloud.EmissionSphereRadius = Radius * 0.55f;
		cloud.Amount = Puffs;
		cloud.ScaleAmountMin *= 0.6f;
		cloud.ScaleAmountMax *= 0.6f;
		cloud.Direction = Vector2.Down;
		cloud.Spread = 50f;
		cloud.Modulate = CoolColor;

		// Already there when the fight starts
		cloud.Preprocess = cloud.Lifetime;
		AddChild(cloud);
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(-46f, -34f, 92f, 38f), GrateColor);

		for (int i = 0; i < 5; i++)
			DrawRect(new Rect2(-39f + i * 17f, -27f, 10f, 26f), SlotColor);
	}
}
