using System.Linq;
using Godot;

// The name of what is below the mouse in a fight, and one line about it. Only for things
// that lie around or stand still, because in front of ships it would be in the way.
public partial class HoverInfo : Control
{
	// Small things are hard to point at
	private const float SmallestReach = 34f;

	private const int NameSize = 15;
	private const int TipSize = 13;
	private const float Padding = 8f;
	private const float LineGap = 4f;
	private static readonly Vector2 FromMouse = new(20f, 16f);

	private static readonly Color BackColor = new(0.02f, 0.05f, 0.09f, 0.88f);

	private readonly FightView _view;

	public HoverInfo(FightView view)
	{
		_view = view;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	// Godot creates one of these without arguments when it loads the script
	public HoverInfo()
	{
	}

	public override void _Process(double delta) => QueueRedraw();

	// The smallest one when there are several
	public Enemy Find(Vector2 place)
	{
		return _view.Run.Enemies
			.Where(enemy =>
				enemy.Tip != "" &&
				enemy.IsAlive &&
				!enemy.IsUnseen &&
				!enemy.IsImage &&
				(!enemy.Counts || enemy.Speed <= 0f) &&
				enemy.GlobalPosition.DistanceTo(place) < Mathf.Max(enemy.Size, SmallestReach))
			.MinBy(enemy => enemy.Size);
	}

	// In the arena. With a finger it is what was tapped last, for a moment.
	private Vector2? GetPointed()
	{
		return FightInput.IsTouch ? _view.Controls.Touch?.TipPlace : _view.Aim;
	}

	public override void _Draw()
	{
		if (_view?.Run.Encounter == null || GetPointed() is not { } pointed || Find(pointed) is not { } enemy)
			return;

		Font font = GetThemeDefaultFont();
		float nameHeight = font.GetHeight(NameSize);
		float width = Mathf.Max(
			font.GetStringSize(enemy.DisplayName, fontSize: NameSize).X,
			font.GetStringSize(Words.T(enemy.Tip), fontSize: TipSize).X
		);
		Vector2 size = new Vector2(width, nameHeight + LineGap + font.GetHeight(TipSize)) + Vector2.One * Padding * 2f;

		// Next to the mouse, but always on the screen
		Vector2 place = (GetViewport().CanvasTransform * pointed + FromMouse).Clamp(Vector2.Zero, Size - size);
		Vector2 text = place + Vector2.One * Padding;

		if (UiLook.IsPlain)
			DrawRect(new Rect2(place, size), BackColor);
		else
			DrawStyleBox(GetThemeStylebox("panel", "TooltipPanel"), new Rect2(place, size).Grow(4f));

		DrawString(font, text + new Vector2(0f, font.GetAscent(NameSize)), enemy.DisplayName, fontSize: NameSize, modulate: UiStyle.Ink(Colors.White));
		DrawString(
			font,
			text + new Vector2(0f, nameHeight + LineGap + font.GetAscent(TipSize)),
			Words.T(enemy.Tip),
			fontSize: TipSize,
			modulate: UiStyle.Ink(UiStyle.Quiet)
		);
	}
}
