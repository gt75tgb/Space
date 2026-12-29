using System.Collections.Generic;
using System.Linq;
using Godot;

// Something happens, and the leader decides what to do about it. The others
// click to suggest. Then everyone reads what came out of it, or the next page.
public partial class EventScreen : Control
{
	private const float ChoiceWidth = 560f;
	private const float ChoiceHeight = 58f;

	// With more than this many they are smaller and wider, with everything in one line, so
	// that all of them fit into this height
	private const int NormalChoices = 4;
	private const float SmallChoiceWidth = 760f;
	private const float SmallChoiceHeight = 40f;
	private const float ChoicesHeight = 275f;

	private const float PictureSize = 120f;
	private static readonly Vector2 PicturePlace = new(92f, 168f);

	// Short texts start here. Longer ones begin further up and end above the choices,
	// and the title moves with them.
	private const float TextTop = 170f;
	private const float TextBottom = 300f;
	private const float TitleAbove = 58f;

	// From this many lines on a text is easier to read from the left and a bit smaller
	private const int LongText = 6;
	private const int LongFontSize = 15;

	private LobbyManager _lobby;
	private RunManager _run;
	private Label _text;
	private VBoxContainer _choiceList;
	private Button _continueButton;
	private Label _waitingLabel;

	private bool _hasHeardResult;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");
		_text = GetNode<Label>("TextLabel");
		_choiceList = GetNode<VBoxContainer>("ChoiceList");
		_continueButton = GetNode<Button>("ContinueButton");
		_waitingLabel = GetNode<Label>("WaitingLabel");

		if (GameData.GetEvent(_run.State.EventId).Picture is { } picture)
		{
			PanelContainer panel = UiStyle.CreatePicture(picture, PictureSize);

			panel.Position = PicturePlace;
			AddChild(panel);
		}

		// Was done here before the connection was lost
		_continueButton.Disabled = _run.HasFinishedHere(Seats.IdOf(this));

		// Nothing happens a second time for whoever only comes back
		_hasHeardResult = _run.IsBack(Seats.IdOf(this));

		if (!_run.IsBack(Seats.IdOf(this)))
			Sounds.Play(Sound.EventOpens);

