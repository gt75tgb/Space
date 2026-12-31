using Godot;

// The hull, armor and shield bars of an enemy, and the ring that shows it can't be
// hurt right now. Doesn't turn with it.
public partial class EnemyStatus : Node2D
{
	// Above 1, so that it glows. Gold, because normal shields are blue.
	private static readonly Color ProtectedColor = new(2f, 1.5f, 0.5f);

	private static readonly Color WarningColor = new(2.2f, 0.5f, 0.3f);

	// Lanes wider than this are fainter, so that ships in them can be seen
	private const float NarrowLane = 40f;
	private const float FaintestLane = 0.3f;

	private static readonly Color FriendColor = new(0.35f, 0.85f, 0.45f);
	private static readonly Color VolatileColor = new(1f, 0.5f, 0.15f);

	// While the shield can't recharge
	private static readonly Color ShockedColor = new(1f, 0.95f, 0.35f);

	private readonly Enemy _enemy;

	private static readonly Color WeakColor = new(0.8f, 0.88f, 1f, 0.9f);
	private static readonly Color MarkColor = new(2.2f, 0.7f, 1.8f);

	// To hear when it gets hit
	private float _lastHull;
	private float _lastArmor;

	public EnemyStatus(Enemy enemy)
	{
		_enemy = enemy;
		_lastHull = enemy.Hull;
		_lastArmor = enemy.Armor;
	}

	// Godot creates one of these without arguments when it loads the script
	public EnemyStatus()
	{
	}

	public override void _Process(double delta)
	{
		GlobalRotation = 0f;
		QueueRedraw();

		if (_enemy != null)
			HearHits();
	}

	// Clients get whole numbers, and welders add a bit at a time
	private void HearHits()
	{
		// Or every hit would be heard three times
		if (_enemy.IsImage)
			return;

		if (_enemy.IsAlive && _enemy.Hull < _lastHull - 0.01f)
			FightSounds.Play(FightSound.HitHull, GlobalPosition);
		else if (_enemy.IsAlive && _enemy.Armor < _lastArmor - 0.01f)
			FightSounds.Play(FightSound.HitArmor, GlobalPosition);

		_lastHull = _enemy.Hull;
		_lastArmor = _enemy.Armor;
	}

	public override void _Draw()
	{
		if (_enemy == null || !_enemy.IsAlive)
			return;

		if (_enemy.IsProtected)
		{
			DrawCircle(Vector2.Zero, _enemy.Size * 1.15f, new Color(ProtectedColor, 0.02f));
			DrawArc(
				Vector2.Zero,
				_enemy.Size * 1.15f,
				0f,
				Mathf.Tau,
				48,
				new Color(ProtectedColor, 0.7f),
				4f
			);
			DrawProtectors();
		}

		if (_enemy.WarningLeft > 0.0 && !_enemy.DrawsOwnWarning)
			DrawWarning();

		if (_enemy.IsMarked)
			DrawMark();

		if (_enemy.IsWeak && !_enemy.IsUnseen)
			DrawWeak();

		if (_enemy.Variant != EnemyVariant.None)
			DrawVariant();

		if (_enemy.Title != "")
			DrawTitle();

		if (_enemy.TrickKind != PrimeTrick.None && !_enemy.IsUnseen)
			DrawTrick();

		DrawFlier(_enemy.Flier);

		ShieldCharge shield = _enemy.Shield;
		bool isUnhurt =
			_enemy.Hull >= _enemy.MaxHull &&
			_enemy.Armor >= _enemy.MaxArmor &&
			(shield == null || shield.Current >= shield.Max);

		// Full bars would only be in the way
		if (isUnhurt)
			return;

		DrawBar(0, _enemy.Hull / _enemy.MaxHull, _enemy.IsFriendly ? FriendColor : LifeBars.Hull);

		int row = 1;

		if (_enemy.MaxArmor > 0f)
			DrawBar(row++, _enemy.Armor / _enemy.MaxArmor, LifeBars.Armor);

		if (shield != null)
		{
			DrawBar(
				row,
				shield.Current / shield.Max,
				_enemy.IsShocked ? ShockedColor : LifeBars.Shield
			);
		}
	}

	// Lines to the shield tenders that have to go first
	private void DrawProtectors()
	{
		foreach (ShieldTender other in _enemy.Tenders)
		{
			Vector2 way = ToLocal(other.GlobalPosition);
			Vector2 ahead = way.Normalized();

			DrawLine(
				ahead * _enemy.Size * 1.15f,
				way - ahead * other.Size,
				new Color(ProtectedColor, 0.45f),
				2.5f
			);
		}
	}

	private const int TitleSize = 20;
	private static readonly Color TrickColor = new(1f, 0.55f, 0.6f);

