using System.Collections.Generic;
using System.Linq;
using Godot;

// A steady beam, pointing along its own right side. Every pulse from the gun
// keeps it on a bit longer and works once on whatever the beam touches.
public partial class Beam : Node2D
{
	// How much the width flickers, as a part of the full width
	private const float Flicker = 0.2f;

	// All of these are per pulse
	[Export]
	public float Damage = 0f;

	[Export]
	public float SlowSeconds = 0f;

	// Seconds that everybody does more damage to the target
	[Export]
	public float MarkSeconds = 0f;

	// What the target is covered in
	[Export]
	public PackedScene TargetEffect;

	// How long it has to stay on somebody until it is as strong as it gets, and how
	// much stronger that is
	private const float FocusTime = 3f;
	private const float FocusFactor = 0.8f;

	// How close somebody has to be for the second beam, and how much longer a
	// mark stays with Afterglow
	private const float SecondReach = 420f;
	private const double GlowTime = 4.0;

	// How many bodies a beam can go through
	private const int MostInLine = 12;

	private Upgrade _upgrades;
	private float _length;
	private Node2D _focused;
	private float _focusedFor;
	private Vector2? _second;

	private RayCast2D _ray;
	private Line2D _halo;
	private Line2D _core;
	private CpuParticles2D _flare;
	private CpuParticles2D _stream;
	private CpuParticles2D _sparks;

	private float _haloWidth;
	private float _coreWidth;
	private double _timeLeft;
	private bool _hasPulse;
	private bool _dealsDamage;
	private float _power;
	private DamageKind _kind;
	private Attacker _attacker;

	public override void _Ready()
	{
		_ray = GetNode<RayCast2D>("Ray");
		_halo = GetNode<Line2D>("Halo");
		_core = GetNode<Line2D>("Core");
		_flare = GetNode<CpuParticles2D>("Flare");
		_stream = GetNode<CpuParticles2D>("Stream");
		_sparks = GetNode<CpuParticles2D>("Sparks");

		_length = _ray.TargetPosition.X;
		_haloWidth = _halo.Width;
		_coreWidth = _core.Width;
		SetParts(false, false);

		ExceptOwnShip();
	}

	private readonly List<Node2D> _own = new();

	// The beam starts inside its own ship and must not hit it
	private void ExceptOwnShip()
	{
		_own.Clear();

		for (Node node = GetParent(); node != null; node = node.GetParent())
		{
			if (node is not CollisionObject2D ship)
				continue;

			_ray.AddException(ship);
			_own.Add(ship);
		}
	}

	// Power is how much stronger than normal the gun is.
	public void Pulse(
		bool dealsDamage,
		double duration,
		uint targetMask,
		float power,
		DamageKind kind,
		Attacker attacker,
		Upgrade upgrades,
		float reach)
	{
		_upgrades = upgrades;
		_ray.TargetPosition = new Vector2(_length * reach, 0f);
		_kind = kind;
		_attacker = attacker;
		_power = power;
		_ray.CollisionMask = targetMask;
		_dealsDamage = dealsDamage;
		_timeLeft = duration;
		_hasPulse = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		_timeLeft -= delta;

		if (_timeLeft <= 0.0)
		{
			SetParts(false, false);
			_focused = null;
			ShowSecond(null);
			return;
		}

		if (_upgrades.HasFlag(Upgrade.Sweep))
		{
			GoThrough();
			return;
		}

		_ray.ForceRaycastUpdate();

		bool isTouching = _ray.IsColliding();
		Vector2 end = isTouching
			? ToLocal(_ray.GetCollisionPoint())
			: _ray.TargetPosition;

		Stretch(end);
		SetParts(true, isTouching);

		Node2D body = isTouching ? ShieldBubble.GetBody(_ray.GetCollider() as Node2D) : null;

		Focus(body, delta);
		ShowSecond(_upgrades.HasFlag(Upgrade.TwoAtOnce) && body != null ? FindSecond(body) : null);

		if (_hasPulse && body != null)
			Touch(body);

		_hasPulse = false;
	}

