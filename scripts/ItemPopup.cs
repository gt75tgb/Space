using System.Collections.Generic;
using System.Linq;
using Godot;

// Explains an item or a ship: a big picture, every number that matters and what it means,
// and buttons for what can be done with it. Closes with Esc, a click next to it
// or after one of its buttons.
public partial class ItemPopup : CanvasLayer
{
	private const float Width = 700f;
	private const float PictureSize = 132f;
	private const float NameWidth = 130f;
	private const float ValueWidth = 170f;
	private const float ButtonHeight = 40f;

	// The slots of a weapon for augments
	private const float SlotHeight = 40f;
	private const float SignSize = 32f;
	private const float SlotTextWidth = 486f;

	// So that a large weapon with all of its slots still fits
	private const float SmallPictureSize = 96f;

	private readonly VBoxContainer _rows = new();

	private static readonly Color DimColor = new(0f, 0f, 0.02f, 0.65f);

	// Parent is the screen, so that the popup is gone when that is. Ship is the
	// one the item is for.
	public static ItemPopup Open(
		Node parent,
		int itemId,
		ShipData ship,
		params PopupAction[] actions)
	{
		return Open(parent, CreateHeader(itemId, PictureSize), GameData.GetItem(itemId).GetDetails(itemId, ship), actions);
	}

	private static HBoxContainer CreateHeader(int itemId, float pictureSize)
	{
		ItemData item = GameData.GetItem(itemId);

		return CreateHeader(
			item.Icon,
			GameData.GetItemName(itemId),
			Words.T($"{item.Rarity}  ·  {item.Category}"),
			item.CategoryColor,
			FightInput.Adapt(item.Description),
			Rarities.GetColor(item.Rarity),
			UiStyle.GetFrame(item),
			pictureSize
		);
	}

	// =========================
	// A WEAPON ON THE SHIP
	// =========================

	private RunManager _run;
	private int _mountId;
	private PopupAction[] _actions;

	// What it was last built from
	private string _shown;

	// The same for something on the own ship. Weapons also have their slots for augments, where
	// a click changes what is in there.
	public static ItemPopup OpenMounted(Node parent, RunManager run, int mountId, params PopupAction[] actions)
	{
		RunState.PlayerState player = run.State.Players[parent.Multiplayer.GetUniqueId()];
		int itemId = player.Equipped[mountId];

		if (GameData.GetItem(itemId) is not WeaponData)
			return Open(parent, itemId, GameData.GetShip(player.ShipId), actions);

		var popup = new ItemPopup { Layer = Popup.GetLayer(parent), _run = run, _mountId = mountId, _actions = actions };

		popup.BuildPanel();
		popup.Fill(player);
		parent.AddChild(popup);
		run.RunChanged += popup.OnRunChanged;
		Sounds.Play(Sound.PopupOpen);
		return popup;
	}

	public override void _ExitTree()
	{
		if (_run != null)
			_run.RunChanged -= OnRunChanged;
	}

	private static string Describe(RunState.PlayerState player, int mountId) =>
		$"{player.Equipped.GetValueOrDefault(mountId, -1)}|{string.Join(",", RunState.GetAugments(player, mountId))}|{string.Join(",", player.StoredAugments)}|{Words.Language}";

	private void OnRunChanged()
	{
		if (!IsInsideTree() ||
			IsQueuedForDeletion() ||
			!_run.State.Players.TryGetValue(Multiplayer.GetUniqueId(), out RunState.PlayerState player) ||
			Describe(player, _mountId) == _shown)
		{
			return;
		}

		// One of its buttons has moved the weapon away
		if (!player.Equipped.ContainsKey(_mountId))
		{
			QueueFree();
			return;
		}

		foreach (Node child in _rows.GetChildren())
		{
			_rows.RemoveChild(child);
			child.QueueFree();
		}

		Fill(player);
	}

