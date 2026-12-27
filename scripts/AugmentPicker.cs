using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The choices about augments: which weapon gets a new one, and which one from the storage goes
// into a slot.
public static class AugmentPicker
{
	private static readonly Vector2 CardSize = new(316f, 112f);
	private const int Columns = 3;
	private const int PageSize = 9;

	private const float TextWidth = 340f;
	private static readonly Color OtherColor = new(1f, 1f, 1f, 0.35f);

	private static string GetWeaponName(RunState.PlayerState player, int mountId) =>
		GameData.GetItem(player.Equipped[mountId]).ItemName;

	// =========================
	// A NEW ONE
	// =========================

	// Pick gets what RunState.ToMount says, or RunState.ToStorage, and plays its own sound. Price
	// is only for markets.
	public static void OpenPlace(
		Node parent,
		RunState.PlayerState player,
		Color playerColor,
		Augment augment,
		Action<int> pick,
		int price = 0)
	{
		// Nothing to ask without any weapon
		if (!player.HasShip && price == 0)
		{
			pick(RunState.ToStorage);
			return;
		}

		int[] free = RunState.FindAugmentMounts(player, augment)
			.Where(mountId => RunState.CountFreeSlots(player, mountId) > 0)
			.ToArray();
		bool canPay = player.Credits >= price;
		bool hasRoom = RunState.HasStorageRoom(player);
		Popup popup = null;

		void Choose(int choice)
		{
			popup.QueueFree();

			if (price > 0)
				Sounds.Play(Sound.Buy);

			pick(choice);
		}

		var content = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		var texts = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };

		content.AddThemeConstantOverride("separation", 24);
		texts.AddThemeConstantOverride("separation", 8);

		// What it doesn't fit is only there to see
		content.AddChild(MountPicker.CreateShip(player, playerColor, null, (mountId, slot) =>
		{
			slot.ShowAugments(RunState.GetAugments(player, mountId).Count, RunState.CountSlots(player, mountId));
			slot.Pressed += () => Choose(RunState.ToMount(mountId));
			slot.Disabled = !canPay || !free.Contains(mountId);

			if (!free.Contains(mountId))
				slot.Modulate = OtherColor;
		}));
		content.AddChild(texts);

		texts.AddChild(new AugmentPicture(augment, 72f));
		AddText(texts, AugmentTexts.GetName(augment), 20, Rarities.GetColor(Augments.Get(augment).Rarity));
		AddText(texts, AugmentTexts.Describe(augment), 15, Colors.White);

