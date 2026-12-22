using Godot;

// A shield generator of the Capital ship. It is shut most of the time and only
// opens to cool down, so a strong shot has to wait for the right moment. The
// two take turns, also after one of them is gone.
public partial class CapitalGenerator : Enemy
{
	private const double OpenTime = 4.5;
	private const double Round = 9.0;

	// How fast the shutters move, how far, and how thin they get
	private const float ShutterSpeed = 5f;
	private const float ShutAt = 31f;
	private const float OpenAt = 66f;
	private const float OpenWidth = 0.3f;

	private Sprite2D _left;
	private Sprite2D _right;
	private float _open;

	// The time of the run is the same everywhere, so nothing is sent for it
	private bool IsOpen =>
		Mathf.PosMod(Run.Time + (Position.X < 0f ? 0.0 : OpenTime), Round) < OpenTime;

	protected override bool IsShut => !IsOpen;

	public override void _Ready()
	{
		base._Ready();
		_left = GetNode<Sprite2D>("ShutterLeft");
		_right = GetNode<Sprite2D>("ShutterRight");
	}

	public override void _Process(double delta)
	{
		// Nothing to see while the turrets still protect it
		_open = Mathf.MoveToward(_open, IsProtected ? 0f : 1f, ShutterSpeed * (float)delta);

		float place = Mathf.Lerp(ShutAt, OpenAt, _open);
		var scale = new Vector2(Mathf.Lerp(1f, OpenWidth, _open), 1f);

		_left.Position = Vector2.Left * place;
		_right.Position = Vector2.Right * place;
		_left.Scale = scale;
		_right.Scale = scale;
	}
}
