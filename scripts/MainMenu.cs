using Godot;

// The first page of the game. Everything about playing with others is behind
// Multiplayer, see MultiplayerPage.
public partial class MainMenu : Control
{
	private NetworkManager _network;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");

		Backdrop.Tint = Sectors.GetColor(0);
		News.ShowNew(this);
	}

	private void OnSoloPressed()
	{
		_network.PlayAlone(Settings.PlayerName);
	}

	private void OnMultiplayerPressed()
	{
		GetTree().ChangeSceneToFile(NetworkManager.MultiplayerScene);
	}

	private void OnLogbookPressed()
	{
		Logbook.Open(this);
	}

	private void OnOptionsPressed()
	{
		OptionsMenu.Open(this);
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
