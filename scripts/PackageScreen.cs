using System.Collections.Generic;
using System.Linq;
using Godot;

// In an arena everybody picks a package here: before the first wave, and after every one.
// The last wave stands still behind it. What is on the ship can also be changed, because
// there are no markets for that.
public partial class PackageScreen : Control
{
	private static readonly Vector2 ScreenSize = new(1152f, 648f);
	private static readonly Vector2 GearPlace = FightInput.IsTouch ? SheetView.GearPlace : new Vector2(688f, 62f);

	private const float LeftSide = 24f;
	private const float LeftWidth = 642f;
	private static readonly float ListTop = FightInput.IsTouch ? 82f : 118f;
	private const float ListHeight = 422f;
	private const float Gap = 10f;

	private LobbyManager _lobby;
	private RunManager _run;
	private GridContainer _list;
	private Label _waitingLabel;
	private Button _goButton;
	private Button _endButton;
	private GearPanel _gear;

	private readonly List<PackageCard> _cards = new();

	// What the cards were last built from
	private string _shown;

	// How much should be in the storage after the package that was picked here, -1 when none was
	private int _storedAfter = -1;
	private bool _isEndSure;

	private RunState.PlayerState Player => _run.State.Players[Seats.IdOf(this)];

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");

		SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
		OffsetLeft = -ScreenSize.X / 2f;
		OffsetRight = ScreenSize.X / 2f;
		OffsetTop = -ScreenSize.Y / 2f;
		OffsetBottom = ScreenSize.Y / 2f;
		MouseFilter = MouseFilterEnum.Ignore;

		// A sheet of its own on the frozen fight, because the texts are made for one. The first
		// packages come before any fight.
		if (!UiLook.IsPlain && GetTree().CurrentScene is Run { Encounter: not null })
			AddChild(new Panel { Position = new Vector2(8f, 8f), Size = ScreenSize - new Vector2(16f, 16f), MouseFilter = MouseFilterEnum.Ignore });

		RunState state = _run.State;
		bool isAfterBoss = state.CurrentNode == null && state.Wave > 0;

		AddText(
			state.Wave == 0
				? "Pick a package to start with"
				: state.Wave == RunState.WavesToWin
				? "You have won the arena!"
				: Words.T($"Wave {state.Wave} is beaten!"),
			32,
			Colors.White,
			FightInput.IsTouch ? 10f : 24f
		);
		AddText(
			state.Wave == 0
				? Words.T($"Every wave is a hard one. {RunState.WavesToWin} of them win the arena")
				: isAfterBoss
				? "You are repaired, and these are worth twice as much. Next: a new place"
				: Words.T($"All ammo is full again. Pick one before wave {state.Wave + 1}"),
			15,
			UiStyle.Quiet,
			FightInput.IsTouch ? 54f : 76f
		);

		_list = new GridContainer
		{
			Position = new Vector2(LeftSide, ListTop),
			Size = new Vector2(LeftWidth, ListHeight),
			Columns = 2
		};
		_list.AddThemeConstantOverride("h_separation", (int)Gap);
		_list.AddThemeConstantOverride("v_separation", (int)Gap);
		AddChild(_list);

		_waitingLabel = AddText("", 14, UiStyle.Quiet, FightInput.IsTouch ? 507f : 550f);

		// A phone finds these two by their name and shows them on the side
		_goButton = AddButton("GoButton", new Rect2(LeftSide + LeftWidth / 2f - 130f, 582f, 260f, 44f));
		_goButton.Text = Words.T($"Start wave {state.Wave + 1}");
		_goButton.Pressed += GoOn;
		_endButton = AddButton("EndButton", new Rect2(LeftSide, 588f, 180f, 34f));
		_endButton.AddThemeFontSizeOverride("font_size", 13);
		_endButton.Pressed += OnEndPressed;

		_gear = new GearPanel(OpenOwned, false) { Position = GearPlace };
		AddChild(_gear);