	private void DrawTitle()
	{
		Font font = ThemeDB.FallbackFont;
		string title = Words.T(_enemy.Title);
		Vector2 size = font.GetStringSize(title, fontSize: TitleSize);
		var place = new Vector2(-size.X / 2f, -_enemy.Size - LifeBars.Gap - 62f);

		DrawStringOutline(font, place, title, fontSize: TitleSize, size: 5, modulate: Colors.Black);
		DrawString(font, place, title, fontSize: TitleSize, modulate: new Color(1f, 0.8f, 0.7f));
	}

	private static readonly Color FlierColor = new(1f, 0.62f, 0.66f);

	// The invader who flies it, above everything else that is written there
	private void DrawFlier(string name)
	{
		if (name == "")
			return;

		Font font = ThemeDB.FallbackFont;
		Vector2 size = font.GetStringSize(name, fontSize: TitleSize);
		bool isHigher = _enemy.Title != "" || _enemy.TrickKind != PrimeTrick.None || _enemy.Variant != EnemyVariant.None;
		var place = new Vector2(-size.X / 2f, -_enemy.Size - LifeBars.Gap - (isHigher ? 92f : 40f));

		DrawStringOutline(font, place, name, fontSize: TitleSize, size: 5, modulate: Colors.Black);
		DrawString(font, place, name, fontSize: TitleSize, modulate: FlierColor);
	}

	// Big enough to read it when the camera is far away
	private const int TrickSize = 27;

	// Its name, and whatever shows what it does right now
	private void DrawTrick()
	{
		_enemy.Trick?.Draw(this);

		Font font = ThemeDB.FallbackFont;
		string name = PrimeTricks.GetName(_enemy.TrickKind);
		Vector2 size = font.GetStringSize(name, fontSize: TrickSize);
		var place = new Vector2(-size.X / 2f, -_enemy.Size - LifeBars.Gap - 60f);

		DrawStringOutline(font, place, name, fontSize: TrickSize, size: 5, modulate: Colors.Black);
		DrawString(font, place, name, fontSize: TrickSize, modulate: TrickColor);
	}

	// Four corners around it, from a target painter
	private void DrawMark()
	{
		float reach = _enemy.Size * 1.1f + 8f;
		float length = reach * 0.45f;

		for (int i = 0; i < 4; i++)
		{
			Vector2 x = Vector2.Right.Rotated(i * Mathf.Pi / 2f);
			Vector2 y = x.Orthogonal();
			Vector2 corner = (x + y) * reach;

			DrawLine(corner, corner - x * length, MarkColor, 3f);
			DrawLine(corner, corner - y * length, MarkColor, 3f);
		}
	}

	// Two arrows down beside it: its guns do less damage
	private void DrawWeak()
	{
		var top = new Vector2(_enemy.Size * 1.15f + 14f, -10f);

		for (int i = 0; i < 2; i++)
		{
			Vector2 tip = top + Vector2.Down * (i * 10f + 7f);

			DrawPolyline(new[] { tip + new Vector2(-9f, -7f), tip, tip + new Vector2(9f, -7f) }, WeakColor, 3f);
		}
	}

	// A diamond in the color of what is special about it
	private void DrawVariant()
	{
		Color color = _enemy.Variant switch
		{
			EnemyVariant.Plated => LifeBars.Armor,
			EnemyVariant.Charged => LifeBars.Shield,
			EnemyVariant.Prime => Enemy.PrimeColor,
			_ => VolatileColor
		};

		var center = new Vector2(0f, -_enemy.Size - LifeBars.Gap - 42f);

		DrawColoredPolygon(
			new[]
			{
				center + new Vector2(0f, -10f),
				center + new Vector2(8f, 0f),
				center + new Vector2(0f, 10f),
				center + new Vector2(-8f, 0f)
			},
			color
		);
	}

	// A blinking lane in front of it
	private void DrawWarning()
	{
		Vector2 ahead = Vector2.Up.Rotated(_enemy.Rotation);
		Vector2 side = ahead.Orthogonal() * _enemy.WarningWidth / 2f;
		Vector2 end = ahead * _enemy.WarningLength;
		float blink = 0.5f + 0.5f * Mathf.Sin((float)_enemy.WarningLeft * 22f);
		float strength = Mathf.Clamp(NarrowLane / _enemy.WarningWidth, FaintestLane, 1f);

		DrawColoredPolygon(
			new[] { side, side + end, -side + end, -side },
			new Color(WarningColor, (0.08f + 0.12f * blink) * strength)
		);
		DrawLine(side, side + end, new Color(WarningColor, 0.8f), 4f);
		DrawLine(-side, -side + end, new Color(WarningColor, 0.8f), 4f);
	}

	private void DrawBar(int row, float fill, Color color)
	{
		LifeBars.Draw(this, _enemy.Size, row, fill, color);
	}
}
