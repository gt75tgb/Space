using Godot;

// The stars of a fight. They are as far away as everything else in the Sky, and hardly move.
public partial class FarStars : Node2D
{
	private const int Count = 1100;

	// In pixels of the screen, to each side of its middle. Enough for very wide windows.
	private const float Extent = 1500f;

	private readonly Color _tint = Colors.White;

	// Who sees them, see Sky
	public SeatView Part { get; init; }

	public FarStars(Color tint)
	{
		_tint = tint;
		ShowBehindParent = true;
	}

	// Godot creates one of these without arguments when it loads the script
	public FarStars()
	{
	}

	public override void _Process(double delta) => Sky.PutFarAway(this, Vector2.Zero, Part);

	public override void _Draw()
	{
		// Same seed, so everyone sees the same sky
		var random = new RandomNumberGenerator { Seed = 1 };
		var dots = new Dots();

		for (int i = 0; i < Count; i++)
		{
			var position = new Vector2(
				random.RandfRange(-Extent, Extent),
				random.RandfRange(-Extent, Extent)
			);

			dots.Add(position, random.RandfRange(0.5f, 1.4f), new Color(_tint, random.RandfRange(0.2f, 0.8f)));
		}

		dots.Draw(this);
	}
}
