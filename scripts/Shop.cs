using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Shop : Control
{
	private Godot.Collections.Array<WeaponData> Weapons =>
		GameData.Weapons.Weapons;


	private int _money;
	private UtilitySquares _utilitySquares;
	private ItemSlot _shieldSlot;
	private ItemSlot _engineSlot;

	private WeaponData _equippedWeapon;
	private readonly Dictionary<GunMountScript, ItemSlot> _mountButtons = new();

	// Everything that is for sale
	private readonly List<(ItemData Item, ItemCard Card)> _cards = new();

	private static readonly Vector2 CardSize = FightInput.IsTouch ? ItemCard.TileSize : new Vector2(316f, 116f);
	private Label _moneyLabel;
	private GridContainer _itemList;
	private Label _partyLabel;
	private LobbyManager _lobby;

	// Whose loadout this is
	private Seat _seat;
	private Node2D _previewShip;
	private GunMountScript _selectedMount;
	private bool _isReady;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_seat = Seats.Of(this);

		// Every loadout starts with nothing but a few small weapons
		_seat.Items.Clear();

		CreateShipPreview();
		_money = RunState.StartingCredits;
		AddStartingWeapons();

		_moneyLabel = GetNode<Label>("MoneyLabel");
		_itemList = GetNode<GridContainer>("ItemList");

		if (FightInput.IsTouch)
			_itemList.Columns = 3;


		_utilitySquares = GetNode<UtilitySquares>("UtilitySquares");
		_utilitySquares.SetCount(_seat.Ship.UtilitySlots);
		_utilitySquares.Clicked += slot => OpenOwned(GameData.UtilityMount + slot);

		_shieldSlot = new ItemSlot(60f);
		_shieldSlot.Pressed += () => OpenOwned(GameData.ShieldMount);
		GetNode<Control>("ShieldButton").AddChild(_shieldSlot);

		_engineSlot = new ItemSlot(60f);
		_engineSlot.Pressed += () => OpenOwned(GameData.EngineMount);
		GetNode<Control>("EngineButton").AddChild(_engineSlot);

		CreateItemList();
		ShowItems();

		_partyLabel = GetNode<Label>("PartyLabel");
		_helpText = GetNode<Label>("HelpLabel").Text;

		var shipButton = GetNode<Button>("ShipButton");

		// Only a title when there is nothing to choose
		shipButton.Flat = !LobbyManager.CanChooseShip;
		shipButton.MouseFilter = LobbyManager.CanChooseShip
			? MouseFilterEnum.Stop
			: MouseFilterEnum.Ignore;

		// Alone there is nobody to wait for
		bool isAlone = GetNode<NetworkManager>("/root/NetworkManager").IsAlone && !Seats.IsSplit;

		GetNode<Button>("StartButton").Visible = isAlone;
		GetNode<Button>("ReadyToggle").Visible = !isAlone;
		_partyLabel.Visible = !isAlone;

		ShowTexts();
		_lobby.LobbyUpdated += UpdatePartyLabel;
		UpdatePartyLabel();
	}

	private string _helpText;

	// Which language the texts are in
	private string _language;

	private void ShowTexts()
	{
		ShipData ship = _seat.Ship;

		_language = Words.Language;
		GetNode<Label>("HelpLabel").Text = FightInput.Adapt(_helpText);
		GetNode<Button>("ShipButton").Text =
			Words.T(ship.ShipName) + (LobbyManager.CanChooseShip ? Words.T(" (click to change)") : "");
		GetNode<Label>("ShipLabel").Text =
			Words.T($"{ship.MaxHull + _lobby.Unlocks.ExtraHull} hull. {ship.Description}");
	}

	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= UpdatePartyLabel;
	}

	private void UpdatePartyLabel()
	{
		// Changed in the options
		if (_language != Words.Language)
		{
			ShowTexts();

			foreach (var (_, card) in _cards)
				card.QueueFree();

			_cards.Clear();
			CreateItemList();
			ShowItems();
		}

		int ready = 0;

		foreach (LobbyManager.PlayerInfo player in _lobby.Party)
		{
			if (player.Ready)
				ready++;
		}

		_partyLabel.Text = Words.T($"{ready} of {_lobby.Party.Count()} players ready");
	}
	
	// Opens the screen again, which also gives back what was bought
	private void OnShipButtonPressed()
	{
		LobbyManager.SelectNextShip(_seat);
		_lobby.SetLocalReady(false);

		if (!Seats.IsSplit)
		{
			GetTree().ReloadCurrentScene();
			return;
		}

		// Only the one in this part of the screen
		Node page = this;

		while (page.GetParent() is not Viewport)
			page = page.GetParent();

		page.QueueFree();
		page.GetParent().AddChild(GD.Load<PackedScene>("res://ShipSetup.tscn").Instantiate());
	}

	private void OnStartButtonPressed()
	{
		_lobby.SetLocalReady(true);
	}

	private void OnReadyButtonPressed(bool toggled_on)
	{
		_isReady = toggled_on;

		_lobby.SetLocalReady(_isReady);
	}

	private void CreateShipPreview()
	{
		if (_seat.Ship == null)
		{
			GD.PrintErr("LocalShip is null!");
			return;
		}

		PackedScene shipScenePreview =
			_seat.Ship.ShipScenePreview;

		if (shipScenePreview == null)
		{
			GD.PrintErr(
				$"No preview scene assigned for " +
				$"{_seat.Ship.ShipName}!"
			);
			return;
		}

		_previewShip = shipScenePreview.Instantiate<Node2D>();

		if (_previewShip == null)
		{
			GD.PrintErr("Failed to instantiate ship preview!");
			return;
		}

		// It is only a picture here. Physics would hold it where it was when a phone moves the
		// screen around.
		if (_previewShip is RigidBody2D body)
			body.Freeze = true;

		AddChild(_previewShip);

		Sprite2D shipSprite = GetNode<Sprite2D>("ShipSprite");

		if (shipSprite == null)
		{
			GD.PrintErr("ShipSprite not found!");
			return;
		}

		_previewShip.Position =
			shipSprite.Position;

		GD.Print(
			$"Previewing ship: " +
			$"{_seat.Ship.ShipName}"
		);

		FindShipSprite();
		FindWeaponMounts(_previewShip);
	}
	
	private void FindWeaponMounts(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is GunMountScript mount)
			{
				GD.Print(
					$"Mount: {mount.Name} " +
					$"Type: {mount.SlotType} " +
					$"Position: {mount.Position}"
				);

				if (mount.Enabled)
					CreateMountButton(mount);
			}

			FindWeaponMounts(child);
		}
	}
	
	private void CreateMountButton(GunMountScript mount)
	{
		// Small mounts are closer to each other, and a hangar is between them
		var button = new ItemSlot(mount.SlotType switch
		{
			SlotType.Small => 40f,
			SlotType.Hangar => 36f,
			_ => 60f
		});

		button.ShowItem(null, UiStyle.GetShortName(mount.SlotType));

		_previewShip.AddChild(button);

		button.Position =
			mount.Position - button.CustomMinimumSize / 2;

		button.Pressed += () =>
		{
			OnMountSelected(mount);
		};

		_mountButtons[mount] = button;
	}
	
	// The selected mount if the weapon fits there, otherwise the first free one.
	private GunMountScript PickMount(WeaponData weapon)
	{
		if (_selectedMount != null && _selectedMount.Fits(weapon))
			return _selectedMount;

		GunMountScript occupied = null;

		foreach (GunMountScript mount in _mountButtons.Keys)
		{
			if (!mount.Fits(weapon))
				continue;

			if (!_seat.Items.ContainsKey(mount.MountId))
				return mount;

			occupied ??= mount;
		}

		return occupied;
	}

	// They can be given back like everything else
	private void AddStartingWeapons()
	{
		var weapon = (WeaponData)GameData.GetItem(RunState.StartingWeaponId);

		for (int i = 0; i < RunState.StartingWeapons; i++)
		{
			if (FindFreeMount(weapon) is not { } mount)
				break;

			_seat.Items[mount.MountId] = weapon;
			_money -= weapon.Price;
		}

		UpdateMountButtons();
	}

	private GunMountScript FindFreeMount(WeaponData weapon)
	{
		return _mountButtons.Keys.FirstOrDefault(mount =>
			mount.Fits(weapon) && !_seat.Items.ContainsKey(mount.MountId));
	}

	// Two weapons change places when there is one already
	private void MoveWeapon(int fromId, int toId)
	{
		ItemData moved = _seat.Items[fromId];

		if (_seat.Items.Remove(toId, out ItemData other))
			_seat.Items[fromId] = other;
		else
			_seat.Items.Remove(fromId);

		_seat.Items[toId] = moved;
		UpdateMountButtons();

		// The host already has the old loadout
		if (_isReady)
			_lobby.SetLocalReady(true);
	}

	private void EquipWeapon(WeaponData weapon)
	{
		GunMountScript target = PickMount(weapon);

		// The shop only sells weapons that fit this ship, so this can't
		// happen after paying for one.
		if (target == null)
			return;

		_equippedWeapon = weapon;

		// Nothing has been used yet, so what was there gives back its price
		if (_seat.Items.Remove(target.MountId, out ItemData replaced))
			_money += replaced.Price;

		_seat.Items[target.MountId] = weapon;
		UpdateMountButtons();

		// The host already has the old loadout
		if (_isReady)
			_lobby.SetLocalReady(true);
	}

	private void UpdateMountButtons()
	{
		foreach (var pair in _mountButtons)
		{
			ItemData weapon =
				_seat.Items.GetValueOrDefault(pair.Key.MountId);

			pair.Value.ShowItem(weapon?.ItemId, UiStyle.GetShortName(pair.Key.SlotType));
		}
	}

	private void OnMountSelected(GunMountScript mount)
	{
		// Remove highlight from previous button
		if (_selectedMount != null)
			_mountButtons[_selectedMount].Modulate = Colors.White;

		// Select new mount
		_selectedMount = mount;

		// Highlight selected button
		_mountButtons[mount].Modulate = Colors.Yellow;

		GD.Print(
			$"Selected mount: {mount.Name}"
		);

		if (_seat.Items.ContainsKey(mount.MountId))
			OpenOwned(mount.MountId);
	}
	private void FindShipSprite()
	{
		Sprite2D sprite = _previewShip.GetNode<Sprite2D>("Sprite2D");

		if (sprite == null)
		{
			GD.PrintErr("Couldn't find ship Sprite2D!");
			return;
		}

		GD.Print($"Found ship sprite: {sprite.Texture}");

		// The ships are dark, and so is space
		Color color = UiStyle.GetPlayerColor(_lobby.Party.Select(player => player.Id), Seats.IdOf(this));
		Sprite2D outline = UiStyle.CreateOutline(sprite.Texture, color);

		_previewShip.AddChild(outline);
		_previewShip.MoveChild(outline, 0);
	}

	private void CreateItemList()
	{
		if (Weapons == null || Weapons.Count == 0)
		{
			GD.PrintErr("No weapons configured in NetworkManager!");
			return;
		}

		if (_seat.Ship == null)
		{
			GD.PrintErr("No ship selected!");
			return;
		}

		// Find which slot types are available on the current ship
		HashSet<SlotType> availableSlotTypes = new();

		PackedScene shipScene = _seat.Ship.ShipScenePreview;

		if (shipScene == null)
		{
			GD.PrintErr("Current ship has no ShipScene!");
			return;
		}

		Node ship = shipScene.Instantiate();

		FindEnabledSlotTypes(ship, availableSlotTypes);

		ship.QueueFree();

		if (availableSlotTypes.Count == 0)
		{
			GD.PrintErr("Current ship has no enabled weapon slots!");
			return;
		}

		GetNode<ComingUp>("ComingUp").ShowAfter(0, availableSlotTypes, _seat.Ship, _lobby.Unlocks);

		foreach (ItemData item in StartingOffers.Pick(
			new Random(_seat.LoadoutSeed),
			_seat.Ship.ShipId,
			_lobby.Party.Count() > 1,
			_lobby.Unlocks))
		{
			CreateItemButton(item);
		}
	}

	// How the ship flies with this engine
	private string DescribeFlying(EngineData engine)
	{
		ShipData ship = _seat.Ship;

		return Words.T($"{ship.MaxSpeed * engine.Speed:0} speed  ·  " +
			$"{ship.Acceleration * engine.Acceleration:0.#} accel  ·  " +
			$"{ship.TurnSpeed * engine.Turning:0}°/s turn");
	}

	private EngineData BuiltInEngine => GameData.GetBuiltInEngine(_seat.Ship.ShipId);

	private void FindEnabledSlotTypes(
		Node node,
		HashSet<SlotType> availableSlotTypes)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is GunMountScript mount)
			{
				if (mount.Enabled)
				{
					availableSlotTypes.Add(mount.SlotType);
				}
			}

			FindEnabledSlotTypes(child, availableSlotTypes);
		}
	}

	private void CreateItemButton(ItemData item)
	{
		ItemCard card = ItemCard.ForItem(CardSize, item.ItemId);
		card.ExplainsItself = true;

		card.SetPrice(item.Price);
		card.Pressed += () => OpenOffer(item);
		_cards.Add((item, card));
		_itemList.AddChild(card);
	}

	// Shows what can still be bought, and what is already on the ship
	private void UpdateCard(ItemData item, ItemCard card)
	{
		bool isOwned = _seat.Items.ContainsValue(item);

		card.SetBright(isOwned || _money >= item.Price);

		if (isOwned)
			card.SetNote(IsSmall(item) ? Words.T($"{CountOwned(item)} on your ship") : "On your ship", UiStyle.Good);
		else if (_money < item.Price)
			card.SetNote(Words.T($"You need {item.Price - _money} more credits"), UiStyle.Bad);
		else if (item is ShieldData)
			ShowNote(card, ItemComparison.Describe(item.ItemId, new[] { RunState.StartingShieldId }));
		else if (item is EngineData)
			ShowNote(card, CompareEngine(item));
		else
			card.SetNote("", UiStyle.Quiet);
	}

	// =========================
	// POPUPS
	// =========================

	// About something that is for sale
	private void OpenOffer(ItemData item)
	{
		if (IsSmall(item))
		{
			OpenSmallOffer((WeaponData)item);
			return;
		}

		if (_seat.Items.ContainsValue(item))
		{
			OpenOwned(_seat.Items.First(pair => pair.Value == item).Key);
			return;
		}

		ItemPopup.Open(this, item.ItemId, _seat.Ship, CreateBuyAction(item));
	}

	private static bool IsSmall(ItemData item) => item is WeaponData { SlotType: SlotType.Small };

	private int CountOwned(ItemData item) => _seat.Items.Values.Count(other => other == item);

	// There are many mounts for small weapons, so several of them can be the same
	private void OpenSmallOffer(WeaponData weapon)
	{
		var actions = new List<PopupAction>
		{
			FindFreeMount(weapon) == null
				? new PopupAction("No free mount", null, false)
				: CreateBuyAction(weapon)
		};

		if (CountOwned(weapon) > 0)
		{
			int mountId = _seat.Items.Last(pair => pair.Value == weapon).Key;

			actions.Add(new PopupAction(
				Words.T($"Give one back for {weapon.Price}"),
				() => ReturnItem(mountId),
				true,
				Sound.Sell
			));
		}

		ItemPopup.Open(this, weapon.ItemId, _seat.Ship, actions.ToArray());
	}

	private PopupAction CreateBuyAction(ItemData item)
	{
		if (_money < item.Price)
			return new PopupAction(Words.T($"You need {item.Price - _money} more credits"), null, false);

		string buy = Words.T($"Buy for {item.Price}");

		switch (item)
		{
			case WeaponData weapon:
				return new PopupAction(buy, () => BuyWeapon(weapon), true, Sound.Buy);

			case UtilityData utility:
				return HasFreeUtilitySlot
					? new PopupAction(buy, () => BuyUtility(utility), true, Sound.Buy)
					: new PopupAction("No free slot", null, false);

			default:
				int mountId = item is EngineData ? GameData.EngineMount : GameData.ShieldMount;

				return _seat.Items.ContainsKey(mountId)
					? new PopupAction("Give the other one back first", null, false)
					: new PopupAction(buy, () => BuyForMount(item, mountId), true, Sound.Buy);
		}
	}

	private bool HasFreeUtilitySlot => Enumerable
		.Range(GameData.UtilityMount, _seat.Ship.UtilitySlots)
		.Any(mountId => !_seat.Items.ContainsKey(mountId));

	// About something on the ship. What it comes with can't be given back.
	private void OpenOwned(int mountId)
	{
		var actions = new List<PopupAction>();

		if (!_seat.Items.TryGetValue(mountId, out ItemData item))
		{
			item = mountId == GameData.EngineMount
				? BuiltInEngine
				: GameData.GetItem(RunState.StartingShieldId);
		}
		else
		{
			if (item is WeaponData weapon &&
				_selectedMount != null &&
				_selectedMount.MountId != mountId &&
				_selectedMount.Fits(weapon))
			{
				actions.Add(new PopupAction(
					"Move to the chosen mount",
					() => MoveWeapon(mountId, _selectedMount.MountId),
					true,
					Sound.Equip
				));
			}

			actions.Add(new PopupAction(
				Words.T($"Give back for {item.Price}"),
				() => ReturnItem(mountId),
				true,
				Sound.Sell
			));
		}

		ItemPopup.Open(this, item.ItemId, _seat.Ship, actions.ToArray());
	}

	private static void ShowNote(ItemCard card, (string Text, Color Color) note)
	{
		card.SetNote(note.Text, note.Color);
	}

	private (string Text, Color Color) CompareEngine(ItemData engine)
	{
		return ItemComparison.DescribeEngine(
			engine.ItemId,
			BuiltInEngine.ItemId,
			_seat.Ship
		);
	}

	// A shield or an engine, instead of the one that is free
	private void BuyForMount(ItemData item, int mountId)
	{
		if (_money >= item.Price && _seat.Items.TryAdd(mountId, item))
			ChangeMoney(-item.Price);
	}

	// One of each, into the first free square
	private void BuyUtility(UtilityData utility)
	{
		if (_money < utility.Price || _seat.Items.ContainsValue(utility))
			return;

		for (int i = 0; i < _seat.Ship.UtilitySlots; i++)
		{
			if (!_seat.Items.TryAdd(GameData.UtilityMount + i, utility))
				continue;

			ChangeMoney(-utility.Price);
			return;
		}
	}

	// Nothing has been used yet, so it gives back the full price
	private void ReturnItem(int mountId)
	{
		if (!_seat.Items.Remove(mountId, out ItemData item))
			return;

		UpdateMountButtons();
		ChangeMoney(item.Price);
	}

	private void ChangeMoney(int amount)
	{
		_money += amount;
		ShowItems();

		// The host already has the old loadout
		if (_isReady)
			_lobby.SetLocalReady(true);
	}

	private void ShowItems()
	{
		_seat.Items.TryGetValue(GameData.ShieldMount, out ItemData shield);
		shield ??= GameData.GetItem(RunState.StartingShieldId);

		_shieldSlot.ShowItem(shield.ItemId, "");

		_seat.Items.TryGetValue(GameData.EngineMount, out ItemData engine);
		engine ??= BuiltInEngine;

		_engineSlot.ShowItem(engine.ItemId, "");
		GetNode<Label>("EngineLabel").Text =
			Words.T($"{engine.ItemName}\n{DescribeFlying((EngineData)engine)}\n{engine.Description}");

		_utilitySquares.Update(slot =>
			_seat.Items.GetValueOrDefault(GameData.UtilityMount + slot));

		UpdateMoneyDisplay();

		foreach (var (item, card) in _cards)
			UpdateCard(item, card);
	}


	private void BuyWeapon(WeaponData weapon)
	{
		// Can't afford
		if (_money < weapon.Price)
		{
			GD.Print(
				$"Not enough money for {weapon.ItemName}"
			);

			return;
		}

		// Purchase
		_money -= weapon.Price;

		GD.Print(
			$"Bought {weapon.ItemName}"
		);

		// Automatically equip
		EquipWeapon(weapon);
		ShowItems();
	}

	private void UpdateMoneyDisplay()
	{
		_moneyLabel.Text = Words.T($"Credits: {_money}");
	}


	public WeaponData GetEquippedWeapon()
	{
		return _equippedWeapon;
	}
}
