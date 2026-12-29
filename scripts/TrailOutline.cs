using Godot;

// Shows the player of a Relic where it was four seconds ago, because it can go back there.
// Hardly to be seen until it is ready, with a dial that says how long that takes.
public partial class TrailOutline : Node2D
{
	private static readonly Color PaleColor = new(0.55f, 1.2f, 1.45f);

	private const float ReadyAlpha = 0.28f;
	private const float RestingAlpha = 0.1f;
	private const float DialSize = 118f;

	private readonly FightView _view;
	private Sprite2D _picture;
	private Ship _ship;
	private bool _wasReady;

	public TrailOutline(FightView view)
	{
		_view = view;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public TrailOutline()
	{
	}

	public override void _Process(double delta)
	{
		Ship ship = _view?.Run.Encounter == null ? null : _view.OwnShip;

		if (ship != _ship)
			Follow(ship);

		if (_ship?.Trail is not { Oldest: { } moment } trail)
		{
			Visible = false;
			return;
		}

		Visible = true;
		Position = Position.DistanceTo(moment.Position) > 200f
			? moment.Position
			: Position.Lerp(moment.Position, 1f - Mathf.Exp(-12f * (float)delta));
		_picture.Rotation = Mathf.LerpAngle(_picture.Rotation, moment.Rotation, 1f - Mathf.Exp(-12f * (float)delta));
		_picture.Modulate = new Color(PaleColor, trail.IsReady ? ReadyAlpha : RestingAlpha);

		if (trail.IsReady && !_wasReady)
			FightSounds.Play(FightSound.Reloaded, _ship.GlobalPosition);

		if (!trail.IsReady || !_wasReady)
			QueueRedraw();

		_wasReady = trail.IsReady;
	}

	private void Follow(Ship ship)
	{
		_ship = ship;
		_picture?.QueueFree();
		_picture = null;
		_wasReady = false;

		if (ship?.Trail == null)
			return;

		_picture = new Sprite2D
		{
			Texture = ship.GetNode<Sprite2D>("Sprite2D").Texture,
			VisibilityLayer = VisibilityLayer
		};
		AddChild(_picture);
	}

	public override void _Draw()
	{
		if (_ship?.Trail is { IsReady: false } trail)
			DrawArc(Vector2.Zero, DialSize, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * trail.Progress, 40, new Color(PaleColor, 0.6f), 3f, true);
	}
}
