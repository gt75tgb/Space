using System.Linq;
using Godot;

// Where invaders wait while the party buys its first equipment. Says how invading works,
// because nobody has flown an enemy before.
public partial class InvaderRoom : Control
{
	private static readonly (string Kind, string Text)[] Lines =
	{
		("gunship", "Before every fight you buy an enemy to fly, and more that help you. You pay with a part of the threat that the fight has anyway."),
		("lancer", "It is as fast, as tough and as strong as always. You only decide where it goes and when it attacks. Hold the trigger, and it warns, fires and rests like the others."),
		("splitter", "When yours is destroyed, take over any other enemy after five seconds. You can also leave one that you don't like."),
		("carrier", "Between fights you watch what the party buys. You win when none of their ships is left.")
	};

	private LobbyManager _lobby;
	private Label _party;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");

		Label title = AddText("You are an invader", 34, Colors.White, new Rect2(176f, 60f, 800f, 48f));

		title.Name = "TitleLabel";
		title.HorizontalAlignment = HorizontalAlignment.Center;

		for (int i = 0; i < Lines.Length; i++)
		{
			float top = 138f + i * 96f;
			Texture2D picture = GameData.GetEnemy(Effects.Load($"res://enemies/{Lines[i].Kind}.tscn")).Picture;
			PanelContainer frame = UiStyle.CreatePicture(picture, 64f);

			frame.Position = new Vector2(196f, top);
			AddChild(frame);
			AddText(FightInput.Adapt(Lines[i].Text), 16, Colors.White, new Rect2(290f, top - 4f, 670f, 76f));
		}

		_party = AddText("", 15, UiStyle.Quiet, new Rect2(176f, 540f, 800f, 26f));
		_party.HorizontalAlignment = HorizontalAlignment.Center;
		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public override void _ExitTree() => _lobby.LobbyUpdated -= Refresh;

	private Label AddText(string text, int size, Color color, Rect2 place)
	{
		Label label = Popup.CreateLabel(text, size, color);

		// Before the size, or a long text makes it wider
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.Position = place.Position;
		label.Size = place.Size;
		label.VerticalAlignment = VerticalAlignment.Center;
		AddChild(label);
		return label;
	}

	private void Refresh()
	{
		_party.Text = Words.T($"The party buys its equipment. {_lobby.Party.Count(player => player.Ready)} of {_lobby.Party.Count()} are ready");
	}
}
