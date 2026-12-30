using System.Collections.Generic;
using System.Linq;
using Godot;

// Everyone picks one of a few things: after a won fight, at a repair station
// and at a salvage stop. Whoever has lost their ship can buy a new one here
// instead. Stays open until everyone is done.
public partial class RewardScreen : Control
{
	// One column of wide cards, or two of narrow ones next to what the player has
	private static readonly Vector2 WideCard = new(520f, 112f);
	private static readonly Vector2 NarrowCard = new(316f, 112f);

	// A new ship on a phone, where two of them are next to each other
	private static readonly Vector2 ShipCard = new(480f, 112f);

	private static readonly Vector2 GearPlace = FightInput.IsTouch ? SheetView.GearPlace : new Vector2(688f, 62f);

	// With more rewards than this they are next to each other
	private const int MaxInColumn = 3;

	// A phone is wide, so there they are always next to each other
	private const int MaxInRow = 3;

	// More than this are on the next page
	private const int PageSize = 6;

	private LobbyManager _lobby;
	private RunManager _run;
	private GridContainer _rewardList;
	private Button _pageButton;
	private Label _waitingLabel;
	private GearPanel _gear;
	private Vector2 _cardSize = WideCard;

	private int _page;

	// The cards on this page, by the index of their reward
	private readonly Dictionary<int, ItemCard> _cards = new();

	// This player came here without a ship
	private bool _wasDestroyed;

	// Nothing left to do here
	private bool _isDone;

	// A free augment comes first, after strong enemies
	private bool _picksAugment;

	// What the offers of ships were last built from
	private string _shown;

	// Which language the texts are in
	private string _language = Words.Language;
	private int _lastCredits;

	private RunState.PlayerState Player => _run.State.Players[Seats.IdOf(this)];

