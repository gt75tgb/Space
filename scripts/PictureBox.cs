using Godot;

// A picture in the middle of a square, with a colored frame for rare items
public partial class PictureBox : PanelContainer, ILooks
{
	private readonly Color? _frame;

	// Godot creates one of these without arguments when it loads the script
	public PictureBox()
	{
	}

	public PictureBox(Texture2D picture, float size, Color? frame)
	{
		_frame = frame;
		CustomMinimumSize = Vector2.One * size;
		SizeFlagsVertical = SizeFlags.ShrinkCenter;
		MouseFilter = MouseFilterEnum.Ignore;

		AddChild(new TextureRect
		{
			Texture = UiStyle.GetIcon(picture),
			CustomMinimumSize = Vector2.One * (size - 10f),
			SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore
		});
		RefreshLook();
	}

	public void RefreshLook() => AddThemeStyleboxOverride("panel", CreateStyle());

	private StyleBox CreateStyle()
	{
		if (UiLook.IsLogbook)
		{
			return _frame is { } pencil
				? new DraftBox(UiLook.SlotPaper, UiStyle.Ink(pencil), 2.2f, false, 3f)
				: new DraftBox(UiLook.SlotPaper, UiLook.Pencil, 1.2f, false, 3f);
		}

		if (UiLook.IsGunmetal)
		{
			return new PlateBox(
				_frame ?? UiLook.SlotEdge,
				UiLook.SlotPlate,
				UiLook.SlotPlate,
				Colors.Transparent,
				5f,
				_frame == null ? 1.5f : 2f
			);
		}

		var style = new StyleBoxFlat { BgColor = UiStyle.SlotBack };
		style.SetCornerRadiusAll(4);

		if (_frame is { } color)
		{
			style.BorderColor = color;
			style.SetBorderWidthAll(2);
		}

		return style;
	}
}
