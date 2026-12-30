using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Everything that this player has: what is on the ship, the storage and a picture of the
// ship. The same in markets, on the reward screen and on the ShipPage. Everything can be moved
// everywhere, by dragging (GearSlot) or with the buttons of its popup, but only markets sell.
public partial class GearPanel : Control
{
	public static readonly Vector2 PanelSize = new(440f, 570f);

	// On a phone the ship is beside the rest
	public static readonly Vector2 WideSize = new(910f, 332f);
	private static readonly Rect2 WideLayout = new(470f, 0f, 440f, 252f);
	private const float WideComingUpTop = 262f;

	private const float SlotSize = 60f;

	// Smaller when there are more than nine of them in the row
	private const float GunSlotSize = 44f;

	// With more than this many the small ones get a row of their own, and all of them are a
	// bit smaller, so that both fit above the storage
	private const int MostInRow = 11;
	private const float TwoRowsSize = 38f;
	private const float TwoRowsOtherSize = 48f;
	private const float GunRowGap = 5f;
	private const float OtherRowGap = 8f;
	private const float StorageSlotSize = 56f;
	private const float AugmentButtonWidth = 170f;
	private static readonly Vector2 StoragePlace = new(0f, 204f);
	private static readonly Vector2 StorageRoom = new(440f, 120f);

	// Two rows. More than that is on the next page.
	private const int StoragePage = 14;

	// Where something is: the mount ID of something on the ship, or the place of
	// something in the storage
	public readonly record struct Selection(bool IsStored, int Index);

	private readonly Action<Selection> _open;
	private readonly bool _showsComingUp;
	private readonly bool _isWide;

	private Label _title;
	private HBoxContainer _shipRow;
	private HBoxContainer _smallRow;
	private HBoxContainer _otherRow;
	private Label _storageTitle;
	private Button _pageButton;
	private Button _augmentButton;
	private GridContainer _storageGrid;
	private ComingUp _comingUp;
	private ShipLayout _layout;

	private RunState.PlayerState _player;
	private Color _color;
	private int _depth;
	private FactionLevels _unlocks;
	private int _page;

	// What the button for the stored augments does, null for a page of its own
	public Action OpensAugments { get; init; }

	// Open is what a click on something does, null for OpenGear. A phone always has the wide one.
	public GearPanel(Action<Selection> open, bool showsComingUp, bool isWide = false)
	{
		_isWide = isWide || FightInput.IsTouch;
		_open = open;
		_showsComingUp = showsComingUp;
		Size = CustomMinimumSize = _isWide ? WideSize : PanelSize;
		MouseFilter = MouseFilterEnum.Ignore;
		Build();
	}

	// Godot creates one of these without arguments when it loads the script
	public GearPanel()
	{
	}

	private void Build()
	{
		_title = AddLabel(new Vector2(0f, 4f), PanelSize.X);
		_shipRow = AddRow(new Vector2(0f, 40f), 44f, GunRowGap);
		_smallRow = AddRow(new Vector2(0f, 76f), TwoRowsSize, GunRowGap);
		_otherRow = AddRow(new Vector2(0f, 100f), 60f, OtherRowGap);
		_storageTitle = AddLabel(new Vector2(0f, 174f), 352f);

		_pageButton = new Button
		{
			Position = new Vector2(352f, 172f),
			Size = new Vector2(88f, 28f),
			FocusMode = FocusModeEnum.None
		};
		_pageButton.AddThemeFontSizeOverride("font_size", 13);
		_pageButton.Pressed += NextPage;
		AddChild(_pageButton);

		_augmentButton = new Button
		{
			Position = new Vector2(PanelSize.X - AugmentButtonWidth, 2f),
			Size = new Vector2(AugmentButtonWidth, 28f),
			FocusMode = FocusModeEnum.None
		};
		_augmentButton.AddThemeFontSizeOverride("font_size", 13);
		_augmentButton.Pressed += () =>
		{
			if (OpensAugments != null)
				OpensAugments();
			else
				ShipPage.Open(this, GetNode<RunManager>("/root/RunManager"));
		};
		AddChild(_augmentButton);

		AddChild(new GearStorage { Position = StoragePlace, Size = StorageRoom });

		_storageGrid = new GridContainer
		{
			Position = StoragePlace,
			Size = StorageRoom,
			MouseFilter = MouseFilterEnum.Ignore,
			Columns = 7
		};
		_storageGrid.AddThemeConstantOverride("h_separation", 8);
		_storageGrid.AddThemeConstantOverride("v_separation", 8);
		AddChild(_storageGrid);

		float layoutTop = 340f;

		if (_showsComingUp)
		{
			_comingUp = new ComingUp
			{
				Position = new Vector2(0f, 334f),
				Size = new Vector2(PanelSize.X, 66f),
				MouseFilter = MouseFilterEnum.Ignore
			};
			AddChild(_comingUp);
			layoutTop = 408f;
		}

		_layout = new ShipLayout
		{
			Position = new Vector2(0f, layoutTop),
			Size = new Vector2(PanelSize.X, PanelSize.Y - layoutTop),
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_layout);

		if (!_isWide)
			return;

		_layout.Position = WideLayout.Position;
		_layout.Size = WideLayout.Size;

		if (_comingUp != null)
			_comingUp.Position = new Vector2(WideLayout.Position.X, WideComingUpTop);
	}

