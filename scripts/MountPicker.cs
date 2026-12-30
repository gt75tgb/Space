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

	// For something that is on the ship and goes to another mount
	public static void OpenMove(Node parent, RunState.PlayerState player, Color playerColor, int itemId, Action<int> pick) =>
		Open(parent, player, playerColor, itemId, pick, false, true);

	// Pick gets what RunState.ToMount says, or RunState.ToStorage. Without the button for the
	// storage it is for something that is already there.
	public static void Open(
		Node parent,
		RunState.PlayerState player,
		Color playerColor,
		int itemId,
		Action<int> pick,
		bool canStore = true,
		bool isMove = false)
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
		{
			content.AddChild(CreateShip(player, playerColor, item.SlotType, (mountId, slot) =>
				slot.Pressed += () => Choose(RunState.ToMount(mountId))));
		}

		content.AddChild(texts);

		PanelContainer picture = UiStyle.CreatePicture(item.Icon, 92f, UiStyle.GetFrame(item));

		picture.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		texts.AddChild(picture);
		AddText(texts, GameData.GetItemName(itemId), 19, Rarities.GetColor(item.Rarity));
		AddText(texts, FightInput.Adapt("Click the place where it should go"), 15, Colors.White);

		if (!isOnHull)
			texts.AddChild(CreateRow(player, mounts, Choose));

		// The parts that belong to the ship are just gone until they are needed again
		if (isMove)
			AddText(texts, "What is already there takes its place", 14, UiStyle.Quiet);
		else if (mounts.Any(mountId => player.Equipped.TryGetValue(mountId, out int old) && !RunState.IsBuiltIn(old)))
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

	// The ship with a square on every mount of that type. With null it is every mount that has
	// a weapon. Prepare gets each of them with its mount.
	public static Control CreateShip(
		RunState.PlayerState player,
		Color playerColor,
		SlotType? type,
		Action<int, ItemSlot> prepare)
	{
		var room = new Control { CustomMinimumSize = ShipRoom };
		Sprite2D ship = ShipLayout.CreatePicture(player, GameData.GetShip(player.ShipId), playerColor, ShipRoom, other => type == null || other == type);
		var mounts = RunState.GetMounts(player);

		room.AddChild(ship);

		foreach (Node node in ship.FindChildren("*", "Node2D", true, false))
		{
			if (node is not GunMountScript mount ||
				!mounts.TryGetValue(mount.MountId, out SlotType mountType) ||
				(type == null ? !player.Equipped.ContainsKey(mount.MountId) : mountType != type))
			{
				continue;
			}

			float size = mountType switch
			{
				SlotType.Small => SmallSlot,
				SlotType.Hangar => HangarSlot,
				_ => BigSlot
			};
			ItemSlot slot = CreateSlot(player, mount.MountId, mountType, size);

			prepare(mount.MountId, slot);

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
		{
			ItemSlot slot = CreateSlot(player, mountId, types[mountId], BigSlot);

			slot.Pressed += () => choose(RunState.ToMount(mountId));
			row.AddChild(slot);
		}

		return row;
	}

	private static ItemSlot CreateSlot(
		RunState.PlayerState player,
		int mountId,
		SlotType type,
		float size)
	{
		int? itemId = player.Equipped.TryGetValue(mountId, out int id) ? id : null;
		var slot = new ItemSlot(size) { Size = Vector2.One * size };

		slot.ShowItem(itemId, type == SlotType.Utility
			? (mountId - GameData.UtilityMount + 1).ToString()
			: UiStyle.GetShortName(type));
		slot.ShowAmmo(itemId);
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