	private Color PlayerColor => UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this));

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");
		_rewardList = GetNode<GridContainer>("RewardCenter/RewardList");
		_pageButton = GetNode<Button>("PageButton");
		_waitingLabel = GetNode<Label>("WaitingLabel");

		// Those two only when the connection was lost here
		_isDone = _run.HasFinishedHere(Seats.IdOf(this));
		bool isFittingOut = Player.IsFittingOut && !_isDone;

		_wasDestroyed = !Player.HasShip || isFittingOut;

		_gear = new GearPanel(null, false) { Position = GearPlace };
		AddChild(_gear);
		ShowGear();

		_picksAugment = !_isDone && Player.AugmentOffers.Count > 0;
		ShowTitle();

		if (_picksAugment)
			ShowAugments();
		else
			ShowNext();

		_run.RunChanged += OnRunChanged;
		_lobby.LobbyUpdated += RefreshWaiting;
		RefreshWaiting();
	}

	private void ShowNext()
	{
		if (_isDone)
			ShowDone();
		else if (Player.IsFittingOut)
			Callable.From(OnRunChanged).CallDeferred();
		else if (_wasDestroyed)
			ShowShips();
		else if (Player.Rewards.Count > 0)
			ShowRewards();
		else
			AddContinue("Continue");
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= OnRunChanged;
		_lobby.LobbyUpdated -= RefreshWaiting;
	}

	private void ShowTitle()
	{
		int credits = _run.State.EarnedCredits;

		var (title, text) = _run.State.CurrentNode?.Type switch
		{
			// Right after a boss the party isn't anywhere yet
			null => (
				Words.T($"Sector {_run.State.Sector} is done!"),
				Words.T($"Everyone gets {credits} credits, and all ships are repaired\nPick one of the best items")
			),
			NodeType.Repair => ("Repair station", "Pick one: repairs, an augment or an upgrade"),
			NodeType.Salvage => ("Salvage", "Pick one thing to take with you"),
			_ when credits > 0 => ("Victory!", Words.T($"Everyone gets {credits} credits\nPick one more reward")),
			_ => ("The fight is over", "There is no reward this time")
		};

		if (_run.State.EarnedBonus > 0)
			text = Words.T($"Everyone gets {credits} credits, and {_run.State.EarnedBonus} for the bonus goal\nPick one more reward");

		if (_wasDestroyed)
			text = (credits > 0 ? Words.T($"Everyone gets {credits} credits\n") : "") + Words.T("Your ship was destroyed");

		if (_picksAugment)
		{
			text = Words.T(text).Split('\n')[0] + "\n" + Words.T("First pick an augment for one of your weapons");
		}

		GetNode<Label>("TitleLabel").Text = title;
		GetNode<Label>("RewardLabel").Text = text;
	}

	private void ClearList()
	{
		_cards.Clear();

		foreach (Node child in _rewardList.GetChildren())
		{
			_rewardList.RemoveChild(child);
			child.QueueFree();
		}
	}

	// =========================
	// THE FREE AUGMENT
	// =========================

	private void ShowAugments()
	{
		RunState.PlayerState player = Player;

		ClearList();
		_pageButton.Visible = false;
		_rewardList.Columns = FightInput.IsTouch ? player.AugmentOffers.Count : 2;

		for (int i = 0; i < player.AugmentOffers.Count; i++)
		{
			int index = i;
			Augment augment = player.AugmentOffers[i];
			var card = new AugmentCard(player, augment, FightInput.IsTouch ? AugmentCard.High : AugmentCard.Low);

			card.Pressed += () => AugmentPicker.OpenPlace(this, Player, PlayerColor, augment, place =>
			{
				Sounds.Play(Sound.Reward);

				foreach (Button other in _rewardList.GetChildren().OfType<Button>())
					other.Disabled = true;

				_run.PickAugment(index, place);
			});
			_rewardList.AddChild(card);
		}
	}

	// =========================
	// REWARDS
	// =========================

	private void ShowRewards()
	{
		RunState.PlayerState player = Player;
		int pages = Mathf.CeilToInt(player.Rewards.Count / (float)PageSize);
		int first = _page * PageSize;
		int last = Mathf.Min(first + PageSize, player.Rewards.Count);

		ClearList();
		_rewardList.Columns = FightInput.IsTouch
			? Mathf.Clamp(player.Rewards.Count, 1, MaxInRow)
			: player.Rewards.Count > MaxInColumn ? 2 : 1;
		_cardSize = _rewardList.Columns > 1 ? NarrowCard : WideCard;
		_pageButton.Visible = pages > 1;
		_pageButton.Text = Words.T($"Page {_page + 1}/{pages}");

		for (int i = first; i < last; i++)
			AddReward(player, i);
	}

	private void OnPageButtonPressed()
	{
		_page = (_page + 1) % Mathf.CeilToInt(Player.Rewards.Count / (float)PageSize);
		ShowRewards();
	}

	private void AddReward(RunState.PlayerState player, int index)
	{
		Reward reward = player.Rewards[index];
		ItemCard card = CreateCard(player, reward, _run.State.Rules, _cardSize);

		// The tooltip would say hardly more than the card
		card.ExplainsItself = true;

		card.Pressed += () =>
		{
			if (reward.Kind == RewardKind.Upgrade)
				UpgradePicker.Open(this, Player, reward.Value, choice => Pick(index, choice));
			else if (reward.Kind == RewardKind.Augment)
				AugmentPicker.OpenPlace(this, Player, PlayerColor, (Augment)reward.Value, choice => Pick(index, choice));
			else if (reward.Kind == RewardKind.Item && MountPicker.IsNeeded(Player, reward.Value))
				MountPicker.Open(this, Player, PlayerColor, reward.Value, choice => Pick(index, choice));
			else
				Pick(index);
		};
		_cards[index] = card;
		_rewardList.AddChild(card);
	}

	// =========================
	// A NEW SHIP
	// =========================

	private void ShowGear()
	{
		_gear.ShowPlayer(
			Player,
			PlayerColor,
			_run.State.Depth,
			_run.State.Unlocks
		);
	}

	// Also called when the others pick something
	private void OnRunChanged()
	{
		if (!IsInsideTree())
			return;

		ShowGear();

		if (_picksAugment)
		{
			if (Player.AugmentOffers.Count == 0)
			{
				_picksAugment = false;
				ClearList();
				ShowTitle();
				ShowNext();
			}
			else if (_language != Words.Language)
			{
				_language = Words.Language;
				ShowTitle();
				ShowAugments();
			}

			return;
		}

		// Changed in the options
		if (_language != Words.Language)
		{
			_language = Words.Language;
			ShowTitle();

			if (_cards.Count > 0 && !_isDone)
				ShowRewards();
		}

		if (!_wasDestroyed || !Visible)
			return;

		// Fits out the new one first
		if (Player.IsFittingOut)
		{
			Visible = false;
			Node place = SheetView.Find(this)?.GetParent() ?? GetParent();
			place.AddChild(SheetView.Wrap(GD.Load<PackedScene>("res://MarketScreen.tscn").Instantiate<Control>()));
			return;
		}

		// Somebody has sent credits after this player had given up
		if (_isDone && !Player.HasShip && Player.Credits > _lastCredits)
		{
			_isDone = false;

			// Nobody has clicked on this page for it
			using (Seats.As(Seats.Of(this)))
				_lobby.SetLocalReady(false);
		}

		if (!_isDone)
			ShowShips();
	}

	private void ShowShips()
	{
		RunState.PlayerState player = Player;
		string current = $"{player.HasShip}|{player.ShipId}|{player.Credits}|{Words.Language}";

		if (current == _shown)
			return;

		_shown = current;
		_lastCredits = player.Credits;
		ClearList();
		_rewardList.Columns = 1;

		_cardSize = WideCard;

		// A phone is wide but low
		var offer = FightInput.IsTouch
			? new ShipOffer(player, ShipCard, false)
			: new ShipOffer(player, _cardSize, true);

		offer.Bought += _run.BuyShip;
		_rewardList.AddChild(offer);

		AddContinue("Go on without a ship\nYou can buy one after the next fight or at a market");
	}

	// Somebody has picked something, lost the connection and come back
	private void ShowDone()
	{
		_lastCredits = Player.Credits;
		_rewardList.AddChild(new Button
		{
			CustomMinimumSize = _cardSize,
			Text = "You are done here",
			Disabled = true
		});
	}

	// For whoever has nothing to pick, because the others still wait
	private void AddContinue(string text)
	{
		var button = new Button
		{
			CustomMinimumSize = _cardSize,
			Text = text
		};

		button.Pressed += () =>
		{
			_isDone = true;

			foreach (Node other in _rewardList.FindChildren("*", "Button", true, false))
				((Button)other).Disabled = true;

			_run.FinishHere();
		};

		_rewardList.AddChild(button);
	}

	// =========================
	// CARDS
	// =========================

	private static ItemCard CreateCard(RunState.PlayerState player, Reward reward, RunRules rules, Vector2 size)
	{
		switch (reward.Kind)
		{
			case RewardKind.Item:
				ItemCard item = ItemCard.ForItem(size, reward.Value);

				ItemComparison.ShowOn(item, player, reward.Value);

				// The player says which one it replaces
				if (MountPicker.IsNeeded(player, reward.Value) &&
					RunState.FindFreeMount(player, GameData.GetItem(reward.Value)) == null)
				{
					item.SetPlace("replaces");
				}

				return item;

			case RewardKind.Upgrade:
				return CreateUpgrade(player, reward.Value, size);

			case RewardKind.Augment:
				return ItemCard.ForNewAugment(size, player, (Augment)reward.Value);

			case RewardKind.LargeMount:
				return CreateCard(
					size,
					"Reward_mount",
					"Large weapon mount",
					"For railguns, torpedoes and other big guns",
					"On all your ships in this run"
				);

			case RewardKind.Repair:
				return CreateCard(
					size,
					"Repair_kit",
					"Resupply",
					rules.RepairPart >= 100
						? "Repairs all hull and refills all ammo"
						: Words.T($"+{reward.Value} hull and {rules.RepairPart}% of all ammo"),
					Words.T($"You have {player.Hull} of {player.MaxHull} hull")
				);

			case RewardKind.Credits:
				return CreateCard(
					size,
					"Reward_credits",
					Words.T($"{reward.Value} credits"),
					"To spend at the next market",
					Words.T($"You have {player.Credits}")
				);

			default:
				return CreateCard(
					size,
					"Reward_hull",
					Words.T($"{reward.Value} more maximum hull"),
					"Lasts for the whole run",
					Words.T($"You have {player.MaxHull}")
				);
		}
	}

	private static ItemCard CreateCard(Vector2 size, string picture, string title, string text, string note)
	{
		var card = new ItemCard(
			size,
			GD.Load<Texture2D>($"res://sprites/{picture}.png"),
			title
		);

		card.SetText(text, "");
		card.SetNote(note, UiStyle.Quiet);
		return card;
	}

	private static ItemCard CreateUpgrade(RunState.PlayerState player, int itemId, Vector2 size)
	{
		ItemData item = GameData.GetItem(itemId);
		var (first, second) = RunState.GetOffer(player, itemId);
		var card = new ItemCard(size, item.Icon, Words.T($"{item.ItemName} +{1}"), UiStyle.GetFrame(item));

		card.SetCategory("Upgrade", UiStyle.Good);
		card.SetText(
			Words.T($"{ItemUpgrades.Get(item, first).Name} or {ItemUpgrades.Get(item, second).Name}"),
			"For all you have, also later ones"
		);
		card.SetNote(FightInput.Adapt("Click to look at both"), UiStyle.Good);
		return card;
	}

	private void Pick(int index, int choice = 0)
	{
		Sounds.Play(Sound.Reward);

		_pageButton.Disabled = true;

		// Shows which one it was
		foreach (ItemCard card in _cards.Values)
			card.SetAvailable(false);

		// It is on another page when that has changed behind the choice of an upgrade
		if (_cards.TryGetValue(index, out ItemCard taken))
			taken.SetNote("✔ You take this", UiStyle.Good);

		_run.PickReward(index, choice);
		_run.FinishHere();
	}

	private void RefreshWaiting()
	{
		_waitingLabel.Text = _run.DescribeWaiting(Seats.IdOf(this), "are done");
	}
}
