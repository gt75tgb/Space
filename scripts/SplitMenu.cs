using System.Collections.Generic;
using System.Linq;
using Godot;

// Where everybody who plays at this PC takes a place with their own controller, and what they play.
// There is only one cursor here, which any mouse or controller moves.
public partial class SplitMenu : RunChoices
{
	private static readonly Rect2 PartyPlace = new(24f, 120f, 360f, 376f);
	private const float RowHeight = 74f;
	private const float RowGap = 7f;

	// One place. It is always there, also when nobody has it.
	private sealed record Row(ColorRect Mark, LineEdit Name, Label State, Button Leave);

	private readonly Dictionary<long, Row> _rows = new();

	public override void _Ready()
	{
		base._Ready();
		BuildParty();

		Gamepad.Joining = OnButton;
		Input.JoyConnectionChanged += OnConnectionChanged;

		// Whoever was in the last run doesn't have to come again
		foreach (Seat seat in Seats.All.Where(seat => !IsConnected(seat.Device)))
			seat.Device = -1;

		Lobby.SendLocalFaction();
		Refresh();
	}

	public override void _ExitTree()
	{
		base._ExitTree();
		Gamepad.Joining = null;
		Input.JoyConnectionChanged -= OnConnectionChanged;
	}

	protected override void ShowShip()
	{
	}

	// =========================
	// THE PLACES
	// =========================

	// What somebody was called there the last time
	public static string GetName(long place)
	{
		string name = Settings.GetSeatName(place);

		return name != "" ? name : Words.T($"Player {place}");
	}

	private void BuildParty()
	{
		var panel = new Panel { Position = PartyPlace.Position, Size = PartyPlace.Size };

		AddChild(panel);

		Label title = Popup.CreateLabel("Players", 16, UiStyle.Quiet);

		title.Position = new Vector2(16f, 10f);
		panel.AddChild(title);

		for (int place = 1; place <= Seats.Most; place++)
			_rows[place] = BuildRow(panel, place, 42f + (RowHeight + RowGap) * (place - 1));
	}

	private Row BuildRow(Control panel, long place, float top)
	{
		var mark = new ColorRect { Position = new Vector2(16f, top), Size = new Vector2(6f, RowHeight), MouseFilter = MouseFilterEnum.Ignore };
		var name = new LineEdit
		{
			Position = new Vector2(34f, top + 2f),
			Size = new Vector2(200f, 38f),
			MaxLength = NetworkManager.MaxNameLength,
			TooltipText = "The name of this player",
			AutoTranslateMode = AutoTranslateModeEnum.Disabled
		};
		var leave = new Button
		{
			Text = "Remove",
			Position = new Vector2(244f, top + 2f),
			Size = new Vector2(100f, 38f),
			TooltipText = "Give this place back"
		};
		Label state = Popup.CreateLabel("", 14, UiStyle.Quiet);

		state.Size = new Vector2(310f, 24f);

		name.TextSubmitted += text => Rename(place, text);
		name.FocusExited += () => Rename(place, name.Text);
		leave.Pressed += () => Leave(Seats.Find(place));

		foreach (Control part in new Control[] { mark, name, leave, state })
			panel.AddChild(part);

		return new Row(mark, name, state, leave);
	}

	private static bool IsConnected(int device) =>
		Gamepad.IsChecking || Input.GetConnectedJoypads().Contains(device);

	// True when nothing else may hear about it
	private bool OnButton(int device, JoyButton button)
	{
		Seat seat = Seats.All.FirstOrDefault(seat => seat.Device == device);

		if (seat == null)
			return button is JoyButton.A or JoyButton.Start && TryJoin(device);

		// Everywhere else it goes back, and that would end the game for the others too
		if (button != JoyButton.B || IsCovered)
			return false;

		Leave(seat);
		return true;
	}

