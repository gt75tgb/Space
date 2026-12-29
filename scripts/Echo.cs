using System;
using Godot;

// What stays where somebody has fired until the same shot comes again: a pale tuning fork
// for the weapons of the players, and a red afterimage of the whole ship for enemies.
// Nothing can hit it. Every machine has its own.
public partial class Echo : Node2D
{
	private static readonly Color OwnColor = new(0.55f, 1.35f, 1.6f);
	private static readonly Color EnemyColor = new(1.1f, 0.2f, 0.14f);

	private const float Weakest = 0.16f;
	private const float Strongest = 0.55f;

	// It lights up right before it fires
	private const float LastPart = 0.35f;

	// Around the barrel of a weapon of a player: how big the ring is that closes
	private const float RingSize = 26f;

	private const float LaneWidth = 2.5f;

	private readonly Action _fire;
	private readonly double _time;
	private readonly float _laneTime;
	private readonly float _laneLength;
	private readonly bool _isHostile;
	private readonly Vector2 _way;
	private readonly Sprite2D _picture;
	private double _left;

	// Godot creates one of these without arguments when it loads the script
	public Echo()
	{
	}

	public Echo(EchoGun gun, Vector2 position, float rotation, double time, Action fire)
	{
		_fire = fire;
		_time = _left = time;
		_isHostile = gun.OwnerId == 0;
		_way = Vector2.FromAngle(rotation);
		_laneTime = gun.WarnTime;
		_laneLength = _laneTime > 0f ? GetReach(gun) : 0f;
		Position = position;

		// An afterimage is below everything that flies
		ZIndex = _isHostile ? -1 : 1;

		// The script of a gun hides that it is a sprite
		Node2D shown = _isHostile ? FindBody(gun) : gun;

		if (shown == null || !gun.TakesImage())
			return;

		_picture = new Sprite2D
		{
			Texture = shown.Get("texture").As<Texture2D>(),
			Offset = shown.Get("offset").AsVector2(),
			Position = shown.GlobalPosition - position,
			Rotation = shown.GlobalRotation,
			Scale = shown.GlobalScale,
			Modulate = new Color(_isHostile ? EnemyColor : OwnColor, Weakest)
		};
		AddChild(_picture);
	}

	private static Node2D FindBody(Node gun)
	{
		for (Node node = gun.GetParent(); node != null; node = node.GetParent())
		{
			if (node is Enemy)
				return node.GetNodeOrNull<Node2D>("Sprite2D");
		}

		return null;
	}

	private static float GetReach(Gun gun)
	{
		Node shot = gun.BulletScene.Instantiate();
		float reach = shot is Bullet bullet ? bullet.Reach : 0f;

		shot.Free();
		return reach;
	}

	public override void _PhysicsProcess(double delta)
	{
		_left -= delta;

		if (_left > 0.0)
			return;

		_fire?.Invoke();
		QueueFree();
	}

	public override void _Process(double delta)
	{
		if (_picture != null)
		{
			// Slowly at first, and at the end in one go
			float near = 1f - Mathf.Clamp((float)_left / LastPart, 0f, 1f);
			float waited = 1f - Mathf.Clamp((float)(_left / _time), 0f, 1f);
			float strength = Mathf.Lerp(Weakest, Strongest, Mathf.Max(near, waited * 0.4f));

			_picture.Modulate = _picture.Modulate with { A = strength };
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_fire == null)
			return;

		float left = Mathf.Clamp((float)(_left / _time), 0f, 1f);

		if (!_isHostile)
		{
			DrawArc(Vector2.Zero, RingSize * left + 3f, 0f, Mathf.Tau, 24, new Color(OwnColor, 0.3f), 1.5f, true);
			return;
		}

		if (_left >= _laneTime)
			return;

		float part = 1f - (float)_left / _laneTime;

		DrawLine(Vector2.Zero, _way * _laneLength, new Color(EnemyColor * 2f, 0.15f + 0.45f * part), LaneWidth);
	}
}
