using System;
using System.Collections.Generic;
using Godot;

// Shows what a new level of a faction or a clue has opened: its sign slams onto the screen, pulls
// in light, and bursts into the new thing. Everything is worked out from the time, so
// that a click can jump to the end. After that a click closes it.
public partial class UnlockPopup : CanvasLayer
{
	// The moments of the animation in seconds. The sound has the same ones, see unlock in
	// tools/make_sounds.py.
	public const float Slam = 0.5f;
	public const float Burst = 1.15f;
	private const float End = 2.3f;

	// What is left of it after a click, so that a double click doesn't close it too
	private const float AfterSkip = 0.35f;

	private const int PopupLayer = 10;
	private const float PictureSize = 164f;
	private const float SignSize = 150f;
	private const float SmallSign = 0.36f;

	private static readonly Vector2 StageSize = new(680f, 540f);
	private static readonly Vector2 Middle = new(StageSize.X / 2f, 230f);
	private static readonly Vector2 SignPlace = new(StageSize.X / 2f, 30f);

	// Hides the screen behind it, because its texts would be right behind these
	private static readonly Color BackColor = new(0.004f, 0.006f, 0.02f);

	public event Action Closed;

	private float _time;

	private ColorRect _back;
	private ColorRect _flash;
	private Control _shaken;
	private Control _sign;
	private Control _prize;
	private UnlockBurst _burst;
	private Button _button;

	// Clues are as cold as what the first ones have left behind
	private static readonly Color ClueColor = new(0.5f, 0.88f, 0.98f);

	public static UnlockPopup Open(Node parent, Faction faction, int level, Unlock unlock)
	{
		return Open(
			parent,
			Factions.GetColor(faction),
			Words.T($"{Factions.GetName(faction)}, level {level}"),
			size => new FactionEmblem(faction, size) { Size = Vector2.One * size },
			unlock
		);
	}

	// What the clues have opened, see Clues
	public static UnlockPopup Open(Node parent, int clues, Unlock unlock)
	{
		return Open(
			parent,
			ClueColor,
			Words.T($"{clues} clues"),
			size =>
			{
				Control picture = UiStyle.CreatePicture(GD.Load<Texture2D>("res://sprites/Clue_site.png"), size, ClueColor);

				picture.Size = Vector2.One * size;
				return picture;
			},
			unlock
		);
	}

	// Its sign is made in the size that it needs
	private static UnlockPopup Open(Node parent, Color color, string title, Func<float, Control> createSign, Unlock unlock)
	{
		var popup = new UnlockPopup { Layer = PopupLayer };

		popup.Build(color, title, createSign, unlock);
		popup.ShowTime();
		parent.AddChild(popup);
		Sounds.Play(Sound.Unlock);
		return popup;
	}

	// =========================
	// PARTS
	// =========================

	private void Build(Color color, string title, Func<float, Control> createSign, Unlock unlock)
	{
		_back = AddCover(BackColor);
		_back.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
				Continue();
		};

		var room = new PopupRoom();
		var stage = new Control
		{
			CustomMinimumSize = StageSize,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		AddChild(room);
		room.AddChild(stage);

		// The room decides where the stage is, so only what is in it can shake
		_shaken = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		stage.AddChild(_shaken);

		_burst = new UnlockBurst(color) { Position = Middle };
		_shaken.AddChild(_burst);

		_prize = CreatePrize(createSign, unlock, color);
		_prize.PivotOffset = _prize.Size / 2f;
		_prize.Position = Middle - _prize.Size / 2f;
		_shaken.AddChild(_prize);

		_sign = createSign(SignSize);
		_sign.PivotOffset = Vector2.One * SignSize / 2f;
		_shaken.AddChild(_sign);

		AddLine(title, 18, color, 60f, 0.1f);
		AddLine(unlock.Headline, 34, Colors.White, 82f, 0.2f);
		AddLine(unlock.Name, 28, unlock.Color, 330f, 0.35f);
		AddLine(unlock.Kind, 15, unlock.KindColor, 370f, 0.45f);
		AddLine(unlock.Text, 17, Colors.White, 394f, 0.55f);
		AddLine(unlock.Hint, 15, UiStyle.Quiet, 426f, 0.7f);

		_button = new Button
		{
			Text = "Continue",
			Size = new Vector2(180f, 42f),
			Position = new Vector2((StageSize.X - 180f) / 2f, 474f),
			FocusMode = Control.FocusModeEnum.None
		};
		_button.Pressed += Close;
		_shaken.AddChild(_button);

		_flash = AddCover(color.Lightened(0.6f));
		_flash.MouseFilter = Control.MouseFilterEnum.Ignore;
	}

	private ColorRect AddCover(Color color)
	{
		var cover = new ColorRect { Color = color };

		cover.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(cover);
		return cover;
	}