	// Something in front of this page has to be closed first
	private bool IsCovered =>
		GetNode<PauseMenu>("/root/PauseMenu").IsOpen ||
		new PadTargets(GetViewport()).OpenList != null ||
		GetTree().GetNodesInGroup(PopupRoom.Group).OfType<Control>().Any(room => room.IsVisibleInTree());

	private bool TryJoin(int device)
	{
		// Somebody whose controller was gone
		if (Seats.All.FirstOrDefault(seat => seat.Device < 0) is { } lost)
		{
			lost.Device = device;
			Refresh();
		}
		else if (Seats.All.Count < Seats.Most)
		{
			long place = Enumerable.Range(1, Seats.Most).First(place => Seats.Find(place) == null);
			Seat seat = Seats.Add(Seats.FindFreeName(GetName(place), null), device);

			Lobby.AddSeat(seat);

			// Only the first one has a faction, because the XP are for this PC and not for a person
			Lobby.SendLocalFaction();
		}
		else
			return false;

		Sounds.Play(Sound.Ready);
		return true;
	}

	private void Leave(Seat seat)
	{
		if (seat == null)
			return;

		Seats.Remove(seat);
		Lobby.RemoveSeat(seat.Id);
		Sounds.Play(Sound.PopupClose);
	}

	private void Rename(long place, string text)
	{
		string name = NetworkManager.CleanName(text);

		if (Seats.Find(place) is not { } seat || name == seat.Name)
			return;

		if (name != "")
		{
			Settings.SetSeatName(place, name);
			Lobby.RenameSeat(seat, name);
		}

		_rows[place].Name.Text = seat.Name;
	}

	private void OnConnectionChanged(long device, bool isConnected)
	{
		if (isConnected || Seats.All.FirstOrDefault(seat => seat.Device == device) is not { } seat)
			return;

		seat.Device = -1;
		Refresh();
	}

	// =========================
	// THE PAGE
	// =========================

	protected override void Refresh()
	{
		base.Refresh();

		if (_rows.Count == 0)
			return;

		foreach (var (place, row) in _rows)
		{
			Seat seat = Seats.Find(place);

			row.Mark.Color = seat != null ? Seats.GetColor(this, seat) : new Color(UiStyle.Quiet, 0.25f);
			// Below the name, and in the middle without one
			row.State.Position = new Vector2(34f, row.Mark.Position.Y + (seat != null ? 46f : 24f));
			row.Name.Visible = row.Leave.Visible = seat != null;
			row.State.Text = seat == null
				? Words.T($"Free: press {PadSigns.GetName(JoyButton.A)} on a controller")
				: seat.Device < 0
				? "The controller is gone. Press a button on one"
				: Words.T($"Controller {seat.Device + 1}");
			UiStyle.SetTextColor(row.State, seat is { Device: < 0 } ? UiStyle.Bad : UiStyle.Quiet);

			if (seat != null && !row.Name.HasFocus())
				row.Name.Text = seat.Name;
		}

		bool hasFaction = Progress.PickedFaction != Faction.None;
		bool isEnough = Seats.All.Count >= 2 && Seats.All.All(seat => seat.Device >= 0);

		StartButton.Disabled = ResumeButton.Disabled = !hasFaction || !isEnough;
		HintLabel.Text = !isEnough ? "Everybody needs a controller, and at least two have to be there"
			: !hasFaction ? "Pick a faction first"
			: "";
	}

	// The host only starts when everybody is ready, and here that is one button for all
	private static void SetReady(LobbyManager lobby, bool isReady) => Seats.ForAll(_ => lobby.SetLocalReady(isReady));

	private void OnStartButtonPressed()
	{
		SetReady(Lobby, true);

		using (Seats.As(Seats.First))
			Runs.StartLoadout();
	}

	private void OnResumeButtonPressed()
	{
		SetReady(Lobby, true);

		if (Runs.ResumeRun())
			return;

		SetReady(Lobby, false);
		HintLabel.Text = "Nobody here has a ship in that run";
	}

	private void OnBackButtonPressed()
	{
		Network.LeaveGame();
	}
}
