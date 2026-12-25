using System;
using System.Linq;
using Godot;

// Everything behind a fight. The sky and its stars are far away and hardly move, so there is
// also dust close to the ships, or you couldn't see that you are moving.
public partial class Starfield : Node2D
{
	[Export]
	public int DustCount = 1100;

	[Export]
	public float Extent = 5000f;

	private Color _tint = Colors.White;

	// Behind the dust there is something else in every sector. Called by the fight,
	// which knows where it is.
	public void ShowSector(int depth, int seed)
	{
		int sector = Sectors.Get(depth);

		// Half of the way, so that they are still stars
		_tint = Colors.White.Lerp(Sectors.GetColor(sector), 0.5f);

		SkyKind[] kinds = Settings.HasFewerEffects ? Array.Empty<SkyKind>() : Sky.GetKinds(depth);

		// Nothing moves around the black hole, also not the clouds behind it
		bool isStill = Sectors.IsAtBlackHole(depth);

		// From the back to the front, and no star shines through a planet or a black hole
		foreach (SkyKind kind in kinds.Where(kind => !Sky.HidesStars(kind)))
			AddChild(new Sky(kind, seed, isStill));

		AddChild(new FarStars(_tint));

		foreach (SkyKind kind in kinds.Where(Sky.HidesStars))
			AddChild(new Sky(kind, seed, isStill));

		QueueRedraw();
	}

	public override void _Draw()
	{
		// Same seed, so everyone sees the same dust
		var random = new RandomNumberGenerator { Seed = 2 };

		for (int i = 0; i < DustCount; i++)
		{
			var position = new Vector2(
				random.RandfRange(-Extent, Extent),
				random.RandfRange(-Extent, Extent)
			);

			DrawCircle(
				position,
				random.RandfRange(0.9f, 1.8f),
				new Color(_tint, random.RandfRange(0.12f, 0.45f))
			);
		}
	}
}