	private Label AddLabel(Vector2 place, float width)
	{
		var label = new Label { Position = place, Size = new Vector2(width, 24f) };

		UiStyle.SetTextColor(label, UiStyle.Quiet);
		AddChild(label);
		return label;
	}

	private HBoxContainer AddRow(Vector2 place, float height, float gap)
	{
		var row = new HBoxContainer
		{
			Position = place,
			Size = new Vector2(PanelSize.X, height),
			MouseFilter = MouseFilterEnum.Ignore
		};

		row.AddThemeConstantOverride("separation", (int)gap);
		AddChild(row);
		return row;
	}

	public void ShowPlayer(
		RunState.PlayerState player,
		Color playerColor,
		int depth,
		FactionLevels unlocks)
	{
		_player = player;
		_color = playerColor;
		_depth = depth;
		_unlocks = unlocks;
		ShipData ship = GameData.GetShip(player.ShipId);

		// Without a ship all of this waits for the next one
		_title.Text = player.HasShip ? Words.T($"On your {ship.ShipName}") : "Your ship was destroyed";
		_layout.ShowShip(player, playerColor);
		_comingUp?.ShowAfter(depth, RunState.GetMounts(player).Values, ship, unlocks);

		foreach (Container list in new Container[] { _shipRow, _smallRow, _otherRow, _storageGrid })
			Clear(list);

		var mounts = RunState.GetMounts(player);
		int guns = mounts.Keys.Count(mountId => mountId < GameData.EngineMount);
		int others = mounts.Count - guns;
		float gunSize = Mathf.Min(GunSlotSize, Mathf.Floor((PanelSize.X + GunRowGap) / guns - GunRowGap));
		float otherSize = Mathf.Min(SlotSize, Mathf.Floor((PanelSize.X + OtherRowGap) / others - OtherRowGap));

		bool hasTwoRows = guns > MostInRow;

		if (hasTwoRows)
		{
			gunSize = TwoRowsSize;
			otherSize = Mathf.Min(otherSize, TwoRowsOtherSize);
		}

		SetTop(_shipRow, hasTwoRows ? 32f : 40f, hasTwoRows ? TwoRowsSize : GunSlotSize);
		SetTop(_otherRow, hasTwoRows ? 121f : 100f, hasTwoRows ? TwoRowsOtherSize : SlotSize);

		foreach (var mount in mounts)
		{
			bool isGun = mount.Key < GameData.EngineMount;

			AddSlot(
				!isGun ? _otherRow : hasTwoRows && mount.Value == SlotType.Small ? _smallRow : _shipRow,
				isGun ? gunSize : otherSize,
				new Selection(false, mount.Key),
				mount.Value == SlotType.Utility
					? (mount.Key - GameData.UtilityMount + 1).ToString()
					: UiStyle.GetShortName(mount.Value)
			);
		}

		int pages = Mathf.Max(Mathf.CeilToInt(player.Storage.Count / (float)StoragePage), 1);
		_page = Mathf.Min(_page, pages - 1);

		_pageButton.Visible = pages > 1;
		_pageButton.Text = Words.T($"Page {_page + 1}/{pages}");
		_storageTitle.Text = player.Storage.Count == 0
			? "Your storage is empty"
			: Words.T($"In your storage: {player.Storage.Count}");

		_augmentButton.Visible = player.StoredAugments.Count > 0;
		_augmentButton.Text = Words.T($"Stored augments: {player.StoredAugments.Count}");

		int first = _page * StoragePage;

		for (int i = first; i < Mathf.Min(first + StoragePage, player.Storage.Count); i++)
			AddSlot(_storageGrid, StorageSlotSize, new Selection(true, i), "");
	}