		_run.RunChanged += Refresh;
		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
		_lobby.LobbyUpdated -= Refresh;
	}

	private void Refresh()
	{
		// The last one who is ready closes this screen, and then this still
		// gets called once
		if (!IsInsideTree())
			return;

		EventData data = GameData.GetEvent(_run.State.EventId);
		bool isDecided = _run.State.IsEventDecided;

		GetNode<Label>("TitleLabel").Text = data.EventName;
		_choiceList.Visible = !isDecided;
		_continueButton.Visible = isDecided;

		// In split screen it is the same page for everybody, one after the other
		if (Seats.IsSplit)
			_continueButton.Disabled = _run.HasFinishedHere(Seats.IdOf(this));

		if (isDecided)
			ShowResult();
		else
			ShowChoices(data);

		MakeRoomForText();
	}

	private void MakeRoomForText()
	{
		_text.RemoveThemeFontSizeOverride("font_size");

		bool isLong = _text.GetLineCount() >= LongText;

		if (isLong)
			_text.AddThemeFontSizeOverride("font_size", LongFontSize);

		_text.HorizontalAlignment = isLong ? HorizontalAlignment.Left : HorizontalAlignment.Center;

		float height = _text.GetMinimumSize().Y;
		float top = Mathf.Min(TextTop, TextBottom - height);
		Label title = GetNode<Label>("TitleLabel");

		_text.Position = new Vector2(_text.Position.X, top);
		_text.Size = new Vector2(_text.Size.X, height);
		title.Position = new Vector2(title.Position.X, Mathf.Min(top - TitleAbove, 100f));
	}

	private void ShowChoices(EventData data)
	{
		RunState state = _run.State;

		// What the last choice did comes before the next page
		_text.Text = state.EventNote == ""
			? data.GetDescription(state.EventPage)
			: Words.T($"{state.EventNote}\n\n{data.GetDescription(state.EventPage)}");
		_waitingLabel.Text = _lobby.IsLeading(Seats.IdOf(this))
			? "You decide for the party"
			: FightInput.Adapt("Click to suggest, the leader decides");

		// Hidden ones don't count for the width of the list, which they would until they are gone
		foreach (Control child in _choiceList.GetChildren().Cast<Control>())
		{
			child.Hide();
			child.QueueFree();
		}

		var buttons = new List<(EventChoiceData Choice, int Index, long PlayerId)>();
		// The only one of the forty-one that can't be found in a fight. Her name is read on
		// the second page.
		if (state.EventId == LostShips.ReadingEvent && state.EventPage == 1)
			Progress.AddFound(LostShips.MorningDebt);

		var choices = data.GetChoices(state.EventPage);

		for (int i = 0; i < choices.Count; i++)
		{
			long[] players = { 0 };

			// One button for everyone who could go
			if (choices[i].ForOnePlayer)
				players = state.Players.Where(pair => pair.Value.HasShip).Select(pair => pair.Key).ToArray();

			foreach (long id in players)
				buttons.Add((choices[i], i, id));
		}

		bool isSmall = buttons.Count > NormalChoices;
		float gap = _choiceList.GetThemeConstant("separation");
		float width = isSmall ? SmallChoiceWidth : ChoiceWidth;
		float height = isSmall
			? Mathf.Min(SmallChoiceHeight, (ChoicesHeight + gap) / buttons.Count - gap)
			: ChoiceHeight;

		_choiceList.Size = new Vector2(width, 0f);
		_choiceList.Position = new Vector2((Size.X - width) / 2f, _choiceList.Position.Y);

		foreach (var (choice, index, playerId) in buttons)
			AddChoice(choice, index, playerId, isSmall, new Vector2(width, height));
	}

	private void AddChoice(EventChoiceData choice, int index, long playerId, bool isSmall, Vector2 size)
	{
		RunState state = _run.State;

		// Say why something can't be chosen instead of only graying it out
		string problem = state.FindProblem(choice, playerId);

		string suggestedBy = string.Join(
			", ",
			_run.Suggestions
				.Where(pair =>
					pair.Value == _run.GetSuggestion(index, playerId) &&
					_lobby.Players.ContainsKey(pair.Key))
				.Select(pair => _lobby.Players[pair.Key].Name)
		);

		string text = Words.T(choice.Text);

		if (choice.ForOnePlayer && state.Players.Count > 1)
			text = Words.T($"{state.Players[playerId].Name:raw}: {text}");

		if (choice.FightChance is > 0f and < 1f)
			text += Words.T($"  ({choice.FightChance * 100f:0}%: a fight)");

		if (choice.FailChance > 0f)
			text += Words.T($"  ({choice.FailChance * 100f:0}%: it goes wrong)");

		string next = isSmall ? "   " : "\n";

		if (problem != null)
			text += Words.T($"{next}{(isSmall ? $"({problem})" : problem)}");
		else if (suggestedBy != "")
			text += Words.T($"{next}▲ {suggestedBy:raw}");

		var button = new Button
		{
			CustomMinimumSize = size,
			TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
			Text = text,
			Disabled = problem != null
		};

		button.AddThemeFontSizeOverride("font_size", isSmall ? 13 : 15);
		button.Pressed += () => _run.ChooseInEvent(index, playerId);
		_choiceList.AddChild(button);
	}

	private void ShowResult()
	{
		RunState state = _run.State;

		_text.Text = state.EventNote;

		RunState.PlayerState player = state.Players[Seats.IdOf(this)];

		if (player.EventItem >= 0)
			_text.Text += Words.T($"\n\nYou got: {GameData.GetItemName(player.EventItem)}");

		if (player.EventItem >= 0 && player.EventItemAugments.Count > 0)
			_text.Text += Words.T($"\nWith: {string.Join(", ", player.EventItemAugments.Select(augment => Words.T(AugmentTexts.GetName(augment))))}");

		ShowAugments(player);

		_waitingLabel.Text = _run.DescribeWaiting(Seats.IdOf(this), "ready");

		if (_hasHeardResult)
			return;

		_hasHeardResult = true;
		Sounds.Play(state.EventStartsFight || state.EventFailed ? Sound.EventBad : Sound.EventGood);
	}

	// One of three augments, on top of everything else
	private static readonly Vector2 AugmentPlace = new(90f, 426f);
	private static readonly Vector2 AugmentCardSize = new(316f, 112f);

	private VBoxContainer _augments;

	private void ShowAugments(RunState.PlayerState player)
	{
		_augments?.QueueFree();
		_augments = null;

		if (player.EventAugments.Count == 0)
			return;

		var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		Label title = Popup.CreateLabel("You also found augments. Pick one:", 16, UiStyle.Good);

		_augments = new VBoxContainer { Position = AugmentPlace };
		title.HorizontalAlignment = HorizontalAlignment.Center;
		row.AddThemeConstantOverride("separation", 12);
		_augments.AddThemeConstantOverride("separation", 8);
		_augments.AddChild(title);
		_augments.AddChild(row);
		AddChild(_augments);

		for (int i = 0; i < player.EventAugments.Count; i++)
		{
			int index = i;
			Augment augment = player.EventAugments[i];
			ItemCard card = ItemCard.ForNewAugment(AugmentCardSize, player, augment);

			card.Pressed += () => AugmentPicker.OpenPlace(
				this,
				_run.State.Players[Seats.IdOf(this)],
				UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this)),
				augment,
				place =>
				{
					Sounds.Play(Sound.Reward);
					_run.TakeEventAugment(index, place);
				}
			);
			row.AddChild(card);
		}
	}

	private void OnContinueButtonPressed()
	{
		_continueButton.Disabled = true;
		_run.FinishHere();
	}
}
