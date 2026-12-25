using Godot;

// The first page of the game. Everything about playing with others is behind
// Multiplayer, see MultiplayerPage.
public partial class MainMenu : Control, ILooks
{
	private static readonly string[] Buttons = { "SoloButton", "MultiplayerButton", "LogbookButton", "OptionsButton", "QuitButton" };

	private NetworkManager _network;

	// What the scene says, in English
	private string[] _texts;

	public override void _Ready()
	{
		_network = GetNode<NetworkManager>("/root/NetworkManager");
		_texts = System.Array.ConvertAll(Buttons, name => GetNode<Button>(name).Text);

		Backdrop.Tint = Sectors.GetColor(0);

		if (!UiLook.IsPlain)
		{
			AddChild(new MenuArt());
			RefreshLook();
		}

		News.ShowNew(this);
	}

	// With the empty space in front of it a text isn't one that a button can translate itself
	public override void _Notification(int what)
	{
		if (what == NotificationTranslationChanged && _texts != null && !UiLook.IsPlain)
			RefreshLook();
	}

	// On a PC the buttons are on the left, and there is something to look at beside them
	public void RefreshLook()
	{
		var first = UiLook.IsLogbook ? new Rect2(64f, 262f, 330f, 54f) : new Rect2(44f, 252f, 320f, 56f);
		float step = first.Size.Y + (UiLook.IsLogbook ? 8f : 10f);

		GetNode<Label>("TitleLabel").Visible = false;
		GetNode<Backdrop>("../Backdrop").HasStars = UiLook.IsGunmetal;

		for (int i = 0; i < Buttons.Length; i++)
		{
			var button = GetNode<Button>(Buttons[i]);

			button.Position = first.Position + new Vector2(0f, step * i);
			button.Size = first.Size;
			button.Alignment = HorizontalAlignment.Left;
			button.Text = $"   {Words.T(_texts[i])}";
		}

		GetNode<Button>(Buttons[0]).ThemeTypeVariation = UiLook.IsGunmetal ? "MainButton" : "";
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
