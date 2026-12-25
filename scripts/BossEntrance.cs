using System.Collections.Generic;
using System.Linq;
using Godot;

// During the pause before a fight with a boss: the camera glides to it, its name comes up,
// and the camera goes back. The host waits that much longer for it (RunManager), and every
// machine shows it by itself. Whoever has seen it can click it away and read the list of
// enemies instead.
public partial class BossEntrance : Control
{
	public const double Duration = 3.8;

	// Until the camera is there, and when it starts to go back
	private const double GlideTime = 1.2;
	private const double BackAt = Duration - 0.8;

	private const double NameAt = 0.9;
	private const double FadeTime = 0.35;

	private const float BarHeight = 86f;
	private const float NameHeight = 178f;
	private const int NameSize = 58;
	private const int LineSize = 19;

	// How much more than the boss fits on the screen
	private const float Room = 1.35f;

	private static readonly Color BarColor = new(0f, 0f, 0f, 0.92f);
	private static readonly Color LineColor = new(1f, 0.45f, 0.38f);


	private readonly string _name;
	private readonly string _line;
	private readonly Rect2 _boss;
	private double _age;

	public bool IsOver => _age >= Duration;

	// How far the camera is on its way, from 0 to 1
	private float Way => (float)(_age < BackAt
		? Mathf.SmoothStep(0.0, GlideTime, _age)
		: 1.0 - Mathf.SmoothStep(BackAt, Duration, _age));

	// Null when there is nobody to show
	public static BossEntrance Create(EncounterData fight, IEnumerable<Enemy> enemies)
	{
		Enemy[] parts = enemies.Where(enemy => enemy.IsBoss).ToArray();
		Enemy[] leaders = parts.Where(enemy => enemy.IsLeader).ToArray();

		if (parts.Length == 0)
			return null;

		Vector2 middle = GetBox(leaders.Length > 0 ? leaders : parts).GetCenter();
		Vector2 half = GetBox(parts).Size / 2f;

		return new BossEntrance(fight, new Rect2(middle - half, half * 2f));
	}

	private static Rect2 GetBox(Enemy[] enemies)
	{
		return enemies
			.Select(enemy => new Rect2(enemy.Position, Vector2.Zero).Grow(enemy.Size))
			.Aggregate((one, other) => one.Merge(other));
	}

	private BossEntrance(EncounterData fight, Rect2 boss)
	{
		_name = Words.T(fight.EncounterName);
		_line = Words.T(fight.BossLine);
		_boss = boss;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.FullRect);
	}

	// Godot creates one of these without arguments when it loads the script
	public BossEntrance()
	{
	}

	// Where the camera looks instead of at the own ship
	public Vector2 GetView(Vector2 own) => own.Lerp(_boss.GetCenter(), Way);

	// How far away it is, so that all of the boss is on the screen. Closest is the zoom of
	// the scene, and normal how far away the player likes it.
	public float GetZoomOut(float normal, float closest, float most)
	{
		Vector2 screen = GetViewportRect().Size - new Vector2(0f, BarHeight * 2f);
		float wanted = Mathf.Max(_boss.Size.X / screen.X, _boss.Size.Y / screen.Y) * Room * closest;

		return Mathf.Lerp(normal, Mathf.Clamp(wanted, 1f, most), Way);
	}

	public override void _Ready() => FightSounds.PlayWarning(FightSound.BossPhase);

	public override void _Process(double delta)
	{
		_age += delta;
		QueueRedraw();
	}

	public override void _Input(InputEvent input)
	{
		if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } or InputEventScreenTouch { Pressed: true } ||
			input.IsActionPressed("ui_accept"))
		{
			_age = Duration;
		}
	}

	public override void _Draw()
	{
		float bar = BarHeight * Way;
		var fade = (float)(Mathf.SmoothStep(NameAt, NameAt + FadeTime, _age) *
			(1.0 - Mathf.SmoothStep(BackAt - FadeTime, BackAt, _age)));

		DrawRect(new Rect2(0f, 0f, Size.X, bar), BarColor);
		DrawRect(new Rect2(0f, Size.Y - bar, Size.X, bar), BarColor);

		if (fade <= 0f)
			return;

		// Comes in from the side, and never stops completely
		float shift = 46f * (1f - fade) - (float)(_age - NameAt) * 7f;
		var place = new Vector2(Size.X * 0.09f + shift, Size.Y - NameHeight + 60f);
		Font font = GetThemeDefaultFont();

		DrawStringOutline(font, place, _name, fontSize: NameSize, size: 14, modulate: new Color(0f, 0f, 0f, 0.8f * fade));
		DrawString(font, place, _name, fontSize: NameSize, modulate: new Color(1f, 1f, 1f, fade));
		DrawRect(new Rect2(place + new Vector2(2f, 13f), new Vector2(240f * fade, 2f)), new Color(LineColor, fade));
		DrawString(font, place + new Vector2(2f, 46f), _line, fontSize: LineSize, modulate: new Color(LineColor, fade));
	}
}