	private void Fill(RunState.PlayerState player)
	{
		int itemId = player.Equipped[_mountId];
		int slots = RunState.CountSlots(player, _mountId);
		var augments = RunState.GetAugments(player, _mountId);

		_shown = Describe(player, _mountId);
		_rows.AddThemeConstantOverride("separation", 4);
		_rows.AddChild(CreateHeader(itemId, SmallPictureSize));
		_rows.AddChild(new HSeparator());

		foreach (ItemStat stat in GameData.GetItem(itemId).GetDetails(itemId, GameData.GetShip(player.ShipId)))
			_rows.AddChild(CreateRow(stat));

		_rows.AddChild(new HSeparator());
		_rows.AddChild(CreateLabel(Words.T($"Augments: {augments.Count} of {slots}"), 15, Colors.White));

		for (int i = 0; i < slots; i++)
			_rows.AddChild(CreateSlot(player, i < augments.Count ? augments[i] : Augment.None));

		_rows.AddChild(CreateButtons(_actions));
	}

	private Button CreateSlot(RunState.PlayerState player, Augment augment)
	{
		int waiting = player.StoredAugments.Distinct().Count(other => RunState.FindAugmentMounts(player, other).Contains(_mountId));
		bool isEmpty = augment == Augment.None;
		var slot = new Button
		{
			CustomMinimumSize = new Vector2(0f, SlotHeight),
			ThemeTypeVariation = "CardButton",
			FocusMode = Control.FocusModeEnum.None,
			TooltipText = isEmpty ? "" : AugmentTexts.GetTip(augment)
		};
		var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		Label name = CreateLabel(
			isEmpty ? "Empty slot" : AugmentTexts.GetName(augment),
			15,
			isEmpty ? UiStyle.Quiet : Rarities.GetColor(Augments.Get(augment).Rarity)
		);
		Label text = CreateLabel(
			!isEmpty
				? AugmentTexts.Describe(augment)
				: waiting > 0
				? Words.T($"In your storage that fit: {waiting}")
				: "Nothing in your storage fits",
			13,
			isEmpty && waiting > 0 ? UiStyle.Good : isEmpty ? UiStyle.Quiet : Colors.White
		);

		row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.KeepSize, 3);
		row.OffsetLeft = 10f;
		row.OffsetRight = -10f;
		row.AddThemeConstantOverride("separation", 10);
		row.AddChild(new AugmentPicture(augment, SignSize));
		row.AddChild(name);
		row.AddChild(text);

		name.CustomMinimumSize = new Vector2(NameWidth, 0f);
		name.ClipText = true;
		text.CustomMinimumSize = new Vector2(SlotTextWidth, 0f);
		text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		text.MaxLinesVisible = 2;
		text.AddThemeConstantOverride("line_spacing", -3);

		foreach (Label label in new[] { name, text })
		{
			label.VerticalAlignment = VerticalAlignment.Center;
			label.MouseFilter = Control.MouseFilterEnum.Ignore;
		}

		slot.AddChild(row);
		slot.Pressed += () => AugmentPicker.OpenSlot(this, _run, player, _mountId, augment);
		return slot;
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
		var popup = new ItemPopup { Layer = Popup.GetLayer(parent) };

		popup.Build(header, details, actions);
		parent.AddChild(popup);
		Sounds.Play(Sound.PopupOpen);
		return popup;
	}

	private void Build(Control header, IEnumerable<ItemStat> details, PopupAction[] actions)
	{
		BuildPanel();
		_rows.AddChild(header);
		_rows.AddChild(new HSeparator());

		foreach (ItemStat stat in details)
			_rows.AddChild(CreateRow(stat));

		// The lines belong together, so they are closer to each other
		_rows.AddThemeConstantOverride("separation", 4);
		_rows.AddChild(new HSeparator());
		_rows.AddChild(CreateButtons(actions));
	}

	private void BuildPanel()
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

		var center = new PopupRoom();
		AddChild(center);

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0f) };
		var margin = new MarginContainer();

		foreach (string side in new[] { "left", "right", "top", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 12);

		center.AddChild(panel);
		panel.ThemeTypeVariation = "PopupBox";
		panel.AddChild(margin);
		margin.AddChild(_rows);
	}

	private static HBoxContainer CreateHeader(
		Texture2D picture,
		string name,
		string category,
		Color categoryColor,
		string description,
		Color nameColor,
		Color? frame = null,
		float pictureSize = PictureSize)
	{
		var header = new HBoxContainer();
		var texts = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };

		header.AddThemeConstantOverride("separation", 18);
		texts.AddThemeConstantOverride("separation", 4);
		header.AddChild(UiStyle.CreatePicture(picture, pictureSize, frame));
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
			row.Modulate = UiLook.Waiting(0.6f);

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
		UiStyle.SetTextColor(label, color);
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
