using Godot;

// A panel over everything else that closes with Esc, a click next to it or its
// button. For lists that only explain something. One with buttons of its own only
// closes with a click next to it when it says so, so that nothing is missed by accident.
public partial class Popup : CanvasLayer
{
	private const int PopupLayer = 10;

	private static readonly Color DimColor = new(0f, 0f, 0.02f, 0.7f);

	// Puts the content into a new one and opens that
	public static Popup Open(Node parent, string title, Control content, Control buttons = null, bool closesOutside = false)
	{
		// One that opens from another one has to be above it. With the same layer, the order
		// would depend on where they are among their siblings.
		var popup = new Popup { Layer = GetLayer(parent) };

		popup.Build(title, content, buttons, closesOutside || buttons == null);
		parent.AddChild(popup);
		Sounds.Play(Sound.PopupOpen);
		return popup;
	}

	// Also for ItemPopup
	public static int GetLayer(Node parent)
	{
		while (parent is not null and not Popup and not ItemPopup)
			parent = parent.GetParent();

		return parent is CanvasLayer below ? below.Layer + 1 : PopupLayer;
	}

	private void Build(string title, Control content, Control buttons, bool closesOutside)
	{
		var dim = new ColorRect { Color = DimColor };
		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		dim.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true } && closesOutside)
				Close();
		};
		AddChild(dim);

		var center = new PopupRoom();
		AddChild(center);

		var panel = new PanelContainer();
		var rows = new VBoxContainer();

		panel.ThemeTypeVariation = "PopupBox";
		rows.AddThemeConstantOverride("separation", 12);
		center.AddChild(panel);
		panel.AddChild(rows);

		Label head = CreateLabel(title, 24, Colors.White);
		head.HorizontalAlignment = HorizontalAlignment.Center;
		rows.AddChild(head);
		rows.AddChild(content);

		if (buttons != null)
		{
			rows.AddChild(buttons);
			return;
		}

		var close = new Button
		{
			Text = "Close",
			CustomMinimumSize = new Vector2(140f, 36f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd
		};
		close.Pressed += Close;
		rows.AddChild(close);
	}

	public static Label CreateLabel(string text, int size, Color color)
	{
		var label = new Label { Text = text };

		label.AddThemeFontSizeOverride("font_size", size);

		if (size >= UiLook.TitleSize)
			label.ThemeTypeVariation = "TitleLabel";

		UiStyle.SetTextColor(label, color);
		return label;
	}

	// For pages that are dark in every look, because they show space
	public static Label CreateSpaceLabel(string text, int size, Color color)
	{
		Label label = CreateLabel(text, size, color);

		label.RemoveMeta(UiLook.TextColor);
		label.AddThemeColorOverride("font_color", color);
		return label;
	}

	public override void _Input(InputEvent @event)
	{
		if (!@event.IsActionPressed("ui_cancel"))
			return;

		GetViewport().SetInputAsHandled();
		Close();
	}

	public event System.Action Closed;

	public void Close()
	{
		Sounds.Play(Sound.PopupClose);
		QueueFree();
		Closed?.Invoke();
	}
}
