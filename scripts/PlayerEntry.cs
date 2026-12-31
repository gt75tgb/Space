using Godot;

// One player in the lobby: their ship, name, and whether they are ready.
public partial class PlayerEntry : Button
{
	private const float EntryHeight = 62f;
	private const float PictureSize = 46f;
	private const float EmblemSize = 26f;

	public static Texture2D InvaderPicture => GameData.GetEnemy(Effects.Load("res://enemies/gunship.tscn")).Picture;

	public void Setup(
		LobbyManager.PlayerInfo player,
		bool isLeader,
		bool isYou,
		Color color,
		bool isInvader = false)
	{
		Text = "";
		CustomMinimumSize = new Vector2(0f, EntryHeight);

		var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
		margin.SetAnchorsPreset(LayoutPreset.FullRect);

		foreach (string side in new[] { "left", "top", "right", "bottom" })
			margin.AddThemeConstantOverride($"margin_{side}", 8);

		// The lines and edges of the PC looks need some room
		if (!UiLook.IsPlain)
		{
			margin.AddThemeConstantOverride("margin_left", 14);
			margin.AddThemeConstantOverride("margin_right", 16);
		}

		AddChild(margin);

		var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		row.AddThemeConstantOverride("separation", 12);
		margin.AddChild(row);

		ShipData ship = GameData.GetShip(player.ShipId);
		row.AddChild(UiStyle.CreatePicture(isInvader ? InvaderPicture : ship.Icon, PictureSize));

		AddText(row, (isLeader ? "♛ " : "") + player.Name + (isYou ? Words.T(" (you)") : ""), color)
			.SizeFlagsHorizontal = SizeFlags.ExpandFill;

		if (isInvader)
			AddText(row, Words.T("Invader"), UiStyle.Bad);

		// Who gets their XP
		if (player.Faction != Faction.None)
			row.AddChild(new FactionEmblem(player.Faction, EmblemSize));

		AddText(
			row,
			Words.T(player.Ready ? "Ready" : "Not ready"),
			player.Ready ? UiStyle.Good : UiStyle.Quiet
		);
	}

	private static Label AddText(HBoxContainer row, string text, Color color)
	{
		var label = new Label
		{
			Text = text,
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			MouseFilter = MouseFilterEnum.Ignore,

			// Somebody can be called like a button
			AutoTranslateMode = AutoTranslateModeEnum.Disabled
		};

		UiStyle.SetTextColor(label, color);
		row.AddChild(label);
		return label;
	}
}