	private static Control CreatePrize(Func<float, Control> createSign, Unlock unlock, Color color)
	{
		if (unlock.Picture != null)
		{
			Control picture = UiStyle.CreatePicture(unlock.Picture, PictureSize, color);

			picture.Size = Vector2.One * PictureSize;
			return picture;
		}

		if (string.IsNullOrEmpty(unlock.Value))
			return createSign(PictureSize);

		Label value = Popup.CreateSpaceLabel(unlock.Value, 104, unlock.Color);

		value.Size = new Vector2(StageSize.X, PictureSize);
		value.HorizontalAlignment = HorizontalAlignment.Center;
		value.VerticalAlignment = VerticalAlignment.Center;
		value.AddThemeConstantOverride("outline_size", 14);
		value.AddThemeColorOverride("font_outline_color", new Color(BackColor, 0.8f));
		return value;
	}

	private readonly record struct Line(Label Label, float Top, float Start);

	private readonly List<Line> _lines = new();

	// Delay is how long after the burst it comes
	private void AddLine(string text, int size, Color color, float top, float delay)
	{
		if (string.IsNullOrEmpty(text))
			return;

		Label label = Popup.CreateSpaceLabel(text, size, color);

		label.Size = new Vector2(StageSize.X, 0f);
		label.HorizontalAlignment = HorizontalAlignment.Center;

		// The rays are behind them
		label.AddThemeConstantOverride("outline_size", 7);
		label.AddThemeColorOverride("font_outline_color", new Color(BackColor, 0.8f));
		_shaken.AddChild(label);
		_lines.Add(new Line(label, top, Burst + delay));
	}

	// =========================
	// ANIMATION
	// =========================

	public override void _Process(double delta)
	{
		_time += (float)delta;
		ShowTime();
	}

	// From 0 to 1 between two moments
	private float GetPart(float from, float to) => Mathf.Clamp((_time - from) / (to - from), 0f, 1f);

	private static float SlowDown(float part) => 1f - Mathf.Pow(1f - part, 3f);

	// Goes a bit too far and comes back
	private static float Overshoot(float part)
	{
		const float Extra = 1.9f;
		float left = part - 1f;

		return 1f + (Extra + 1f) * left * left * left + Extra * left * left;
	}

	private static void Fade(CanvasItem item, float alpha) => item.Modulate = new Color(1f, 1f, 1f, alpha);

	private void ShowTime()
	{
		Fade(_back, GetPart(0f, 0.3f));
		_burst.Show(_time);
		_shaken.Position = GetShake();
		ShowSign();
		ShowFlash();

		_prize.Visible = _time >= Burst;
		_prize.Scale = Vector2.One * Mathf.Max(Overshoot(GetPart(Burst, Burst + 0.45f)), 0.01f);

		foreach (Line line in _lines)
		{
			float part = SlowDown(GetPart(line.Start, line.Start + 0.35f));

			Fade(line.Label, part);
			line.Label.Position = new Vector2(0f, line.Top + 16f * (1f - part));
		}

		float shown = GetPart(End - 0.3f, End);

		_button.Visible = shown > 0f;
		Fade(_button, shown);
	}

	private void ShowSign()
	{
		float fall = GetPart(0f, Slam);
		float charge = GetPart(Slam, Burst);
		float leave = SlowDown(GetPart(Burst, Burst + 0.5f));

		// Falls faster and faster, swells while it pulls in light, and then makes room
		float size = _time < Slam
			? Mathf.Lerp(4.5f, 1f, fall * fall * fall)
			: Mathf.Lerp(1f + 0.18f * charge * charge, SmallSign, leave);

		Vector2 tremble = _time is > Slam and < Burst
			? new Vector2(Mathf.Sin(_time * 91f), Mathf.Cos(_time * 77f)) * 3.5f * charge * charge
			: Vector2.Zero;

		Fade(_sign, fall);
		_sign.Scale = Vector2.One * size;
		_sign.Position = Middle.Lerp(SignPlace, leave) + tremble - _sign.Size / 2f;
	}

	private Vector2 GetShake()
	{
		if (!Settings.HasCameraShake)
			return Vector2.Zero;

		float strength = _time >= Slam ? 9f * Mathf.Exp(-(_time - Slam) * 11f) : 0f;

		if (_time >= Burst)
			strength += 12f * Mathf.Exp(-(_time - Burst) * 9f);

		return new Vector2(Mathf.Sin(_time * 83f), Mathf.Cos(_time * 67f)) * strength;
	}

	private void ShowFlash()
	{
		float strength = 0f;

		if (_time >= Burst && !Settings.HasFewerEffects)
			strength = 0.22f * Mathf.Pow(1f - GetPart(Burst, Burst + 0.45f), 2f);

		Fade(_flash, strength);
	}

	// =========================
	// CLOSING
	// =========================

	public override void _Input(InputEvent @event)
	{
		// It opens by itself, so the menu can already be in front of it
		if (GetNode<PauseMenu>("/root/PauseMenu").IsOpen ||
			!(@event.IsActionPressed("ui_cancel") || @event.IsActionPressed("ui_accept")))
		{
			return;
		}

		GetViewport().SetInputAsHandled();
		Continue();
	}

	private void Continue()
	{
		if (_time >= End)
			Close();
		else
			_time = Mathf.Max(_time, End - AfterSkip);
	}

	private void Close()
	{
		Sounds.Play(Sound.PopupClose);
		QueueFree();
		Closed?.Invoke();
	}
}
