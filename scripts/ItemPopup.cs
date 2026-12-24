using System.Collections.Generic;
using Godot;

// Explains an item or a ship: a big picture, every number that matters and what it means,
// and buttons for what can be done with it. Closes with Esc, a click next to it
// or after one of its buttons.
public partial class ItemPopup : CanvasLayer
{
	// Above the menu button, below the pause menu
	private const int PopupLayer = 10;

	private const float Width = 700f;
	private const float PictureSize = 132f;
	private const float NameWidth = 130f;
	private const float ValueWidth = 170f;
	private const float ButtonHeight = 40f;

	private static readonly Color DimColor = new(0f, 0f, 0.02f, 0.65f);

	// Parent is the screen, so that the popup is gone when that is. Ship is the
	// one the item is for.
	public static ItemPopup Open(
		Node parent,
		int itemId,
		ShipData ship,
		params PopupAction[] actions)
	{
		ItemData item = GameData.GetItem(itemId);

		return Open(
			parent,
			CreateHeader(
				item.Icon,
				GameData.GetItemName(itemId),
				$"{item.Rarity}  ·  {item.Category}",
				item.CategoryColor,
				item.Description,
				Rarities.GetColor(item.Rarity),
				UiStyle.GetFrame(item)
			),
			item.GetDetails(itemId, ship),
			actions
		);
	}

	// Now is the ship that the player has
	public static ItemPopup OpenShip(
		Node parent,
		ShipData ship,
		ShipData now,
		bool hasLargeMount,
		params PopupAction[] actions)
	{
		return Open(
			parent,
			CreateHeader(
				ship.Icon,
				ship.ShipName,
				"Ship",
				UiStyle.Good,
				ship.Description,
				Colors.White
			),
			ship.GetDetails(now, hasLargeMount),
			actions
		);
	}

	private static ItemPopup Open(
		Node parent,
		Control header,
		IEnumerable<ItemStat> details,
		PopupAction[] actions)
	{
		var popup = new ItemPopup { Layer = PopupLayer };

		popup.Build(header, details, actions);
		parent.AddChild(popup);
		Sounds.Play(Sound.PopupOpen);
		return popup;
	}

	private void Build(Control header, IEnumerable<ItemStat> details, PopupAction[] actions)
	{
		// Catches every click that isn't on the panel
		var dim = new ColorRect { Color = DimColor };
		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		dim.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true })
				Close();
		};
		AddChild(dim);

		var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(center);

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0f) };
		var margin = new MarginContainer();
		var rows = new VBoxContainer();

		foreach (string side in new[] { "left", "right", "top", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 12);

		rows.AddThemeConstantOverride("separation", 14);
		center.AddChild(panel);
		panel.AddThemeStyleboxOverride("panel", UiStyle.CreatePopupStyle());
		panel.AddChild(margin);
		margin.AddChild(rows);

		rows.AddChild(header);
		rows.AddChild(new HSeparator());

		foreach (ItemStat stat in details)
			rows.AddChild(CreateRow(stat));

		// The lines belong together, so they are closer to each other
		rows.AddThemeConstantOverride("separation", 4);
		rows.AddChild(new HSeparator());
		rows.AddChild(CreateButtons(actions));
	}

	private static HBoxContainer CreateHeader(
		Texture2D picture,
		string name,
		string category,
		Color categoryColor,
		string description,
		Color nameColor,
		Color? frame = null)
	{
		var header = new HBoxContainer();
		var texts = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };

		header.AddThemeConstantOverride("separation", 18);
		texts.AddThemeConstantOverride("separation", 4);
		header.AddChild(UiStyle.CreatePicture(picture, PictureSize, frame));
		header.AddChild(texts);
		texts.AddChild(CreateLabel(name, 24, nameColor));
		texts.AddChild(CreateLabel(category, 15, categoryColor));

		if (!string.IsNullOrEmpty(description))
			texts.AddChild(CreateLabel(description, 15, UiStyle.Quiet));

		return header;
	}

	private static HBoxContainer CreateRow(ItemStat stat)
	{
		var row = new HBoxContainer();
		Label name = CreateLabel(stat.Name, 14, UiStyle.Quiet);
		Label value = CreateLabel(stat.Value, 15, stat.IsBright ? UiStyle.Good : stat.IsFaint ? UiStyle.Quiet : Colors.White);
		Label text = CreateLabel(stat.Text, 14, UiStyle.Quiet);

		name.CustomMinimumSize = new Vector2(NameWidth, 0f);
		value.CustomMinimumSize = new Vector2(ValueWidth, 0f);
		text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		row.AddThemeConstantOverride("separation", 10);
		row.AddChild(name);
		row.AddChild(value);
		row.AddChild(text);

		if (stat.IsFaint)
			row.Modulate = new Color(1f, 1f, 1f, 0.6f);

		return row;
	}

	private HBoxContainer CreateButtons(PopupAction[] actions)
	{
		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
		buttons.AddThemeConstantOverride("separation", 10);

		foreach (PopupAction action in actions)
		{
			Button button = CreateButton(action.Text);

			button.Disabled = !action.IsEnabled;
			button.Pressed += () =>
			{
				QueueFree();
				Sounds.Play(action.Sound);
				action.Do();
			};
			buttons.AddChild(button);
		}

		Button close = CreateButton("Close");

		close.Pressed += Close;
		buttons.AddChild(close);
		return buttons;
	}

	private static Button CreateButton(string text)
	{
		return new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(110f, ButtonHeight),
			FocusMode = Control.FocusModeEnum.None
		};
	}

	private static Label CreateLabel(string text, int size, Color color)
	{
		var label = new Label { Text = text };

		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", color);
		return label;
	}

	// Before the pause menu gets it
	public override void _Input(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		Close();
	}

	private void Close()
	{
		Sounds.Play(Sound.PopupClose);
		QueueFree();
	}
}
