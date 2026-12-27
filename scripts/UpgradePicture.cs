using Godot;

// A small moving picture of what an augment does that is an Upgrade: the own gun is on the left, and what
// it fires at on the right. Everything repeats after a moment.
public partial class UpgradePicture : Control
{
	public static readonly Vector2 PictureSize = new(330f, 130f);

	private const float LoopTime = 2.4f;

	private static readonly Color BackColor = new(0.02f, 0.03f, 0.055f);
	private static readonly Color GunColor = new(0.5f, 0.95f, 0.7f);
	private static readonly Color FoeColor = new(1f, 0.45f, 0.35f);
	private static readonly Color ShotColor = new(1f, 0.85f, 0.55f);
	private static readonly Color BeamColor = new(0.55f, 0.85f, 1f);
	private static readonly Color CloudColor = new(0.5f, 0.95f, 0.6f);

	private static readonly Vector2 Muzzle = new(44f, 65f);
	private static readonly Vector2 Near = new(190f, 65f);
	private static readonly Vector2 Far = new(285f, 65f);

	private readonly Upgrade _upgrade;
	private float _age;

	// From 0 to 1 over and over
	private float T => _age % LoopTime / LoopTime;

	public UpgradePicture(Upgrade upgrade)
	{
		_upgrade = upgrade;
		CustomMinimumSize = PictureSize;
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = true;
	}

