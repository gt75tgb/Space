using Godot;

// Explodes when its time is over, or right away when somebody destroys it. The
// circle shows how far that reaches.
public partial class OverloadedReactor : Enemy
{
	private const double Fuse = 12.0;
	private const float BlastRadius = 520f;
	private const float BlastDamage = 42f;

	private static readonly Color WarningColor = new(2.2f, 0.7f, 0.3f);

	// Every machine counts by itself
	private double _left = Fuse;

	public override bool IsObstacle => true;
	public override bool Leaks => true;

	public override void _Ready()
	{
		base._Ready();
		CollisionLayer = Layers.Obstacles;
	}

	public override void _Process(double delta)
	{
		_left -= delta;
		QueueRedraw();
	}

	protected override void Move(double delta)
	{
		if (Age >= Fuse)
			Run.DestroyEnemy(this);
	}

	public override void OnDestroyed()
	{
		Run.ExplodeAt(Position, BlastRadius, BlastDamage, Layers.BothSides);
	}

	public override void _Draw()
	{
		float part = 1f - (float)Mathf.Clamp(_left / Fuse, 0.0, 1.0);
		float blink = 0.5f + 0.5f * Mathf.Sin((float)(Fuse - _left) * (4f + 16f * part));

		DrawCircle(Vector2.Zero, BlastRadius, new Color(WarningColor, 0.02f + 0.05f * part * blink));
		DrawArc(Vector2.Zero, BlastRadius, 0f, Mathf.Tau, 96, new Color(WarningColor, 0.3f + 0.6f * part), 3f);
		DrawArc(Vector2.Zero, BlastRadius * part, 0f, Mathf.Tau, 96, new Color(WarningColor, 0.45f), 2f);

		string text = Mathf.Max(Mathf.CeilToInt(_left), 0).ToString();
		Font font = ThemeDB.FallbackFont;
		Vector2 size = font.GetStringSize(text, fontSize: 44);
		var place = new Vector2(-size.X / 2f, -62f);

		DrawStringOutline(font, place, text, fontSize: 44, size: 8, modulate: Colors.Black);
		DrawString(font, place, text, fontSize: 44, modulate: new Color(1f, 0.75f, 0.5f));
	}
}
