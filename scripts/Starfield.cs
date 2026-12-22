using Godot;

// Without a background you can't see that you are moving.
public partial class Starfield : Node2D
{
	[Export]
	public int StarCount = 1500;

	[Export]
	public float Extent = 5000f;

	public override void _Draw()
	{
		// Same seed, so everyone sees the same sky
		var random = new RandomNumberGenerator { Seed = 1 };

		for (int i = 0; i < StarCount; i++)
		{
			var position = new Vector2(
				random.RandfRange(-Extent, Extent),
				random.RandfRange(-Extent, Extent)
			);

			DrawCircle(
				position,
				random.RandfRange(1f, 3f),
				new Color(1f, 1f, 1f, random.RandfRange(0.2f, 0.8f))
			);
		}
	}
}