	// Everything in its line, until a rock stops it
	private void GoThrough()
	{
		Vector2 end = _ray.TargetPosition;
		int count = 0;

		_ray.ClearExceptions();
		ExceptOwnShip();

		for (; count < MostInLine; count++)
		{
			_ray.ForceRaycastUpdate();

			if (!_ray.IsColliding() || _ray.GetCollider() is not CollisionObject2D hit)
				break;

			Node2D body = ShieldBubble.GetBody(hit);

			if (_hasPulse)
				Touch(body);

			if (body is not Enemy { IsObstacle: false })
			{
				end = ToLocal(_ray.GetCollisionPoint());
				break;
			}

			_ray.AddException(hit);

			if (body is CollisionObject2D other && other != hit)
				_ray.AddException(other);
		}

		// The first one gets stronger like with any other beam
		Stretch(end);
		SetParts(true, count > 0);
		_hasPulse = false;
	}

	private void Focus(Node2D body, double delta)
	{
		if (body != _focused)
			_focusedFor = 0f;

		_focused = body;
		_focusedFor += (float)delta;
	}

	private float GetFocus(Node2D body)
	{
		return _upgrades.HasFlag(Upgrade.Focus) && body == _focused
			? 1f + FocusFactor * Mathf.Min(_focusedFor / FocusTime, 1f)
			: 1f;
	}

	// Somebody else of the same kind who is close to the first one. Every machine finds
	// the same.
	private Node2D FindSecond(Node2D first)
	{
		return Nearby.Find(this, first.GlobalPosition, SecondReach, _ray.CollisionMask)
			.Where(body => body != first && !_own.Contains(body) && body is Ship or Enemy { IsObstacle: false, IsAlive: true })
			.MinBy(body => body.GlobalPosition.DistanceSquaredTo(first.GlobalPosition));
	}

	private void ShowSecond(Node2D body)
	{
		if (_hasPulse && body != null)
			Touch(body);

		_second = body == null ? null : ToLocal(body.GlobalPosition);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_second is not Vector2 end)
			return;

		DrawLine(Vector2.Zero, end, new Color(_halo.DefaultColor, _halo.DefaultColor.A * 0.7f), _haloWidth * 0.7f);
		DrawLine(Vector2.Zero, end, _core.DefaultColor, _coreWidth * 0.7f);
	}

	// Particles that are already flying fade out by themselves.
	private void SetParts(bool isOn, bool isTouching)
	{
		_halo.Visible = isOn;
		_core.Visible = isOn;
		_flare.Emitting = isOn;
		_stream.Emitting = isOn;
		_sparks.Emitting = isTouching;
	}

	private void Stretch(Vector2 end)
	{
		float flicker = 1f - Flicker * GD.Randf();

		_halo.Points = new[] { Vector2.Zero, end };
		_halo.Width = _haloWidth * flicker;
		_core.Points = _halo.Points;
		_core.Width = _coreWidth * flicker;

		// Particles appear along the whole beam
		_stream.Position = end / 2f;
		_stream.EmissionRectExtents =
			new Vector2(end.Length() / 2f, _stream.EmissionRectExtents.Y);

		_sparks.Position = end;
	}

	private void Touch(Node2D body)
	{
		// A marked enemy shows that by itself
		if (TargetEffect != null && body is IDamageable)
			ClingingEffect.AddTo(body, TargetEffect);

		if (SlowSeconds > 0f && body is ISlowable slowable)
			slowable.Slow(SlowSeconds);

		bool glows = _upgrades.HasFlag(Upgrade.Afterglow);

		if (MarkSeconds > 0f && body is Enemy marked)
			marked.Mark(MarkSeconds + (glows ? GlowTime : 0.0), _power);

		if (!_dealsDamage)
			return;

		if (Damage > 0f && body is IDamageable target)
			target.TakeDamage(Damage * _power * GetFocus(body), _kind, _attacker);
	}
}
