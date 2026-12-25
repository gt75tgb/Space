using Godot;

// A button that shows what something is, what it can do and what it costs.
public partial class ItemCard : Button
{
	private const float SlotSize = 64f;

	// For screens with many of them
	private const float SmallSlotSize = 54f;
	private bool _isCompact;

	// On a phone: a small card with the picture above, and only what is needed to choose. A
	// tap opens the rest.
	public static readonly Vector2 TileSize = new(187f, 140f);
	private const float TileSlotSize = 60f;
	private bool _isTile;

	private Label _title;
	private Label _price;
	private Label _category;
	private Label _place;
	private Label _stats;
	private Label _text;
	private Label _note;
	private Control _content;

	// Godot creates one of these without arguments when it loads the script
	public ItemCard()
	{
		// Pressed ones stay light, because their texts keep their colors
		ThemeTypeVariation = "CardButton";
	}

	public ItemCard(Vector2 size, Texture2D picture, string title, Color? frame = null, bool isCompact = false) : this()
	{
		_isCompact = isCompact;
		_isTile = size == TileSize;
		CustomMinimumSize = size;
		Build(picture, frame);
		_title.Text = title;
	}

	// Compact cards have room for four lines
	public static ItemCard ForItem(Vector2 size, int itemId, bool isCompact = false)
	{
		ItemData item = GameData.GetItem(itemId);
		var card = new ItemCard(size, item.Icon, GameData.GetItemName(itemId), UiStyle.GetFrame(item), isCompact)
		{
			TooltipText = item.FullDescription
		};

		UiStyle.SetTextColor(card._title, Rarities.GetColor(item.Rarity));
		card.SetCategory(item.Category, item.CategoryColor);
		string upgrades = GameData.DescribeUpgrades(itemId);

		// What it has learned is more important than what everybody knows about it
		card.SetText(
			item.GetStats(itemId),
			upgrades == "" ? FightInput.Adapt(item.Description) : upgrades
		);
		return card;
	}

	// The picture with the price beside it, and three lines below
	private void BuildTile(Container margin, Texture2D picture, Color? frame)
	{
		var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

		lines.AddThemeConstantOverride("separation", 0);
		margin.AddChild(lines);

		var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

		lines.AddChild(top);
		top.AddChild(UiStyle.CreatePicture(picture, TileSlotSize, frame));

		var side = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			MouseFilter = MouseFilterEnum.Ignore
		};

		side.AddThemeConstantOverride("separation", 0);
		top.AddChild(side);
		_price = AddLine(side, 20, UiStyle.Credits);
		_place = AddLine(side, 13, UiStyle.Quiet);
		_price.Visible = true;
		_price.HorizontalAlignment = _place.HorizontalAlignment = HorizontalAlignment.Right;

		_title = AddLine(lines, 16, Colors.White);
		_title.Visible = true;
		_category = AddLine(lines, 13, UiStyle.Quiet);
		_stats = AddLine(lines, 13, new Color(0.88f, 0.93f, 1f));
		_note = AddLine(lines, 13, UiStyle.Quiet);

		// There is no room for it, but the popup has it
		_text = AddLine(lines, 13, UiStyle.Quiet);
	}

	private void Build(Texture2D picture, Color? frame)
	{
		ClipContents = true;

		var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		margin.SetAnchorsPreset(LayoutPreset.FullRect);

		int edge = _isTile ? 6 : _isCompact ? 4 : 8;

		foreach (string side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", edge);

		// The lines and edges of the PC looks need some room
		if (!UiLook.IsPlain)
		{
			margin.AddThemeConstantOverride("margin_left", edge + 6);
			margin.AddThemeConstantOverride("margin_right", edge + 7);
		}

		AddChild(margin);
		_content = margin;

		if (_isTile)
		{
			BuildTile(margin, picture, frame);
			return;
		}

		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 10);
		margin.AddChild(row);

		row.AddChild(UiStyle.CreatePicture(picture, _isCompact ? SmallSlotSize : SlotSize, frame));

		var lines = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};
		lines.AddThemeConstantOverride("separation", UiLook.IsPlain ? 0 : -1);
		row.AddChild(lines);

		var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		lines.AddChild(top);

		int size = _isCompact ? 12 : 13;

		_title = AddLine(top, _isCompact ? 15 : 16, Colors.White);
		_title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_price = AddLine(top, 16, UiStyle.Credits);
		KeepWhole(_price);

		var second = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		lines.AddChild(second);

		_category = AddLine(second, 12, UiStyle.Quiet);
		_category.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_place = AddLine(second, 12, UiStyle.Quiet);
		KeepWhole(_place);
		_stats = AddLine(lines, size, new Color(0.88f, 0.93f, 1f));
		_text = AddLine(lines, size, UiStyle.Quiet);
		_note = AddLine(lines, size, UiStyle.Quiet);
	}

	private static Label AddLine(Container parent, int fontSize, Color color)
	{
		var label = new Label
		{
			Visible = false,
			ClipText = true,
			TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
			MouseFilter = MouseFilterEnum.Ignore
		};

		label.AddThemeFontSizeOverride("font_size", fontSize);
		UiStyle.SetTextColor(label, color);
		parent.AddChild(label);

		// The title is always there
		label.Visible = parent is HBoxContainer;
		return label;
	}

	// Other labels in the same row get shorter instead
	private static void KeepWhole(Label label)
	{
		label.ClipText = false;
		label.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
	}

	private static void SetLine(Label label, string text)
	{
		label.Text = text;
		label.Visible = !string.IsNullOrEmpty(text);
	}

	public void SetCategory(string text, Color color)
	{
		SetLine(_category, text);
		UiStyle.SetTextColor(_category, color);
	}

	public void SetText(string stats, string text)
	{
		SetLine(_stats, stats);
		SetLine(_text, _isTile ? "" : text);
	}

	// Where it would go
	public void SetPlace(string text)
	{
		SetLine(_place, text);
	}

	// How it compares, or why it can't be taken
	public void SetNote(string text, Color color)
	{
		SetLine(_note, text);

		// How it compares is more important than what everybody can read in the popup
		if (_isCompact && text != "")
			_text.Visible = false;

		if (_isTile && text != "")
			_stats.Visible = false;

		UiStyle.SetTextColor(_note, color);
	}

	public void SetPrice(int price)
	{
		_price.Text = price.ToString();
	}

	// Grays out the picture and the text as well, not only the button
	public void SetAvailable(bool isAvailable)
	{
		Disabled = !isAvailable;
		SetBright(isAvailable);
	}

	// Only how it looks, so it can still be clicked to read about it
	public void SetBright(bool isBright)
	{
		_content.Modulate = isBright ? Colors.White : new Color(1f, 1f, 1f, 0.55f);
	}
}
