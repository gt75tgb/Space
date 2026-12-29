using Godot;

// The frame around what is chosen on a page of split screen, in the color of its player. There
// is no cursor to see there, only this. On the big page it also says who has it right now.
public partial class ChosenFrame : Control
{
	private const float Width = 3.5f;
	private const float EdgeWidth = 2f;
	private const float Corner = 7f;

	// How far around the button it is, and how much that changes all the time, so that it is
	// found right away on a full page
	private const float Distance = 4f;
	private const float Breath = 2f;
	private const float BreathSpeed = 4.5f;

	// How fast it goes to the next one, and how long it gets smaller when something is pressed
	private const float Speed = 24f;
	private const double PressTime = 0.12;

	private const int NameSize = 15;

	private static readonly Color Edge = new(0.02f, 0.03f, 0.05f, 0.85f);

	private readonly PadCursor _cursor;
	private readonly StyleBoxFlat _edge = new() { DrawCenter = false, BorderColor = Edge };
	private readonly StyleBoxFlat _line = new();
	private readonly StyleBoxFlat _plate = new() { BorderColor = Edge };

	private Rect2 _place;
	private bool _isRound;
	private double _time;
	private double _pressLeft;

	public ChosenFrame(PadCursor cursor)
	{
		_cursor = cursor;
		MouseFilter = MouseFilterEnum.Ignore;
		_edge.SetBorderWidthAll((int)(Width + EdgeWidth * 2f));
		_line.SetBorderWidthAll((int)Width);
		_plate.SetCornerRadiusAll(4);
		_plate.SetBorderWidthAll(1);
	}

	// Godot creates one of these without arguments when it loads the script
	public ChosenFrame()
	{
	}

	public void Press() => _pressLeft = PressTime;

	public override void _Process(double delta)
	{
		_time += delta;
		_pressLeft -= delta;

		if (_cursor.GetChosen(out _isRound) is not { } goal)
		{
			Visible = false;
			return;
		}

		// On a new page it is there at once
		float share = Visible ? 1f - Mathf.Exp(-Speed * (float)delta) : 1f;

		_place = new Rect2(_place.Position.Lerp(goal.Position, share), _place.Size.Lerp(goal.Size, share));
		Visible = true;
		QueueRedraw();
	}

	public override void _Draw()
	{
		Seat seat = _cursor.Holder;
		Color color = Seats.GetColor(this, seat);
		float breath = _pressLeft > 0.0 ? -Breath : (Mathf.Sin((float)_time * BreathSpeed) + 1f) / 2f * Breath;

		// Never cut off at the edge of the screen
		Rect2 line = _place.Grow(Distance + breath).Intersection(GetViewportRect().Grow(-EdgeWidth));
		int corner = (int)(_isRound ? line.Size.X / 2f : Corner);

		_edge.SetCornerRadiusAll(corner + (int)EdgeWidth);
		_line.SetCornerRadiusAll(corner);
		_line.BorderColor = color;
		_line.BgColor = new Color(color, _pressLeft > 0.0 ? 0.3f : 0.1f);
		DrawStyleBox(_edge, line.Grow(EdgeWidth));
		DrawStyleBox(_line, line);

		if (_cursor.ShowsName)
			DrawName(seat.Name, color, line);
	}

	// On the line above it, because tooltips are below. With a color behind it, because there can be
	// text of the page.
	private void DrawName(string name, Color color, Rect2 line)
	{
		Font font = GetThemeDefaultFont();
		Vector2 size = new(font.GetStringSize(name, fontSize: NameSize).X + 14f, NameSize + 6f);
		float left = _isRound ? line.GetCenter().X - size.X / 2f : line.Position.X + 10f;
		var plate = new Rect2(
			Mathf.Clamp(left, 4f, GetViewportRect().Size.X - size.X - 4f),
			Mathf.Max(line.Position.Y - size.Y + (_isRound ? -2f : 6f), 2f),
			size
		);

		_plate.BgColor = color;
		DrawStyleBox(_plate, plate);
		DrawString(font, plate.Position + new Vector2(7f, NameSize + 1f), name, fontSize: NameSize, modulate: new Color(Edge, 1f));
	}
}
