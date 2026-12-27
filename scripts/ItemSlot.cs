using Godot;

// A square with a picture in the middle. Used wherever items are shown without
// much text.
public partial class ItemSlot : Button, ILooks
{
	// Space between the edge and the picture
	private const float Padding = 6f;

	private readonly ColorRect _back;
	private readonly TextureRect _picture;
	private readonly Label _corner;
	private readonly Label _ammo;
	private AugmentDots _dots;
	private bool _isEmpty;

	public ItemSlot()
	{
		// Lighter than the rest, because many pictures are dark
		_back = new ColorRect
		{
			Color = UiStyle.SlotBack,
			Visible = false,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 3);
		AddChild(_back);

		_picture = new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, (int)Padding);
		AddChild(_picture);

		_corner = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_corner.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 3);
		_corner.AddThemeFontSizeOverride("font_size", 12);
		_corner.AddThemeConstantOverride("outline_size", 4);
		AddChild(_corner);

		// At the top, because the level is at the bottom
		_ammo = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_ammo.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 1);
		_ammo.AddThemeFontSizeOverride("font_size", 11);
		_ammo.AddThemeConstantOverride("outline_size", 4);
		AddChild(_ammo);

		ClipText = true;
		AddThemeFontSizeOverride("font_size", 13);
		ThemeTypeVariation = "SlotButton";
		RefreshLook();
	}

	public void RefreshLook()
	{
		foreach (Label label in new[] { _corner, _ammo })
		{
			label.AddThemeColorOverride("font_outline_color", UiLook.Halo);
			label.AddThemeColorOverride("font_color", UiLook.OverPicture);
		}

		// The other looks have a light button
		_back.Color = UiLook.IsPlain ? UiStyle.SlotBack : Colors.Transparent;
		ShowEmptyAmmo();
	}

	private void ShowEmptyAmmo()
	{
		_ammo.AddThemeColorOverride("font_color", _isEmpty ? UiStyle.Ink(UiStyle.Bad) : UiLook.OverPicture);
	}

	public ItemSlot(float size) : this()
	{
		CustomMinimumSize = Vector2.One * size;
	}

	// Empty text is what it shows without an item, for example its size
	public void ShowItem(int? itemId, string emptyText)
	{
		ItemData item = itemId is int id ? GameData.GetItem(id) : null;

		_picture.Texture = UiStyle.GetIcon(item?.Icon);
		Text = item == null ? emptyText : "";
		TooltipText = "";
		_corner.Text = "";
		_ammo.Text = "";
		_back.Visible = item != null;

		if (item == null)
			return;

		TooltipText = item.FullDescription;

		if (GameData.GetLevel(itemId.Value) is > 0 and int level)
			_corner.Text = $"+{level}";
	}

	// Only for weapons on the ship
	public void ShowAugments(int filled, int slots)
	{
		if (_dots == null)
		{
			_dots = new AugmentDots();
			_dots.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 3);
			AddChild(_dots);
		}

		_dots.Show(filled, slots);
	}

	// What is left of what a weapon can carry. Nothing for those that need none.
	public void ShowAmmo(int? itemId)
	{
		int max = itemId is int id ? GameData.GetMaxAmmo(id) : 0;

		if (max <= 0)
		{
			_ammo.Text = "";
			return;
		}

		int ammo = GameData.GetAmmo(itemId.Value);

		_ammo.Text = Words.T($"{ammo}/{max}");
		_isEmpty = ammo == 0;
		ShowEmptyAmmo();
	}
}
