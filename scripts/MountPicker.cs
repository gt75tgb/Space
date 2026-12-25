using System;
using System.Linq;
using Godot;

// Where a new item goes: on one of the mounts that it fits, or into the storage. Weapons
// show the ship, because there the place matters.
public static class MountPicker
{
	private static readonly Vector2 ShipRoom = new(300f, 430f);
	private const float TextWidth = 300f;

	// The same sizes as in the loadout
	private const float SmallSlot = 40f;
	private const float HangarSlot = 36f;
	private const float BigSlot = 60f;

	// Not when there is only one place for it, and nothing in it
	public static bool IsNeeded(RunState.PlayerState player, int itemId)
	{
		int[] mounts = RunState.GetFittingMounts(player, GameData.GetItem(itemId));

		return player.HasShip &&
			(mounts.Length > 1 || mounts.Any(player.Equipped.ContainsKey));
	}

	// Pick gets what RunState.ToMount says, or RunState.ToStorage. Without the button for the
	// storage it is for something that is already there.
	public static void Open(
		Node parent,
		RunState.PlayerState player,
		Color playerColor,
		int itemId,
		Action<int> pick,
		bool canStore = true)
	{
		ItemData item = GameData.GetItem(itemId);
		int[] mounts = RunState.GetFittingMounts(player, item);
		bool isOnHull = mounts.All(mountId => mountId < GameData.EngineMount);
		Popup popup = null;

		void Choose(int choice)
		{
			popup.QueueFree();
			pick(choice);
		}

		var content = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		var texts = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };

		content.AddThemeConstantOverride("separation", 24);
		texts.AddThemeConstantOverride("separation", 12);

		if (isOnHull)
			content.AddChild(CreateShip(player, playerColor, item.SlotType, Choose));

		content.AddChild(texts);

		PanelContainer picture = UiStyle.CreatePicture(item.Icon, 92f, UiStyle.GetFrame(item));

		picture.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		texts.AddChild(picture);
		AddText(texts, GameData.GetItemName(itemId), 19, Rarities.GetColor(item.Rarity));
		AddText(texts, FightInput.Adapt("Click the place where it should go"), 15, Colors.White);

		if (!isOnHull)
			texts.AddChild(CreateRow(player, mounts, Choose));

		// The parts that belong to the ship are just gone until they are needed again
		if (mounts.Any(mountId => player.Equipped.TryGetValue(mountId, out int old) && !RunState.IsBuiltIn(old)))
			AddText(texts, "What it replaces goes into your storage", 14, UiStyle.Quiet);

		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
		var store = new Button { Text = "Put in storage", CustomMinimumSize = new Vector2(180f, 36f) };
		var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(140f, 36f) };

		buttons.AddThemeConstantOverride("separation", 10);
		store.Pressed += () => Choose(RunState.ToStorage);
		back.Pressed += () => popup.Close();
		store.Visible = canStore;
		buttons.AddChild(store);
		buttons.AddChild(back);
		popup = Popup.Open(parent, "Where does it go?", content, buttons);
	}

	private static Control CreateShip(
		RunState.PlayerState player,
		Color playerColor,
		SlotType type,
		Action<int> choose)
	{
		var room = new Control { CustomMinimumSize = ShipRoom };
		Sprite2D ship = ShipLayout.CreatePicture(player, GameData.GetShip(player.ShipId), playerColor, ShipRoom, type);
		var mounts = RunState.GetMounts(player);
		float size = type switch
		{
			SlotType.Small => SmallSlot,
			SlotType.Hangar => HangarSlot,
			_ => BigSlot
		};

		room.AddChild(ship);

		foreach (Node node in ship.FindChildren("*", "Node2D", true, false))
		{
			if (node is not GunMountScript mount ||
				!mounts.TryGetValue(mount.MountId, out SlotType mountType) ||
				mountType != type)
			{
				continue;
			}

			ItemSlot slot = CreateSlot(player, mount.MountId, type, size, choose);

			// Beside the ship and not on it, so that they are never smaller
			slot.Position = ship.Position + mount.Position * ship.Scale - Vector2.One * size / 2f;
			room.AddChild(slot);
		}

		return room;
	}

	private static HBoxContainer CreateRow(RunState.PlayerState player, int[] mounts, Action<int> choose)
	{
		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		var types = RunState.GetMounts(player);

		row.AddThemeConstantOverride("separation", 8);

		foreach (int mountId in mounts)
			row.AddChild(CreateSlot(player, mountId, types[mountId], BigSlot, choose));

		return row;
	}

	private static ItemSlot CreateSlot(
		RunState.PlayerState player,
		int mountId,
		SlotType type,
		float size,
		Action<int> choose)
	{
		int? itemId = player.Equipped.TryGetValue(mountId, out int id) ? id : null;
		var slot = new ItemSlot(size) { Size = Vector2.One * size };

		slot.ShowItem(itemId, type == SlotType.Utility
			? (mountId - GameData.UtilityMount + 1).ToString()
			: UiStyle.GetShortName(type));
		slot.ShowAmmo(itemId);
		slot.Pressed += () => choose(RunState.ToMount(mountId));
		return slot;
	}

	private static void AddText(VBoxContainer list, string text, int size, Color color)
	{
		Label label = Popup.CreateLabel(text, size, color);

		label.CustomMinimumSize = new Vector2(TextWidth, 0f);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		list.AddChild(label);
	}
}
