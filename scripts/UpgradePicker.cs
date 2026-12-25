using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The choice between two upgrades for one item. The same page after fights, at
// stations, in markets and in events.
public static class UpgradePicker
{
	private static readonly Vector2 CardSize = new(354f, 232f);

	// What the player has, below the choice
	private const float GearSlot = 34f;
	private const int MostInRow = 20;
	private static readonly Color OtherColor = new(1f, 1f, 1f, 0.35f);

	// For a weapon or a utility item. Pick gets 0 or 1. Price is only for markets, 0 when
	// it costs nothing.
	public static void Open(
		Node parent,
		RunState.PlayerState player,
		int itemId,
		Action<int> pick,
		int price = 0)
	{
		ItemData item = GameData.GetItem(itemId);
		int bits = player.Upgrades.GetValueOrDefault(itemId);
		int level = WeaponUpgrades.CountLevels(bits);
		var (first, second) = RunState.GetOffer(player, itemId);

		var content = new VBoxContainer();
		var head = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		var cards = new HBoxContainer();
		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };

		content.AddThemeConstantOverride("separation", 12);
		head.AddThemeConstantOverride("separation", 12);
		cards.AddThemeConstantOverride("separation", 14);

		head.AddChild(UiStyle.CreatePicture(item.Icon, 56f, UiStyle.GetFrame(item)));
		head.AddChild(Popup.CreateLabel(
			Words.T($"{item.ItemName} +{level + 1}\n") + Describe(item, bits),
			16,
			Colors.White
		));
		content.AddChild(head);
		content.AddChild(cards);
		content.AddChild(CreateGear(player, item));

		Popup popup = null;

		foreach (var (place, choice) in new[] { (first, 0), (second, 1) })
		{
			Button card = CreateCard(item, place);

			card.Pressed += () =>
			{
				popup.QueueFree();
				Sounds.Play(price > 0 ? Sound.Buy : Sound.Reward);
				pick(choice);
			};
			cards.AddChild(card);
		}

		if (price > 0)
		{
			Label text = Popup.CreateLabel(Words.T($"Either one costs {price} credits"), 15, UiStyle.Credits);

			text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			buttons.AddChild(text);
		}

		var back = new Button { Text = "Back", CustomMinimumSize = new Vector2(140f, 36f) };

		back.Pressed += () => popup.Close();
		buttons.AddChild(back);
		popup = Popup.Open(parent, "Choose one. You can't change it later", content, buttons);
	}

	// Everything on the ship and in the storage, and which of it gets the upgrade
	private static Control CreateGear(RunState.PlayerState player, ItemData item)
	{
		var rows = new VBoxContainer();
		int[] equipped = player.Equipped.OrderBy(pair => pair.Key).Select(pair => pair.Value).ToArray();
		int onShip = equipped.Count(id => GameData.GetItem(id).ItemId == item.ItemId);
		int stored = player.Storage.Count(id => GameData.GetItem(id).ItemId == item.ItemId);

		rows.AddThemeConstantOverride("separation", 4);
		rows.AddChild(Popup.CreateLabel(DescribeCount(onShip, stored), 14, UiStyle.Good));
		rows.AddChild(CreateRow("Your ship", equipped, item));

		if (player.Storage.Count > 0)
			rows.AddChild(CreateRow("Storage", player.Storage, item));

		return rows;
	}

	private static string DescribeCount(int onShip, int stored)
	{
		string ship = onShip == 1 ? "1 on your ship" : Words.T($"{onShip} on your ship");
		return stored > 0 ? Words.T($"Gets better: {ship} and {stored} in your storage") : Words.T($"Gets better: {ship}");
	}

	private static HBoxContainer CreateRow(string title, IEnumerable<int> items, ItemData item)
	{
		var row = new HBoxContainer();
		Label name = Popup.CreateLabel(title, 13, UiStyle.Quiet);
		int[] all = items.ToArray();

		name.CustomMinimumSize = new Vector2(78f, 0f);
		name.VerticalAlignment = VerticalAlignment.Center;
		row.AddThemeConstantOverride("separation", 4);
		row.AddChild(name);

		foreach (int itemId in all.Take(MostInRow))
		{
			var slot = new ItemSlot(GearSlot) { FocusMode = Control.FocusModeEnum.None };

			slot.ShowItem(itemId, "");

			// What gets better is bright, the rest is only there to see
			if (GameData.GetItem(itemId).ItemId != item.ItemId)
				slot.Modulate = OtherColor;

			row.AddChild(slot);
		}

		if (all.Length > MostInRow)
			row.AddChild(Popup.CreateLabel($"+{all.Length - MostInRow}", 13, UiStyle.Quiet));

		return row;
	}

	private static string Describe(ItemData item, int bits)
	{
		return bits == 0
			? Words.T("All of these that you have get better, also later ones")
			: Words.T($"Has {ItemUpgrades.Describe(item, bits)}");
	}

	// What it does, or for utility items what number changes
	private static Control CreatePicture(ItemData item, int place)
	{
		if (item is WeaponData weapon)
			return new UpgradePicture(WeaponUpgrades.Get(weapon.FiringType, place).Upgrade);

		var row = new HBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center,
			CustomMinimumSize = UpgradePicture.PictureSize,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		string change = UtilityUpgrades.DescribeChange((UtilityData)item, (UtilityOption)(1 << place));
		Label text = Popup.CreateLabel(change == "" ? "Something new" : change, 18, change == "" ? UiStyle.Quiet : Colors.White);

		text.MouseFilter = Control.MouseFilterEnum.Ignore;
		row.AddThemeConstantOverride("separation", 16);
		row.AddChild(UiStyle.CreatePicture(item.Icon, 92f));
		row.AddChild(text);
		return row;
	}

	private static Button CreateCard(ItemData item, int place)
	{
		var (title, explanation) = ItemUpgrades.Get(item, place);
		var card = new Button { CustomMinimumSize = CardSize, ThemeTypeVariation = "CardButton" };
		var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		Control picture = CreatePicture(item, place);
		Label name = Popup.CreateLabel(title, 19, UiStyle.Good);
		Label text = Popup.CreateLabel(explanation, 15, Colors.White);

		rows.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.KeepSize, 12);
		rows.AddThemeConstantOverride("separation", 6);
		picture.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;

		foreach (Label label in new[] { name, text })
		{
			label.HorizontalAlignment = HorizontalAlignment.Center;
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			label.MouseFilter = Control.MouseFilterEnum.Ignore;
		}

		card.AddChild(rows);
		rows.AddChild(picture);
		rows.AddChild(name);
		rows.AddChild(text);
		return card;
	}
}
