using System.Linq;
using Godot;

// A button with everything that is in a package, see PackageScreen.
public partial class PackageCard : Button
{
	private static readonly Vector2 CardSize = new(316f, 206f);
	private const float PictureSize = 36f;

	// Of parts with only one line, see IsLow
	private const float LowPictureSize = 18f;
	private const float TipWidth = 300f;

	// The ID of the item whose picture stands for armor
	private const int ArmorPlating = 207;

	private readonly MarginContainer _content;
	private readonly Label _note;

	// Godot creates one of these without arguments when it loads the script
	public PackageCard()
	{
		ThemeTypeVariation = "CardButton";
	}

	public PackageCard(Package package, RunState.PlayerState player) : this()
	{
		CustomMinimumSize = CardSize;
		ClipContents = true;
		FocusMode = FocusModeEnum.None;

		_content = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		_content.SetAnchorsPreset(LayoutPreset.FullRect);

		// Augments have a third line, for what they fit. Everything else has to be lower then.
		bool isTight = package.Parts.Any(part => part.Kind == RewardKind.Augment);

		foreach (string side in new[] { "left", "top", "right", "bottom" })
			_content.AddThemeConstantOverride($"margin_{side}", isTight && side is ("top" or "bottom") ? 5 : 8);

		// The lines and edges of the PC looks need some room
		if (!UiLook.IsPlain)
		{
			_content.AddThemeConstantOverride("margin_left", 14);
			_content.AddThemeConstantOverride("margin_right", 15);
		}

		AddChild(_content);

		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };

		rows.AddThemeConstantOverride("separation", isTight ? 2 : 5);
		_content.AddChild(rows);
		rows.AddChild(top);

		Label title = CreateLabel(package.Title, 16, Colors.White);

		title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		top.AddChild(title);
		_note = Popup.CreateLabel("", 13, UiStyle.Good);
		top.AddChild(_note);

		foreach (Reward part in package.Parts)
			rows.AddChild(CreateRow(part, player, isTight && IsLow(part)));

		// Nobody can point at a single line of it there
		if (!Seats.IsSplit)
			return;

		GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
				Explain(package, player);
		};
	}

	// The tips of all its parts
	private void Explain(Package package, RunState.PlayerState player)
	{
		var tips = new GridContainer { Columns = 2 };

		tips.AddThemeConstantOverride("h_separation", 24);
		tips.AddThemeConstantOverride("v_separation", 14);

		foreach (Reward part in package.Parts)
		{
			var (_, name, _, tip) = Describe(part, player);

			// Most of them begin with the name
			Label label = Popup.CreateLabel(tip.Contains('\n') ? tip : Words.T($"{name}\n{tip}"), 14, Colors.White);

			label.CustomMinimumSize = new Vector2(TipWidth, 0f);
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			label.SizeFlagsVertical = SizeFlags.ShrinkBegin;
			tips.AddChild(label);
		}

		Popup.Open(this, package.Title, tips);
	}

	private static Label CreateLabel(string text, int size, Color color)
	{
		Label label = Popup.CreateLabel(text, size, color);

		label.ClipText = true;
		label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		label.MouseFilter = MouseFilterEnum.Ignore;
		return label;
	}

	// What only fills up a package says enough in one line
	private static bool IsLow(Reward part) => part.Kind is RewardKind.MaxHull or RewardKind.Repair or RewardKind.Armor;

	private static HBoxContainer CreateRow(Reward part, RunState.PlayerState player, bool isLow)
	{
		var (picture, name, text, tip) = Describe(part, player);
		ItemData item = part.Kind == RewardKind.Item ? GameData.GetItem(part.Value) : null;

		// Clicks still reach the card, but each part has a tip of its own
		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, TooltipText = tip };
		var texts = new VBoxContainer
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			MouseFilter = MouseFilterEnum.Ignore
		};
		var first = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		Label title = CreateLabel(name, 14, item == null ? Colors.White : Rarities.GetColor(item.Rarity));

		row.AddThemeConstantOverride("separation", 9);
		texts.AddThemeConstantOverride("separation", part.Kind == RewardKind.Augment ? -3 : -2);
		row.AddChild(part.Kind == RewardKind.Augment
			? new AugmentPicture((Augment)part.Value, PictureSize)
			: UiStyle.CreatePicture(picture, isLow ? LowPictureSize : PictureSize, item == null ? null : UiStyle.GetFrame(item)));
		row.AddChild(texts);
		texts.AddChild(first);
		title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		first.AddChild(title);

		if (item != null)
		{
			Label place = CreateLabel(
				RunState.FindFreeMount(player, item) != null
					? item.Category
					: RunState.GetFittingMounts(player, item).Length > 0
					? "replaces yours"
					: "to storage",
				12,
				UiStyle.Quiet
			);

			// When both are too long, the name is what matters
			title.ClipText = false;
			title.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
			title.SizeFlagsHorizontal = SizeFlags.Fill;
			place.HorizontalAlignment = HorizontalAlignment.Right;
			place.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			first.AddChild(place);
		}

		Label about = CreateLabel(text, 12, UiStyle.Quiet);

		if (isLow)
		{
			title.ClipText = false;
			title.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
			title.SizeFlagsHorizontal = SizeFlags.Fill;
			about.HorizontalAlignment = HorizontalAlignment.Right;
			about.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			first.AddChild(about);
			return row;
		}

		texts.AddChild(about);

		if (part.Kind == RewardKind.Augment)
			texts.AddChild(CreateLabel(AugmentTexts.GetShortTarget((Augment)part.Value), 12, UiStyle.Good));

		return row;
	}

	private static (Texture2D Picture, string Name, string Text, string Tip) Describe(
		Reward part,
		RunState.PlayerState player)
	{
		static Texture2D Load(string picture) => GD.Load<Texture2D>($"res://sprites/{picture}.png");

		switch (part.Kind)
		{
			case RewardKind.Item:
				ItemData item = GameData.GetItem(part.Value);
				string stats = item.GetStats(part.Value);

				return (
					item.Icon,
					GameData.GetItemName(part.Value),
					stats == "" || item is UtilityData ? FightInput.Adapt(item.Description) : stats,
					item.FullDescription
				);

			case RewardKind.KnownUpgrade:
				ItemData owned = GameData.GetItem(part.Value / 10);
				var (name, text) = ItemUpgrades.Get(owned, part.Value % 10);

				return (owned.Icon, Words.T($"{owned.ItemName}: {name}"), text, Words.T($"{name}\n{text}\nFor all you have, also later ones"));

			case RewardKind.Augment:
				var augment = (Augment)part.Value;
				int copies = Augments.CountCopies(augment);
				string title = copies > 1
					? Words.T($"{copies} augments: {AugmentTexts.GetName(augment)}")
					: Words.T($"Augment: {AugmentTexts.GetName(augment)}");

				return (null, title, AugmentTexts.Describe(augment), AugmentTexts.GetTip(augment));

			case RewardKind.Ship:
				ShipData ship = GameData.GetShip(part.Value);

				return (
					ship.Icon,
					ship.ShipName,
					Words.T($"{ship.MaxHull} hull  ·  {ship.DescribeGuns(player.HasLargeMount)}"),
					Words.T($"{ship.ShipName}\n{ship.Description}\n{ship.MaxHull} hull, {ship.DescribeGuns(player.HasLargeMount)}, " +
						$"{ship.UtilitySlots} utility slots\nEverything that you own moves to it, and it is whole")
				);

			case RewardKind.LargeMount:
				return (Load("Reward_mount"), "Large weapon mount", "Opens the one on your ship", "Counts for all your ships in this arena");

			case RewardKind.Repair:
				return (Load("Repair_kit"), Words.T($"Repairs {part.Value} hull"), Words.T($"You have {player.Hull} of {player.MaxHull}"), "");

			case RewardKind.Armor:
				return (
					GameData.GetItem(ArmorPlating).Icon,
					Words.T($"{part.Value} armor"),
					Words.T($"You have {player.Armor} of {RunState.GetMaxArmor(player)}"),
					"Armor takes damage before the hull does"
				);

			default:
				return (Load("Reward_hull"), Words.T($"{part.Value} more maximum hull"), Words.T($"You have {player.MaxHull}"), "Lasts for the whole arena");
		}
	}

	public void ShowPicked(bool isPicked)
	{
		Disabled = true;
		_note.Text = isPicked ? "✔ You take this" : "";
		_content.Modulate = isPicked ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
	}
}