	// Godot creates one of these without arguments when it loads the script
	public UpgradePicture()
	{
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, PictureSize), BackColor);

		switch (_upgrade)
		{
			case Upgrade.Piercing:
				Foe(Near);
				Foe(Far);
				Shot(Muzzle, new Vector2(340f, 65f), T * 1.2f);
				Hit(Near, T, 0.52f);
				Hit(Far, T, 0.84f);
				break;

			case Upgrade.Ranging:
				Foe(Far, 17f);
				Shots(4, Far, true);
				break;

			case Upgrade.StoppingPower:
				float pushed = Mathf.Clamp((T - 0.45f) * 3f, 0f, 1f);
				Foe(new Vector2(200f + pushed * 70f, 65f));
				Shot(Muzzle, new Vector2(200f, 65f), T / 0.45f);
				break;

			case Upgrade.BigBlast:
				Foe(new Vector2(235f, 40f), 9f);
				Foe(new Vector2(285f, 85f), 9f);
				Shot(Muzzle, new Vector2(250f, 65f), T / 0.5f);
				Blast(new Vector2(250f, 65f), 34f, 0.5f, 0.35f);
				Blast(new Vector2(250f, 65f), 51f, 0.5f);
				break;

			case Upgrade.DirectHit:
				Foe(new Vector2(250f, 65f), 12f);
				Foe(new Vector2(290f, 40f), 8f);
				Shot(Muzzle, new Vector2(250f, 65f), T / 0.5f);
				Blast(new Vector2(250f, 65f), 48f, 0.5f, 0.3f);
				Blast(new Vector2(250f, 65f), 16f, 0.5f);
				Number("×2", new Vector2(250f, 30f), 0.55f);
				break;

			case Upgrade.MoreShells:
				Foe(new Vector2(270f, 38f));
				Foe(new Vector2(270f, 92f));
				Foe(new Vector2(275f, 65f));
				Shot(Muzzle, new Vector2(270f, 38f), T / 0.6f);
				Shot(Muzzle, new Vector2(275f, 65f), T / 0.6f);
				Blast(new Vector2(275f, 65f), 26f, 0.6f);
				Shot(Muzzle, new Vector2(270f, 92f), T / 0.6f);
				Blast(new Vector2(270f, 38f), 26f, 0.6f);
				Blast(new Vector2(270f, 92f), 26f, 0.6f);
				break;

			case Upgrade.Cloud:
				Shot(Muzzle, new Vector2(230f, 65f), T / 0.25f);
				Cloud(new Vector2(230f, 65f), 0.25f);
				Missile(new Vector2(330f - Mathf.Min(T, 0.75f) * 110f, 65f), T < 0.75f);
				Hit(new Vector2(250f, 65f), T, 0.75f);
				break;

			case Upgrade.Homing:
				Foe(new Vector2(275f, 30f));
				DrawMissile(Curve(T / 0.8f), Curve(T / 0.8f + 0.02f) - Curve(T / 0.8f), T < 0.8f);
				Hit(new Vector2(275f, 30f), T, 0.8f);
				break;

			case Upgrade.FastStart:
				Foe(Far);
				DrawMissile(Muzzle.Lerp(Far, Mathf.Min(T / 0.35f, 1f)), Vector2.Right, T < 0.35f);
				DrawMissile(Muzzle.Lerp(Far, Mathf.Min(T * T, 1f)) + Vector2.Down * 34f, Vector2.Right, true, 0.25f);
				Hit(Far, T, 0.35f);
				break;

			case Upgrade.FastLoading:
				Foe(Far);
				Shots(5, Far, false);
				Number("free", new Vector2(80f, 30f), 0.2f);
				Number("free", new Vector2(80f, 30f), 0.6f);
				break;

			case Upgrade.QuickStart:
				Foe(Far, 17f);
				Beam(Far, Mathf.Min(0.15f + T * 4f, 1.9f));
				break;

			case Upgrade.Efficient:
				Foe(Far);
				Beam(Far, T < 0.85f ? 1f : 0f);
				Bar(T * 0.7f);
				break;

			case Upgrade.Focus:
				Foe(Far, 17f);
				Beam(Far, 0.4f + T * 1.6f);
				break;

			case Upgrade.Sweep:
				Foe(Near);
				Foe(Far);
				Beam(new Vector2(330f, 65f), 1f);
				break;

			case Upgrade.MoreBolts:
				for (int i = 0; i < 5; i++)
				{
					var place = new Vector2(230f + (i % 2) * 55f, 17f + i * 24f);
					Foe(place, 8f);
					Bolt(Muzzle, place, i < 3 ? 0.4f : 1f);
				}

				break;

			case Upgrade.Discharge:
				Foe(Far, 15f);

				for (int i = -1; i <= 1; i++)
					Bolt(Muzzle + new Vector2(0f, i * 12f), Far + new Vector2(0f, i * 7f), 1f);

				break;

			case Upgrade.Paralysis:
				Foe(Far);
				Bolt(Muzzle, Far, T < 0.25f ? 1f : 0f);

				if (T > 0.25f)
					Number("can't fire", Far + new Vector2(-20f, -34f), 0.25f, 0.6f);

				break;

			case Upgrade.SharpEyes:
				Foe(new Vector2(300f, 65f), 7f);
				DrawArc(Muzzle, 200f, -0.5f, 0.5f, 24, new Color(GunColor, 0.2f), 1f);
				DrawArc(Muzzle, 250f, -0.4f, 0.4f, 24, new Color(GunColor, 0.6f), 1.5f);
				Shots(3, new Vector2(300f, 65f), false);
				break;

			case Upgrade.Interceptor:
				Missile(new Vector2(320f - Mathf.Min(T, 0.6f) * 150f, 65f), T < 0.6f);
				Shots(4, new Vector2(230f, 65f), false, 0.6f);
				Hit(new Vector2(230f, 65f), T, 0.6f);
				break;

			case Upgrade.RapidFire:
				Foe(Far);
				Shots(7, Far, false);
				break;

			case Upgrade.LongArm:
				Friend(Far);
				DrawLine(new Vector2(205f, 35f), new Vector2(205f, 95f), new Color(GunColor, 0.3f), 1f);
				Beam(Far, 1f);
				break;

			case Upgrade.TwoAtOnce:
				Friend(new Vector2(270f, 35f));
				Friend(new Vector2(270f, 95f));
				Beam(new Vector2(270f, 35f), 1f);
				Beam(new Vector2(270f, 95f), 0.6f);
				break;

			case Upgrade.Afterglow:
				Friend(Far);
				Beam(Far, T < 0.3f ? 1f : 0f);
				DrawArc(Far, 22f, 0f, Mathf.Tau, 32, new Color(BeamColor, T > 0.3f ? 0.9f - T * 0.7f : 0f), 3f);
				break;

			case Upgrade.BiggerWing:
				for (int i = 0; i < 7; i++)
					Craft(new Vector2(90f + T * 170f - Mathf.Abs(i - 3) * 16f, 65f + (i - 3) * 16f), i is > 0 and < 6 ? 0.5f : 1f);

				break;

			case Upgrade.Dogfighters:
				Craft(new Vector2(110f + T * 90f, 65f), 1f);
				Foe(new Vector2(210f + T * 90f, 65f), T < 0.6f ? 6f : 0f);
				Hit(new Vector2(264f, 65f), T, 0.6f);
				break;

			case Upgrade.FirstStrike:
				Foe(Far, 17f);

				for (int i = -1; i <= 1; i++)
					Craft(new Vector2(60f + Mathf.Min(T, 0.6f) * 270f, 65f + i * 20f), 1f);

				Number("×2", new Vector2(285f, 26f), 0.6f);
				break;

			case Upgrade.QuickDeck:
				for (int i = 0; i < 4; i++)
					Craft(new Vector2(60f + Mathf.Max(T * 4f - i, 0f) * 70f, 65f), T * 4f > i ? 1f : 0f);

				break;

			// Simply stronger
			default:
				Foe(Far, 15f);
				Shot(Muzzle, Far, T / 0.5f, 2f);
				Number("+50%", new Vector2(285f, 26f), 0.5f);
				break;
		}

		DrawGun();
	}

	private void DrawGun()
	{
		DrawCircle(new Vector2(26f, 65f), 11f, new Color(GunColor, 0.35f));
		DrawCircle(new Vector2(26f, 65f), 6f, GunColor);
		DrawLine(new Vector2(26f, 65f), Muzzle, GunColor, 5f);
	}

	private void Foe(Vector2 place, float size = 12f)
	{
		if (size <= 0f)
			return;

		DrawColoredPolygon(
			new[]
			{
				place + new Vector2(-size, 0f),
				place + new Vector2(size * 0.8f, -size * 0.8f),
				place + new Vector2(size * 0.4f, 0f),
				place + new Vector2(size * 0.8f, size * 0.8f)
			},
			FoeColor
		);
	}

	private void Friend(Vector2 place)
	{
		DrawRect(new Rect2(place - new Vector2(14f, 9f), new Vector2(28f, 18f)), GunColor);
	}

	private void Craft(Vector2 place, float strength)
	{
		DrawColoredPolygon(
			new[] { place + new Vector2(8f, 0f), place + new Vector2(-6f, -5f), place + new Vector2(-3f, 0f), place + new Vector2(-6f, 5f) },
			new Color(GunColor, strength)
		);
	}

	// Part is how much of the way it has flown
	private void Shot(Vector2 from, Vector2 to, float part, float width = 1f)
	{
		if (part is <= 0f or >= 1f)
			return;

		Vector2 place = from.Lerp(to, part);
		DrawLine(place - (to - from).Normalized() * 12f, place, ShotColor, 3f * width);
	}

	// Several in a row. With growing ones every hit is stronger.
	private void Shots(int count, Vector2 to, bool isGrowing, float until = 1f)
	{
		for (int i = 0; i < count; i++)
		{
			float start = (float)i / count * until;
			float part = (T - start) * 2.6f;

			if (T >= until)
				return;

			Shot(Muzzle, to, part, isGrowing ? 0.6f + i * 0.6f : 0.8f);

			if (isGrowing && part is > 1f and < 1.6f)
				DrawArc(to, 18f + i * 4f, 0f, Mathf.Tau, 24, new Color(ShotColor, 1.6f - part), 1f + i);
		}
	}

	private void Missile(Vector2 place, bool isThere)
	{
		if (isThere)
			DrawRect(new Rect2(place - new Vector2(8f, 2.5f), new Vector2(16f, 5f)), FoeColor);
	}

	private void DrawMissile(Vector2 place, Vector2 way, bool isThere, float strength = 1f)
	{
		if (!isThere)
			return;

		Vector2 ahead = way.Normalized();

		DrawLine(place - ahead * 26f, place - ahead * 9f, new Color(0.8f, 0.8f, 0.85f, 0.35f * strength), 4f);
		DrawLine(place - ahead * 9f, place + ahead * 7f, new Color(ShotColor, strength), 5f);
	}

	private static Vector2 Curve(float part)
	{
		part = Mathf.Clamp(part, 0f, 1f);

		Vector2 a = Muzzle.Lerp(new Vector2(210f, 80f), part);
		Vector2 b = new Vector2(210f, 80f).Lerp(new Vector2(275f, 30f), part);
		return a.Lerp(b, part);
	}

	private void Hit(Vector2 place, float time, float at)
	{
		float since = (time - at) * 5f;

		if (since is >= 0f and < 1f)
			DrawArc(place, 8f + since * 14f, 0f, Mathf.Tau, 24, new Color(ShotColor, 1f - since), 3f);
	}

	private void Blast(Vector2 place, float radius, float at, float strength = 1f)
	{
		float since = (T - at) * 2.4f;

		if (since is < 0f or >= 1f)
			return;

		DrawCircle(place, radius * Mathf.Min(since * 5f, 1f), new Color(ShotColor, 0.35f * strength * (1f - since)));
		DrawArc(place, radius * Mathf.Min(since * 5f, 1f), 0f, Mathf.Tau, 32, new Color(ShotColor, strength * (1f - since)), 2f);
	}

	private void Cloud(Vector2 place, float at)
	{
		if (T < at)
			return;

		for (int i = 0; i < 6; i++)
			DrawCircle(place + Vector2.FromAngle(i + _age * 0.3f) * 18f, 20f, new Color(CloudColor, 0.14f));
	}

	private void Beam(Vector2 to, float strength)
	{
		if (strength <= 0f)
			return;

		DrawLine(Muzzle, to, new Color(BeamColor, 0.3f), 10f * strength);
		DrawLine(Muzzle, to, BeamColor, 3f * strength);
	}

	private void Bolt(Vector2 from, Vector2 to, float strength)
	{
		if (strength <= 0f)
			return;

		var points = new Vector2[8];
		Vector2 side = (to - from).Normalized().Orthogonal();

		for (int i = 0; i < points.Length; i++)
		{
			float part = i / (points.Length - 1f);
			float off = i == 0 || i == points.Length - 1 ? 0f : Mathf.Sin(i * 2.7f + Mathf.Floor(_age * 14f) * 1.9f) * 6f;
			points[i] = from.Lerp(to, part) + side * off;
		}

		DrawPolyline(points, new Color(BeamColor, strength), 2.2f);
	}

	// How empty it is
	private void Bar(float part)
	{
		DrawRect(new Rect2(90f, 108f, 130f, 8f), new Color(1f, 1f, 1f, 0.12f));
		DrawRect(new Rect2(90f, 108f, 130f * Mathf.Clamp(part, 0f, 1f), 8f), FoeColor);
	}

	private void Number(string text, Vector2 middle, float at, float length = 0.35f)
	{
		float since = (T - at) / length;

		if (since is < 0f or >= 1f)
			return;

		Font font = GetThemeDefaultFont();
		float width = font.GetStringSize(text, fontSize: 18).X;

		DrawString(
			font,
			middle + new Vector2(-width / 2f, 6f - since * 8f),
			text,
			fontSize: 18,
			modulate: new Color(1f, 1f, 1f, Mathf.Min(2f - since * 2f, 1f))
		);
	}
}