		if (Augments.GetUpgrade(augment) is not Upgrade.None and var upgrade)
			texts.AddChild(new UpgradePicture(upgrade) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });

		AddText(texts, AugmentTexts.GetTarget(augment), 14, UiStyle.Quiet);

		if (Augments.CountCopies(augment) > 1)
			AddText(texts, "You get two. The other one goes on another weapon with room, or into your storage", 14, Colors.White);

		AddText(
			texts,
			free.Length > 0
				? FightInput.Adapt("Click the weapon that should get it")
				: "No weapon has a free slot for it. You can swap augments later",
			15,
			free.Length > 0 ? UiStyle.Good : UiStyle.Bad
		);

		if (!hasRoom)
			AddText(texts, "Your storage for augments is full. You can make room on the page of your ship", 14, UiStyle.Bad);

		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
		var store = new Button { Text = "Put in storage", CustomMinimumSize = new Vector2(180f, 36f), Disabled = !canPay || !hasRoom };
		Button back = CreateBack();

		buttons.AddThemeConstantOverride("separation", 10);

		if (price > 0)
		{
			Label cost = Popup.CreateLabel(
				canPay ? Words.T($"It costs {price} credits") : Words.T($"You need {price - player.Credits} more credits"),
				15,
				canPay ? UiStyle.Credits : UiStyle.Bad
			);

			cost.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			buttons.AddChild(cost);
		}

		store.Pressed += () => Choose(RunState.ToStorage);
		back.Pressed += () => popup.Close();
		buttons.AddChild(store);
		buttons.AddChild(back);
		popup = Popup.Open(parent, "Which weapon gets it?", content, buttons);
	}

	private static void AddText(VBoxContainer list, string text, int size, Color color)
	{
		Label label = Popup.CreateLabel(text, size, color);

		label.CustomMinimumSize = new Vector2(TextWidth, 0f);
		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		list.AddChild(label);
	}

	private static Button CreateBack() => new() { Text = "Back", CustomMinimumSize = new Vector2(140f, 36f) };

	// =========================
	// FROM THE STORAGE
	// =========================

	// What can go into one slot of a weapon. Now is what is in there, none for an empty one.
	public static void OpenSlot(Node parent, RunManager run, RunState.PlayerState player, int mountId, Augment now)
	{
		Augment[] options = player.StoredAugments
			.Distinct()
			.Where(augment => RunState.FindAugmentMounts(player, augment).Contains(mountId))
			.ToArray();
		var content = new VBoxContainer();
		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
		Button back = CreateBack();
		Popup popup = null;

		content.AddThemeConstantOverride("separation", 12);
		buttons.AddThemeConstantOverride("separation", 10);

		if (now != Augment.None)
		{
			var take = new Button
			{
				Text = "Take it out",
				CustomMinimumSize = new Vector2(180f, 36f),
				Disabled = !RunState.HasStorageRoom(player)
			};

			take.Pressed += () =>
			{
				popup.QueueFree();
				Sounds.Play(Sound.Equip);
				run.MoveAugment(now, mountId, RunState.AugmentStorage);
			};
			buttons.AddChild(take);
			content.AddChild(CreateHint(
				Words.T($"In this slot: {AugmentTexts.GetName(now)}. {AugmentTexts.Describe(now)}"),
				Colors.White
			));
		}

		if (options.Length == 0)
			content.AddChild(CreateHint("Nothing else in your storage fits. You find augments after fights, at repair stations and in markets", UiStyle.Quiet));
		else
			AddCards(content, buttons, player, options, augment =>
			{
				popup.QueueFree();
				Sounds.Play(Sound.Equip);
				run.MoveAugment(augment, RunState.AugmentStorage, mountId, now);
			});

		back.Pressed += () => popup.Close();
		buttons.AddChild(back);
		popup = Popup.Open(parent, Words.T($"Augments for: {GetWeaponName(player, mountId)}"), content, buttons);
	}

	private static Label CreateHint(string text, Color color)
	{
		Label label = Popup.CreateLabel(text, 15, color);

		label.CustomMinimumSize = new Vector2(CardSize.X * 2f, 0f);
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.HorizontalAlignment = HorizontalAlignment.Center;
		return label;
	}

	// With a button for the next page when there are more than fit
	private static void AddCards(
		VBoxContainer content,
		HBoxContainer buttons,
		RunState.PlayerState player,
		Augment[] augments,
		Action<Augment> pick)
	{
		var grid = new GridContainer
		{
			Columns = Mathf.Clamp(augments.Length, 1, Columns),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
		};
		int pages = Mathf.CeilToInt(augments.Length / (float)PageSize);
		int page = 0;
		var next = new Button { CustomMinimumSize = new Vector2(120f, 36f), Visible = pages > 1 };

		void Show()
		{
			foreach (Node child in grid.GetChildren())
			{
				grid.RemoveChild(child);
				child.QueueFree();
			}

			next.Text = Words.T($"Page {page + 1}/{pages}");

			foreach (Augment augment in augments.Skip(page * PageSize).Take(PageSize))
			{
				ItemCard card = ItemCard.ForAugment(CardSize, player, augment);
				int count = player.StoredAugments.Count(other => other == augment);

				if (count > 1)
					card.SetPlace($"×{count}");

				card.Pressed += () => pick(augment);
				grid.AddChild(card);
			}
		}

		next.Pressed += () =>
		{
			page = (page + 1) % pages;
			Show();
		};
		content.AddChild(grid);
		buttons.AddChild(next);
		Show();
	}
}
