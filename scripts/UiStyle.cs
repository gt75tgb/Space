using System.Collections.Generic;
using System.Linq;
using Godot;

// Colors that mean the same thing on every screen. The look of panels and
// buttons is in ui/theme.tres.
public static class UiStyle
{
	public static readonly Color Shield = new(0.3f, 0.6f, 1f);
	public static readonly Color Armor = new(0.95f, 0.78f, 0.32f);
	public static readonly Color Hull = new(0.93f, 0.32f, 0.3f);
	public static readonly Color Power = new(0.45f, 0.92f, 1f);
	public static readonly Color Engine = new(1f, 0.62f, 0.8f);
	public static readonly Color Credits = new(1f, 0.82f, 0.35f);

	// What a fight is about
	public static readonly Color Target = new(1f, 0.88f, 0.15f);

	// Behind pictures
	public static readonly Color SlotBack = new(0.13f, 0.18f, 0.26f);

	public static readonly Color Good = new(0.5f, 0.95f, 0.55f);
	public static readonly Color Bad = new(1f, 0.5f, 0.42f);
	public static readonly Color Quiet = new(0.58f, 0.66f, 0.77f);

	// No yellow, that is for targets
	private static readonly Color[] Players =
	{
		new(0.4f, 0.95f, 0.55f),
		new(1f, 0.6f, 0.25f),
		new(0.7f, 0.5f, 1f),
		new(1f, 0.55f, 0.85f)
	};

	// Picture -> the same one without the empty space around it
	private static readonly Dictionary<Texture2D, Texture2D> _icons = new();

	// The same on every machine, because everyone knows the same IDs
	public static Color GetPlayerColor(IEnumerable<long> playerIds, long id)
	{
		int index = playerIds.Order().ToList().IndexOf(id);
		return Players[Mathf.PosMod(index, Players.Length)];
	}

	// Fits into an empty slot
	public static string GetShortName(SlotType slotType) => slotType switch
	{
		SlotType.Small => "S",
		SlotType.Medium => "M",
		SlotType.Large => "L",
		SlotType.Hangar => "H",
		_ => ""
	};

	// What goes around a picture, nothing for common items
	public static Color? GetFrame(ItemData item)
	{
		return item.Rarity == Rarity.Common ? null : Rarities.GetColor(item.Rarity);
	}

	// A picture in the middle of a lighter square
	public static PanelContainer CreatePicture(Texture2D picture, float size, Color? frame = null)
	{
		var style = new StyleBoxFlat { BgColor = SlotBack };
		style.SetCornerRadiusAll(4);

		if (frame is { } color)
		{
			style.BorderColor = color;
			style.SetBorderWidthAll(2);
		}

		var panel = new PanelContainer
		{
			CustomMinimumSize = Vector2.One * size,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		panel.AddThemeStyleboxOverride("panel", style);
		panel.AddChild(new TextureRect
		{
			Texture = GetIcon(picture),
			CustomMinimumSize = Vector2.One * (size - 10f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = Control.MouseFilterEnum.Ignore
		});

		return panel;
	}

	// Like other panels, but the screen behind it doesn't shine through
	public static StyleBoxFlat CreatePopupStyle()
	{
		var style = new StyleBoxFlat
		{
			BgColor = new Color(0.065f, 0.09f, 0.13f),
			BorderColor = new Color(0.25f, 0.5f, 0.75f)
		};

		style.SetBorderWidthAll(1);
		style.SetCornerRadiusAll(5);
		style.SetContentMarginAll(10f);
		return style;
	}

	// A line around a picture, for example around the ship of a player
	public static Sprite2D CreateOutline(Texture2D picture, Color color)
	{
		var material = new ShaderMaterial
		{
			Shader = GD.Load<Shader>("res://ui/outline.gdshader")
		};

		material.SetShaderParameter("line_color", new Color(color, 0.85f));
		return new Sprite2D { Texture = picture, Material = material };
	}

	public static Color GetColor(DamageKind kind) => kind switch
	{
		DamageKind.Energy => new Color(0.74f, 0.66f, 1f),
		DamageKind.Kinetic => new Color(1f, 0.7f, 0.42f),
		DamageKind.Plasma => new Color(0.45f, 1f, 0.6f),
		_ => Quiet
	};

	// Some pictures have more empty space on one side, so they would not be in
	// the middle of their slot.
	public static Texture2D GetIcon(Texture2D picture)
	{
		if (picture == null)
			return null;

		if (_icons.TryGetValue(picture, out Texture2D icon))
			return icon;

		icon = picture;

		if (VisualStyle.GetUsedRect(picture) is Rect2 used)
			icon = new AtlasTexture { Atlas = picture, Region = used };

		_icons[picture] = icon;
		return icon;
	}

	// After another style was chosen. Changes those that are already on the screen.
	public static void RefreshIcons()
	{
		foreach (var (picture, icon) in _icons)
		{
			if (icon is AtlasTexture atlas && VisualStyle.GetUsedRect(picture) is Rect2 used)
				atlas.Region = used;
		}
	}
}
