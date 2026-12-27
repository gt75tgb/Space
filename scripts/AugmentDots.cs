using Godot;

// One small mark for every augment slot of a weapon, at the edge of its square. Full ones are
// filled.
public partial class AugmentDots : Control
{
	private const float DotSize = 5f;
	private const float Gap = 3f;

	private int _filled;
	private int _slots;

	public AugmentDots()
	{
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Show(int filled, int slots)
	{
		_filled = filled;
		_slots = slots;
		QueueRedraw();
	}

	public override void _Draw()
	{
		float width = _slots * DotSize + (_slots - 1) * Gap;
		Color edge = new(0f, 0f, 0f, 0.6f);
		Color color = UiStyle.Ink(UiStyle.Good);

		for (int i = 0; i < _slots; i++)
		{
			var dot = new Rect2((Size.X - width) / 2f + i * (DotSize + Gap), Size.Y - DotSize - 1f, DotSize, DotSize);

			if (i < _filled)
			{
				DrawRect(dot.Grow(1f), UiLook.IsLogbook ? UiLook.SlotPaper : edge);
				DrawRect(dot, color);
			}
			else
			{
				DrawRect(dot, new Color(UiStyle.Ink(UiStyle.Quiet), 0.75f), false, 1f);
			}
		}
	}
}
