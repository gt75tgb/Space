using System.Linq;
using Godot;

// The big one of the Caretakers, an elite. It has twelve lamps, and with every one that
// lights up it attacks: a volley, a beam that swings, or three circles, in turns. Every
// second attack leaves something behind. That doesn't fire after a moment, like the echo of
// the others. It waits, see MidnightEcho, until all lamps are lit. Then all that are left
// fire at once.
public partial class Midnight : OrbitingEnemy
{
	public const int Lamps = 12;

	// Most elites are beaten in less than a minute, so all of them have to be lit before that
	private const double LampTime = 2.5;
	private const double FirstLamp = 2.0;
	private const double LampWarning = 0.7;
	private const int LampsPerEcho = 2;

	// After the twelfth lamp, and how long it takes until all of them fire
	private const double PauseBeforeEnd = 2.0;
	public const double FinaleTime = 3.0;

	// There are never more of them than this, for any number of players
	private const int MostEchoes = 24;

	private const int Volley = 0;
	private const int Beam = 1;
	private const int Circles = 2;
	private const int Attacks = 3;

	private const float CircleRoom = 190f;

	// Where the lamps are in the picture, from its middle
	private static readonly Vector2 Dial = new(0f, -15f);
	private const float LampDistance = 156f;

	private static readonly Color LampColor = new(2.6f, 0.75f, 0.4f);
	private static readonly Color HandColor = new(2.6f, 1.7f, 1.2f);

	[Export]
	public PackedScene Echo;

	private Sprite2D _picture;
	private Node2D _lights;

	// Every machine counts the warnings, so nothing else has to be sent
	private bool _wasWarning;
	private int _lit;

	// Host only
	private double _nextIn = FirstLamp;
	private int _attack;
	private bool _isAttacking;

	// All of them are lit, and what it has left behind aims
	public bool IsFinale => _lit > Lamps && WarningLeft > 0.0;

	public override bool DrawsOwnWarning => true;
	protected override bool WantsToFire => false;

	// The side that its beam swings to
	public override float ShotDistance => _attack % 2 == 0 ? 1f : -1f;

	public override void _Ready()
	{
		base._Ready();

		_picture = GetNode<Sprite2D>("Sprite2D");
		_lights = new Node2D();
		_lights.Draw += DrawLamps;
		_picture.AddChild(_lights);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);

		bool isWarning = WarningLeft > 0.0;

		if (isWarning && !_wasWarning)
			_lit++;
		else if (!isWarning && _wasWarning && _lit > Lamps)
			_lit = 0;

		_wasWarning = isWarning;
	}

	protected override void Move(double delta)
	{
		base.Move(delta);
		_nextIn -= delta;

		if (_nextIn > 0.0 || Target == null)
			return;

		if (!_isAttacking)
		{
			// The clock goes on whether it sees anybody or not
			_isAttacking = true;
			_nextIn = _lit >= Lamps ? FinaleTime : LampWarning;
			Warn(_nextIn);
			return;
		}

		_isAttacking = false;

		if (_lit > Lamps || _lit == 0)
		{
			FireEchoes();
			_nextIn = LampTime;
			return;
		}

		int count = Run.PlayerCount switch { 1 => 1, 4 => 3, _ => 2 };

		for (int i = 0; i < count; i++)
			Attack(_lit % LampsPerEcho == 0);

		_nextIn = _lit >= Lamps ? PauseBeforeEnd : LampTime - LampWarning;
	}

	private void Attack(bool leavesEcho)
	{
		int attack = _attack++ % Attacks;
		Vector2 place = Target.GlobalPosition;

		if (attack == Circles)
		{
			float turn = GD.Randf() * Mathf.Tau;

			Run.FireGun(Id, Mounts, Circles, place);

			for (int i = 0; i < 2; i++)
				Run.FireGun(Id, Mounts, Circles, place + Vector2.FromAngle(turn + i * Mathf.Pi) * CircleRoom);
		}
		else
			Run.FireGun(Id, Mounts, attack, place);

		if (leavesEcho && Run.Enemies.Count(enemy => enemy is MidnightEcho) < MostEchoes)
			Run.SpawnEnemy(Echo, GlobalPosition, Rotation);
	}

	private void FireEchoes()
	{
		foreach (MidnightEcho echo in Run.Enemies.OfType<MidnightEcho>().ToArray())
			echo.Fire();
	}

	public override void OnDestroyed()
	{
		foreach (MidnightEcho echo in Run.Enemies.OfType<MidnightEcho>().ToArray())
			echo.Fade();

		base.OnDestroyed();
	}

	public override void _Process(double delta) => _lights.QueueRedraw();

	private void DrawLamps()
	{
		int lit = Mathf.Min(_lit, Lamps);

		// All of them blink before the end
		float strength = IsFinale && Mathf.PosMod(WarningLeft, 0.4) < 0.2 ? 0.35f : 1f;

		for (int i = 0; i < lit; i++)
		{
			Vector2 place = Dial + Vector2.FromAngle(Mathf.DegToRad(i * 30f + 15f) - Mathf.Pi / 2f) * LampDistance;

			_lights.DrawCircle(place, 13f, new Color(LampColor, 0.22f * strength));
			_lights.DrawCircle(place, 7f, new Color(LampColor, strength));
		}

		// The small hand goes to the next lamp
		Vector2 hand = Vector2.FromAngle(Mathf.DegToRad(lit * 30f) - Mathf.Pi / 2f);
		_lights.DrawLine(Dial + hand * 40f, Dial + hand * 70f, HandColor, 5f);
	}
}
