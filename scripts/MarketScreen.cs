using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The market at a shop stop. Everyone sees their own offers. Trades go through
// the host, and this screen shows whatever the run's state says afterwards.
// Everything fits on the screen without scrolling.
public partial class MarketScreen : Control
{
	private static readonly Vector2 CardSize = FightInput.IsTouch ? ItemCard.TileSize : new Vector2(316f, 80f);
	private static readonly Vector2 ServiceSize = new(316f, 42f);
	private static readonly Vector2 OfferSize = new(316f, 54f);

	// What the market sells to repair and open the ship, in one row
	private static readonly float ServiceRowWidth = FightInput.IsTouch ? 967f : 640f;

	// More than this need two lines each
	private static readonly int MostInOneLine = FightInput.IsTouch ? 3 : 2;
	private const float ServiceGap = 8f;

	private static readonly Vector2 GearPlace = FightInput.IsTouch ? SheetView.GearPlace : new Vector2(688f, 62f);

	private LobbyManager _lobby;
	private RunManager _run;
	private GridContainer _offerGrid;
	private GearPanel _gear;
	private Label _waitingLabel;
	private Button _doneButton;

	// What the lists were last built from
	private string _shown;

	private RunState.PlayerState Player => _run.State.Players[Seats.IdOf(this)];

	private ShipData Ship => GameData.GetShip(Player.ShipId);

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");
		_offerGrid = GetNode<GridContainer>("OfferGrid");

		// All of them have to be seen at once
		if (FightInput.IsTouch)
			_offerGrid.Columns = 5;

		_gear = new GearPanel(OpenOwned, true) { Position = GearPlace };
		AddChild(_gear);
		_waitingLabel = GetNode<Label>("WaitingLabel");
		_doneButton = GetNode<Button>("DoneButton");

		if (Player.IsFittingOut)
			GetNode<Label>("TitleLabel").Text = "Fit out your new ship";

		if (Player.MarketGift > 0)
		{
			GetNode<Label>("GiftLabel").Text =
				Words.T($"{Factions.GetName(Faction.Skarn)} gave you {Player.MarketGift} credits");
		}

		_run.RunChanged += RefreshItems;
		_lobby.LobbyUpdated += RefreshWaiting;
		RefreshItems();
		RefreshWaiting();

