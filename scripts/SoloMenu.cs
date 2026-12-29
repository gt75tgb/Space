using Godot;

// What somebody who plays alone chooses before a run. It is a lobby with one player in it,
// but nobody has to know that: there is no party, no address and nothing to be ready for.
public partial class SoloMenu : RunChoices
{
	public override void _Ready()
	{
		base._Ready();

		Lobby.SendLocalShip();
		Lobby.SendLocalFaction();
		Refresh();
	}

	protected override void Refresh()
	{
		base.Refresh();

		bool hasFaction = Progress.PickedFaction != Faction.None;

		StartButton.Disabled = !hasFaction;
		ResumeButton.Disabled = !hasFaction;
		HintLabel.Text = hasFaction ? "" : "Pick a faction first";
	}

	protected override void ShowShip()
	{
		var button = GetNode<Button>("ShipButton");

		button.Visible = LobbyManager.CanChooseShip;
		button.Text = Words.T($"Ship: {Seats.First.Ship.ShipName} (click to change)");
	}

	private void OnStartButtonPressed()
	{
		// The host only starts when everybody is ready, and here that is only us
		Lobby.SetLocalReady(true);
		Runs.StartLoadout();
	}

	private void OnResumeButtonPressed()
	{
		Lobby.SetLocalReady(true);

		if (Runs.ResumeRun())
			return;

		Lobby.SetLocalReady(false);
		HintLabel.Text = "You have no ship in that run";
	}

	private void OnBackButtonPressed()
	{
		Network.LeaveGame();
	}
}