	private static void SetTop(Control row, float top, float height)
	{
		row.Position = new Vector2(0f, top);
		row.Size = new Vector2(PanelSize.X, height);
	}

	private static void Clear(Container list)
	{
		// Removed right away, so that there is never room for both
		foreach (Node child in list.GetChildren())
		{
			list.RemoveChild(child);
			child.QueueFree();
		}
	}

	private void AddSlot(Container list, float size, Selection place, string emptyText)
	{
		int? itemId = GetItem(_player, place);
		var slot = new GearSlot(size, place.IsStored ? RunState.ItemStorage : place.Index, itemId) { Disabled = itemId == null };

		slot.ShowItem(itemId, emptyText);
		slot.ShowAmmo(itemId);

		if (!place.IsStored && RunState.CountSlots(_player, place.Index) is > 0 and int slots)
			slot.ShowAugments(RunState.GetAugments(_player, place.Index).Count, slots);

		slot.Pressed += () => Open(place, itemId);
		list.AddChild(slot);
	}

	private void Open(Selection place, int? itemId)
	{
		if (_open != null)
			_open(place);
		else if (itemId != null)
			OpenGear(this, GetNode<RunManager>("/root/RunManager"), place);
	}

	// =========================
	// MOVING THINGS
	// =========================

	// About something of the own player, with buttons to move it
	public static void OpenGear(Node parent, RunManager run, Selection place)
	{
		if (!run.State.Players.TryGetValue(Seats.IdOf(parent), out RunState.PlayerState player) ||
			GetItem(player, place) is not int itemId)
		{
			return;
		}

		var actions = new List<PopupAction>();

		if (place.IsStored && player.HasShip)
		{
			actions.Add(RunState.GetFittingMounts(player, GameData.GetItem(itemId)).Length > 0
				? new PopupAction("Put on the ship", () => PutOnShip(parent, run, itemId), true, Sound.Equip)
				: new PopupAction("Doesn't fit your ship", null, false));
		}
		else if (!place.IsStored && !RunState.IsBuiltIn(itemId))
		{
			actions.Add(new PopupAction("Put in storage", () => run.StoreItem(place.Index), true, Sound.Equip));

			if (CreateMove(parent, run, player, place.Index) is { } move)
				actions.Add(move);
		}

		if (place.IsStored)
			ItemPopup.Open(parent, itemId, GameData.GetShip(player.ShipId), actions.ToArray());
		else
			ItemPopup.OpenMounted(parent, run, place.Index, actions.ToArray());
	}

	// To another mount, null when there is no other one that it fits on
	public static PopupAction? CreateMove(Node parent, RunManager run, RunState.PlayerState player, int mountId)
	{
		int itemId = player.Equipped[mountId];

		if (RunState.IsBuiltIn(itemId) || RunState.GetFittingMounts(player, GameData.GetItem(itemId)).Length < 2)
			return null;

		return new PopupAction("Move", () => MountPicker.OpenMove(
			parent,
			player,
			UiStyle.GetPlayerColor(run.State.Players.Keys, Seats.IdOf(parent)),
			itemId,
			choice =>
			{
				if (choice != RunState.ToMount(mountId))
					run.MoveItem(itemId, mountId, choice - 1);
			}
		), true, Sound.Equip);
	}

	private static void PutOnShip(Node parent, RunManager run, int itemId)
	{
		RunState.PlayerState player = run.State.Players[Seats.IdOf(parent)];

		if (!MountPicker.IsNeeded(player, itemId))
		{
			run.EquipStored(itemId);
			return;
		}

		MountPicker.Open(
			parent,
			player,
			UiStyle.GetPlayerColor(run.State.Players.Keys, Seats.IdOf(parent)),
			itemId,
			place => run.EquipStoredAt(itemId, place),
			false
		);
	}

	// Null when there is nothing in that place
	public static int? GetItem(RunState.PlayerState player, Selection place)
	{
		if (place.IsStored)
			return place.Index < player.Storage.Count ? player.Storage[place.Index] : null;

		return player.Equipped.TryGetValue(place.Index, out int itemId) ? itemId : null;
	}

	private void NextPage()
	{
		int pages = Mathf.CeilToInt(_player.Storage.Count / (float)StoragePage);

		_page = (_page + 1) % Mathf.Max(pages, 1);
		ShowPlayer(_player, _color, _depth, _unlocks);
	}

}
