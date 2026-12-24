using Godot;

// Without a background you can't see that you are moving.
public partial class Starfield : Node2D
{
	[Export]
	public int StarCount = 1500;

	[Export]
	public float Extent = 5000f;

	private Color _tint = Colors.White;

	// Behind the stars there is something else in every sector. Called by the fight,
	// which knows where it is.
	public void ShowSector(int depth, int seed)
	{
		int sector = Sectors.Get(depth);

		// Half of the way, so that they are still stars
		_tint = Colors.White.Lerp(Sectors.GetColor(sector), 0.5f);

		if (!Settings.HasFewerEffects)
			AddChild(new Sky(sector, seed) { ShowBehindParent = true });

		QueueRedraw();
	}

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
				new Color(_tint, random.RandfRange(0.2f, 0.8f))
			);
		}
	}
}
