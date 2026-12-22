using System.Linq;
using Godot;

// Tiny guns that the bigger ships of the enemies have. They only fire at the fighters and
// bombers of the players. Every machine picks and draws by itself with what it
// shows, so nothing is sent. Only the host hurts craft.
public partial class SmallGuns : Node2D
{
	// Four shots destroy a craft with 5 hull. How fast they come is different for
	// every ship, see Enemy.CraftPerSecond.
	private const int ShotsPerCraft = 4;
	private const float Damage = 1.25f;

	// From the edge of the ship. Craft fire from about 200.
	private const float Reach = 300f;

	private const double LookPause = 0.1;
	private const double TracerTime = 0.12;
	private const float TracerLength = 26f;

	// Above 1, so that it glows
	private static readonly Color TracerColor = new(2.4f, 1.1f, 0.5f);

	private static AudioStream _sound;

	private readonly Enemy _body;
	private readonly Run _run;

	private WingCraft _craft;
	private Vector2 _aim;
	private double _shotIn = GD.RandRange(0.0, 0.25);
	private double _tracerLeft;
	private int _shots;

	public SmallGuns(Enemy body, Run run)
	{
		_body = body;
		_run = run;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public SmallGuns()
	{
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_tracerLeft > 0.0)
		{
			_tracerLeft -= delta;
			QueueRedraw();
		}

		_shotIn -= delta;

		if (_shotIn > 0.0 || _run.IsPaused || !_body.CanUseSmallGuns)
			return;

		// One craft after the other, so that they don't only get scratches
		if (!IsInReach(_craft))
			_craft = _run.Wings.FindOwnCraft(GlobalPosition, Reach + _body.Size);

		if (_craft == null || !IsItsTurn())
		{
			_shotIn = LookPause;
			return;
		}

		// What is left over counts for the next one, or it would be slower than it says
		_shotIn = Mathf.Max(_shotIn, -delta) + 1.0 / (ShotsPerCraft * _body.CraftPerSecond);
		_tracerLeft = TracerTime;
		_body.RevealByShot();
		_aim = _craft.GlobalPosition;

		if (_shots++ % ShotsPerCraft == 0)
		{
			_sound ??= GD.Load<AudioStream>("res://audio/fight/gun_point_defense.wav");
			FightSounds.PlayShot(_sound, GlobalPosition, 0);
		}

		if (Multiplayer.IsServer())
			_craft.TakeDamage(Damage);
	}

	private bool IsInReach(WingCraft craft)
	{
		return IsInstanceValid(craft) &&
			craft.IsAlive &&
			!craft.IsQueuedForDeletion() &&
			craft.GlobalPosition.DistanceTo(GlobalPosition) < Reach + _body.Size;
	}

	// A boss with many parts is one ship, so only its closest part fires
	private bool IsItsTurn()
	{
		if (_body.Stage == 0)
			return true;

		Vector2 place = _craft.GlobalPosition;

		return _run.Enemies
			.Where(enemy => enemy.Stage > 0 && enemy.CanUseSmallGuns)
			.MinBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(place)) == _body;
	}

	// A short line that flies to the craft
	public override void _Draw()
	{
		if (_tracerLeft <= 0.0)
			return;

		Vector2 aim = ToLocal(_aim);
		Vector2 way = aim.Normalized();
		float from = Mathf.Min(_body.Size * 0.5f, aim.Length());
		float nose = Mathf.Lerp(from, aim.Length(), 1f - (float)(_tracerLeft / TracerTime));

		DrawLine(way * Mathf.Max(from, nose - TracerLength), way * nose, TracerColor, 1.5f);
	}
}