		_run.RunChanged += Refresh;
		_lobby.LobbyUpdated += RefreshWaiting;
		Refresh();
		RefreshWaiting();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
		_lobby.LobbyUpdated -= RefreshWaiting;
	}

	private Label AddText(string text, int size, Color color, float top)
	{
		Label label = Popup.CreateLabel(text, size, color);

		label.HorizontalAlignment = HorizontalAlignment.Center;
		label.Position = new Vector2(LeftSide, top);
		label.Size = new Vector2(LeftWidth, size * 1.4f);
		AddChild(label);
		return label;
	}

	private Button AddButton(string name, Rect2 place)
	{
		var button = new Button
		{
			Name = name,
			Position = place.Position,
			Size = place.Size,
			Visible = false,
			FocusMode = FocusModeEnum.None
		};

		AddChild(button);
		return button;
	}

	// Also called when the others pick something
	private void Refresh()
	{
		if (!IsInsideTree() || !_run.State.Players.ContainsKey(Seats.IdOf(this)))
			return;

		RunState.PlayerState player = Player;
		string current = $"{player.ShipId}|{player.HasLargeMount}|{player.Hull}|{player.Armor}|{player.MaxHull}|" +
			$"{string.Join(",", player.Equipped)}|{string.Join(",", player.Storage)}|{AugmentTexts.GetSign(player)}|{player.Packages.Count}|{Words.Language}";

		// Replacing the buttons could swallow a click
		if (current == _shown)
			return;

		_shown = current;
		_gear.ShowPlayer(
			player,
			UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
			_run.State.Depth,
			_run.State.Unlocks
		);

		if (player.Packages.Count > 0)
			ShowPackages(player);
		else
			FinishPick(player);
	}

	private void ShowPackages(RunState.PlayerState player)
	{
		foreach (PackageCard card in _cards)
		{
			_list.RemoveChild(card);
			card.QueueFree();
		}

		_cards.Clear();

		for (int i = 0; i < player.Packages.Count; i++)
		{
			int index = i;
			var card = new PackageCard(player.Packages[i], player);

			card.Pressed += () => AskPlaces(index, new List<int>());
			_cards.Add(card);
			_list.AddChild(card);
		}
	}

	// One question after the other for the items and augments of a package. Nothing is taken before the
	// last answer.
	private void AskPlaces(int index, List<int> places)
	{
		RunState state = _run.State;
		long id = Seats.IdOf(this);

		if (_storedAfter >= 0 || index >= Player.Packages.Count)
			return;

		Package package = Player.Packages[index];

		foreach (Reward part in RunState.GetPlaced(package).Skip(places.Count))
		{
			// With the items before it, and on the new ship when there is one
			RunState.PlayerState player = state.PreviewPackage(id, index, places);

			Color color = UiStyle.GetPlayerColor(state.Players.Keys, id);

			void Answer(int place) => AskPlaces(index, places.Append(place).ToList());

			if (part.Kind == RewardKind.Augment)
			{
				AugmentPicker.OpenPlace(this, player, color, (Augment)part.Value, Answer);
				return;
			}

			if (MountPicker.IsNeeded(player, part.Value))
			{
				MountPicker.Open(this, player, color, part.Value, Answer);
				return;
			}

			places.Add(0);
		}

		Pick(index, places);
	}

	private void Pick(int index, List<int> places)
	{
		// Another ship may have no room for something, and nobody was asked about that
		bool hasShip = Player.Packages[index].Parts.Any(part => part.Kind == RewardKind.Ship);

		Sounds.Play(Sound.Reward);
		_storedAfter = hasShip
			? Player.Storage.Count
			: _run.State.PreviewPackage(Seats.IdOf(this), index, places).Storage.Count;

		for (int i = 0; i < _cards.Count; i++)
			_cards[i].ShowPicked(i == index);

		_run.PickPackage(index, places);
	}

	// The host has put everything on the ship. When something had no room that the player
	// wasn't asked about, they may want to swap it before the next wave.
	private void FinishPick(RunState.PlayerState player)
	{
		if (_lobby.IsReady(Seats.IdOf(this)) || _goButton.Visible)
			return;

		if (_storedAfter >= 0 && player.Storage.Count <= _storedAfter)
		{
			// Not in the middle of the message that has brought this
			Callable.From(GoOn).CallDeferred();
			return;
		}

		_goButton.Visible = true;
		RefreshWaiting();
	}

	private void GoOn()
	{
		if (!IsInsideTree())
			return;

		_goButton.Visible = true;
		_goButton.Disabled = true;

		// Also reached without a click
		using (Seats.As(Seats.Of(this)))
			_lobby.SetLocalReady(true);
	}

	// =========================
	// WHAT YOU HAVE
	// =========================

	private void OpenOwned(GearPanel.Selection place)
	{
		if (GearPanel.GetItem(Player, place) is not int itemId)
			return;

		ItemData item = GameData.GetItem(itemId);
		var actions = new List<PopupAction>();

		if (place.IsStored)
		{
			actions.Add(RunState.GetMounts(Player).Values.Contains(item.SlotType)
				? new PopupAction("Put on the ship", () => PutOnShip(itemId), true, Sound.Equip)
				: new PopupAction("Doesn't fit your ship", null, false));
		}
		else if (!RunState.IsBuiltIn(itemId))
		{
			actions.Add(new PopupAction("Put in storage", () => _run.StoreItem(place.Index), true, Sound.Equip));
		}

		if (place.IsStored)
			ItemPopup.Open(this, itemId, GameData.GetShip(Player.ShipId), actions.ToArray());
		else
			ItemPopup.OpenMounted(this, _run, place.Index, actions.ToArray());
	}

	private void PutOnShip(int itemId)
	{
		if (!MountPicker.IsNeeded(Player, itemId))
		{
			_run.EquipStored(itemId);
			return;
		}

		MountPicker.Open(
			this,
			Player,
			UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
			itemId,
			place => _run.EquipStoredAt(itemId, place),
			false
		);
	}

	// =========================
	// GOING ON OR NOT
	// =========================

	// Needs a second click, like leaving the game
	private void OnEndPressed()
	{
		if (_isEndSure)
			_run.EndArena();

		_isEndSure = true;
		RefreshWaiting();
	}

	private void RefreshWaiting()
	{
		if (!IsInsideTree())
			return;

		int ready = _lobby.Players.Values.Count(player => player.Ready);

		_endButton.Visible = _run.State?.HasWonArena == true && _lobby.IsLeading(Seats.IdOf(this));
		_endButton.Text = _isEndSure ? "Sure? You keep the win" : "End the arena here";

		_waitingLabel.Text = _goButton.Visible && !_goButton.Disabled
			? FightInput.Adapt("Not everything fits on your ship. Click on your items to swap them")
			: Seats.IsSplit && _cards.Count > 0
			? Words.T($"{ready} of {_lobby.Players.Count} players are done  ·  {PadSigns.GetName(JoyButton.X)} explains a package")
			: _lobby.Players.Count > 1
			? Words.T($"{ready} of {_lobby.Players.Count} players are done")
			: "";
	}
}
