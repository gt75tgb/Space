using Godot;

// What a fighter or a bomber fires: a few short tracers or two tiny missiles. Only
// for the eyes, because the host has already decided what it hits.
public partial class CraftShot : Node2D
{
	private const float TracerSpeed = 950f;
	private const double TracerTime = 0.22;
	private const float MissileSpeed = 430f;
	private const double MissileTime = 0.45;

	// Above 1, so that they glow
	private static readonly Color OwnColor = new(1f, 2.1f, 1.3f);
	private static readonly Color EnemyColor = new(2.4f, 0.8f, 0.45f);
	private static readonly Color SmokeColor = new(0.7f, 0.7f, 0.75f, 0.35f);

	private static AudioStream _tracerSound;
	private static AudioStream _missileSound;

	private readonly bool _isBomber;
	private readonly Color _color;
	private readonly long _ownerId;
	private double _age;

	public CraftShot(WingCraft craft)
	{
		_isBomber = craft.IsBomber;
		_color = craft.IsOwn ? OwnColor : EnemyColor;
		_ownerId = craft.OwnerId;
		Position = craft.Position;
		Rotation = craft.Rotation;
	}

	// Godot creates one of these without arguments when it loads the script
	public CraftShot()
	{
	}

	public override void _Ready()
	{
		_tracerSound ??= GD.Load<AudioStream>("res://audio/fight/gun_point_defense.wav");
		_missileSound ??= GD.Load<AudioStream>("res://audio/fight/gun_micro_missile.wav");
		FightSounds.PlayShot(_isBomber ? _missileSound : _tracerSound, GlobalPosition, _ownerId);
	}

	public override void _Process(double delta)
	{
		_age += delta;
		QueueRedraw();

		if (_age >= (_isBomber ? MissileTime : TracerTime))
			QueueFree();
	}

	// Up is ahead
	public override void _Draw()
	{
		if (_isBomber)
		{
			float flown = (float)_age * MissileSpeed;

			foreach (float side in new[] { -5f, 5f })
			{
				var nose = new Vector2(side, -10f - flown);

				DrawLine(nose + Vector2.Down * Mathf.Min(flown, 34f), nose, SmokeColor, 2f);
				DrawRect(new Rect2(nose - new Vector2(1.5f, 7f), new Vector2(3f, 7f)), _color);
			}

			return;
		}

		for (int i = 0; i < 3; i++)
		{
			float at = 10f + (float)_age * TracerSpeed - i * 26f;

			if (at < 10f)
				continue;

			foreach (float side in new[] { -3f, 3f })
				DrawLine(new Vector2(side, -at), new Vector2(side, -at - 11f), _color, 1.5f);
		}
	}
}