		// Was done here before the connection was lost
		_doneButton.Disabled = _run.HasFinishedHere(Seats.IdOf(this));
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= RefreshItems;
		_lobby.LobbyUpdated -= RefreshWaiting;
	}

	private void RefreshItems()
	{
		RunState.PlayerState player = Player;

		// Also called when somebody else trades. Replacing the buttons then
		// could swallow a click.
		string current =
			$"{player.ShipId}|{string.Join(",", player.ShipsForSale)}|{player.MaxHull}|{player.Credits}|{player.Hull}|{player.Armor}|{string.Join(",", player.Equipped)}|{player.MarketUpgrade}|{string.Join(",", player.Market)}|" +
			$"{string.Join(",", player.Storage)}|{AugmentTexts.GetSign(player)}|{_run.State.Players.Count}|{Words.Language}";

		if (current == _shown)
			return;

		_shown = current;

		Clear(_offerGrid);

		AddServices(player);

		// Ships first, and then always in the same order: weapons, utility items, others
		if (player.HasShip)
		{
			foreach (int shipId in player.ShipsForSale)
				AddShip(player, GameData.GetShip(shipId));

			for (int i = 0; i < player.Market.Count; i++)
				AddOffer(player, i);

			if (player.MarketUpgrade >= 0)
				AddUpgrade(player);

			for (int i = 0; i < player.MarketAugments.Count; i++)
				AddAugment(player, i);
		}

		RefreshOwned();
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

	// =========================
	// BUYING
	// =========================

	private void AddOffer(RunState.PlayerState player, int offerIndex)
	{
		RunState.MarketOffer offer = player.Market[offerIndex];
		ItemCard card = ItemCard.ForItem(CardSize, offer.ItemId, true);
		card.ExplainsItself = true;
		bool canAfford = player.Credits >= offer.Price;

		card.SetPrice(offer.Price);
		card.SetBright(canAfford);

		ItemComparison.ShowOn(card, player, offer.ItemId);

		// Say why something can't be bought instead of only graying it out
		if (!canAfford)
			card.SetNote(Words.T($"You need {offer.Price - player.Credits} more credits"), UiStyle.Bad);

		card.Pressed += () => OpenOffer(offerIndex);
		_offerGrid.AddChild(card);
	}

	// For a utility item
	private void AddUpgrade(RunState.PlayerState player)
	{
		ItemData item = GameData.GetItem(player.MarketUpgrade);
		var (first, second) = RunState.GetOffer(player, item.ItemId);
		int missing = player.MarketUpgradePrice - player.Credits;
		var card = new ItemCard(CardSize, item.Icon, Words.T($"{item.ItemName} +{1}"), UiStyle.GetFrame(item), true);
		card.ExplainsItself = true;

		card.SetCategory("Upgrade", UiStyle.Good);
		card.SetText(Words.T($"{ItemUpgrades.Get(item, first).Name} or {ItemUpgrades.Get(item, second).Name}"), "");
		card.SetPrice(player.MarketUpgradePrice);
		card.SetBright(missing <= 0);

		if (missing > 0)
			card.SetNote(Words.T($"You need {missing} more credits"), UiStyle.Bad);
		else
			card.SetNote("For all of these that you have", UiStyle.Quiet);

		card.Pressed += () =>
		{
			if (Player.Credits >= Player.MarketUpgradePrice)
				UpgradePicker.Open(this, Player, item.ItemId, _run.BuyUpgrade, Player.MarketUpgradePrice);
		};
		_offerGrid.AddChild(card);
	}

	private void AddAugment(RunState.PlayerState player, int index)
	{
		RunState.AugmentOffer offer = player.MarketAugments[index];
		ItemCard card = ItemCard.ForNewAugment(CardSize, player, offer.Augment, true);
		card.ExplainsItself = true;
		int missing = offer.Price - player.Credits;

		card.SetPrice(offer.Price);
		card.SetBright(missing <= 0);

		if (missing > 0)
			card.SetNote(Words.T($"You need {missing} more credits"), UiStyle.Bad);

		card.Pressed += () => AugmentPicker.OpenPlace(
			this,
			Player,
			UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
			offer.Augment,
			place => _run.BuyAugment(index, place),
			offer.Price
		);
		_offerGrid.AddChild(card);
	}

	private void AddShip(RunState.PlayerState player, ShipData ship)
	{
		var card = new ItemCard(CardSize, ship.Icon, ship.ShipName, null, true);
		card.ExplainsItself = true;
		int price = RunState.GetShipPrice(player, ship);
		int missing = price - player.Credits;

		card.SetCategory("Ship", UiStyle.Good);
		card.SetText(Words.T($"{ship.MaxHull} hull  ·  {ship.DescribeGuns(player.HasLargeMount)}"), ship.Description);
		card.SetPrice(price);
		card.SetBright(missing <= 0);

		if (missing > 0)
			card.SetNote(Words.T($"You need {missing} more credits"), UiStyle.Bad);
		else if (player.HasShip && !FightInput.IsTouch)
			card.SetPlace(Words.T($"replaces your {Ship.ShipName}"));

		card.Pressed += () => OpenShip(ship);
		_offerGrid.AddChild(card);
	}

	private void OpenShip(ShipData ship)
	{
		int price = RunState.GetShipPrice(Player, ship);
		int missing = price - Player.Credits;

		ItemPopup.OpenShip(
			this,
			ship,
			Ship,
			Player.HasLargeMount,
			missing > 0
				? new PopupAction(Words.T($"You need {missing} more credits"), null, false)
				: new PopupAction(price > 0 ? Words.T($"Buy for {price}") : "Swap for free", () => _run.BuyShip(ship.ShipId), true, Sound.Buy)
		);
	}

	private void OpenOffer(int offerIndex)
	{
		RunState.MarketOffer offer = Player.Market[offerIndex];
		int missing = offer.Price - Player.Credits;

		ItemPopup.Open(
			this,
			offer.ItemId,
			Ship,
			missing > 0
				? new PopupAction(Words.T($"You need {missing} more credits"), null, false)
				: new PopupAction(Words.T($"Buy for {offer.Price}"), () => _run.BuyFromMarket(offerIndex), true, Sound.Buy)
		);
	}

	// Armor and repairs, or a new ship for somebody who has none
	private void AddServices(RunState.PlayerState player)
	{
		Container list = GetNode<Container>("ServiceRow");

		Clear(list);

		if (!player.HasShip)
		{
			var offer = new ShipOffer(player, OfferSize, false);

			offer.Bought += _run.BuyShip;
			list.AddChild(offer);
			return;
		}

		AddService(
			list,
			Words.T($"Armor {player.Armor}/{RunState.GetMaxArmor(player)}"),
			UiStyle.Armor,
			RunState.GetArmorPrice(player),
			player.Credits,
			_run.BuyArmor
		);
		AddService(
			list,
			Words.T($"Hull {player.Hull}/{player.MaxHull}"),
			UiStyle.Hull,
			RunState.GetRepairPrice(player),
			player.Credits,
			_run.BuyRepair
		);
		AddService(
			list,
			"Ammo",
			Colors.White,
			RunState.GetResupplyPrice(player),
			player.Credits,
			_run.BuyResupply,
			"fill for"
		);

		if (RunState.CanOpenLargeMount(player))
		{
			AddService(
				list,
				"Large mount",
				Colors.White,
				RunState.LargeMountPrice,
				player.Credits,
				_run.OpenLargeMount,
				"open for",
				"Stays open until the end of the run, on every ship that has one"
			);
		}

		float width = (ServiceRowWidth - ServiceGap * (list.GetChildCount() - 1)) / list.GetChildCount();

		foreach (Button button in list.GetChildren().OfType<Button>())
		{
			button.CustomMinimumSize = new Vector2(width, ServiceSize.Y);

			if (list.GetChildCount() > MostInOneLine)
				button.Text = button.Text.Replace("   ", "\n");
		}
	}

	private static void AddService(
		Container list,
		string text,
		Color color,
		int price,
		int credits,
		Action buy,
		string what = "",
		string tip = "")
	{
		string offer = price <= 0
			? "full"
			: what != ""
			? Words.T($"{what} {price} credits")
			: Words.T($"+{RunState.ServiceAmount} for {price} credits");

		var button = new Button
		{
			CustomMinimumSize = ServiceSize,
			Text = Words.T($"{text}   {offer}"),
			TooltipText = tip,
			Disabled = price <= 0 || credits < price
		};

		UiStyle.SetTextColor(button, color.Lightened(0.25f));
		button.AddThemeFontSizeOverride("font_size", 14);
		button.Pressed += () =>
		{
			button.Disabled = true;
			Sounds.Play(Sound.Buy);
			buy();
		};

		list.AddChild(button);
	}

	// =========================
	// WHAT YOU HAVE
	// =========================

	private void RefreshOwned()
	{
		_gear.ShowPlayer(
			Player,
			UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
			_run.State.Depth,
			_run.State.Unlocks
		);
	}

	// About something of your own. The engine that the ship comes with can't be
	// moved or sold.
	private void OpenOwned(GearPanel.Selection place)
	{
		if (GearPanel.GetItem(Player, place) is not int itemId)
			return;

		ItemData item = GameData.GetItem(itemId);
		int price = RunState.GetSellPrice(item);
		var actions = new List<PopupAction>();

		if (place.IsStored)
		{
			bool fits = RunState.GetMounts(Player).Values.Contains(item.SlotType);

			actions.Add(fits
				? new PopupAction("Put on the ship", () => _run.EquipStored(itemId), true, Sound.Equip)
				: new PopupAction("Doesn't fit your ship", null, false));
		}
		else if (!RunState.IsBuiltIn(itemId))
		{
			actions.Add(new PopupAction("Put in storage", () => _run.StoreItem(place.Index), true, Sound.Equip));

			if (GearPanel.CreateMove(this, _run, Player, place.Index) is { } move)
				actions.Add(move);
		}

		if (price > 0)
		{
			actions.Add(new PopupAction(Words.T($"Sell for {price}"), () =>
			{
				if (place.IsStored)
					_run.SellStored(itemId);
				else
					_run.SellToMarket(place.Index);
			}, true, Sound.Sell));
		}

		if (place.IsStored)
			ItemPopup.Open(this, itemId, Ship, actions.ToArray());
		else
			ItemPopup.OpenMounted(this, _run, place.Index, actions.ToArray());
	}

	private void OnDoneButtonPressed()
	{
		_doneButton.Disabled = true;
		_run.FinishHere();
	}

	private void RefreshWaiting()
	{
		_waitingLabel.Text = _run.DescribeWaiting(Seats.IdOf(this), "done");
	}
}
