using Godot;

// The own ship from above, with everything that is on its mounts. For screens
// where it can change, such as the market.
public partial class ShipLayout : Control
{
	private const float TextGap = 24f;

	// A destroyed ship
	private static readonly Color WreckColor = new(0.45f, 0.35f, 0.35f, 0.55f);

	// This much of the width is for the ship, the rest for what is written next to it
	private const float PicturePart = 0.42f;

	private static readonly Color EmptyColor = new(0.6f, 0.75f, 0.95f, 0.75f);
	private const int LetterSize = 22;

	public void ShowShip(RunState.PlayerState player, Color playerColor)
	{
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		ShipData ship = GameData.GetShip(player.ShipId);

		AddPicture(player, ship, playerColor);
		AddTexts(player, ship);
	}

	private void AddPicture(RunState.PlayerState player, ShipData ship, Color playerColor)
	{
		AddChild(CreatePicture(player, ship, playerColor, new Vector2(Size.X * PicturePart, Size.Y)));
	}

	// In the middle of the room. Mounts that are left out stay empty, for whoever puts
	// something else there.
	public static Sprite2D CreatePicture(
		RunState.PlayerState player,
		ShipData ship,
		Color playerColor,
		Vector2 room,
		System.Func<SlotType, bool> leavesOut = null)
	{
		Node preview = ship.ShipScenePreview.Instantiate();

		// Only the picture with its mounts. The rest of it is a body that could
		// drift away.
		var picture = preview.GetNode<Sprite2D>("Sprite2D");

		preview.RemoveChild(picture);
		preview.Free();

		Vector2 size = picture.Texture.GetSize();
		Sprite2D outline = UiStyle.CreateOutline(
			picture.Texture,
			player.HasShip ? playerColor : playerColor.Darkened(0.6f)
		);

		outline.ShowBehindParent = true;
		picture.AddChild(outline);
		picture.Position = room / 2f;
		picture.Scale = Vector2.One * Mathf.Min(1f, Mathf.Min(room.X / size.X, room.Y / size.Y));
		picture.Modulate = player.HasShip ? Colors.White : WreckColor;

		var mounts = RunState.GetMounts(player);

		foreach (Node node in picture.FindChildren("*", "Node2D", true, false))
		{
			if (node is not GunMountScript mount ||
				!mounts.TryGetValue(mount.MountId, out SlotType type) ||
				leavesOut?.Invoke(type) == true)
			{
				continue;
			}

			if (player.Equipped.TryGetValue(mount.MountId, out int itemId) &&
				GameData.GetItem(itemId) is WeaponData weapon)
			{
				mount.AddChild(weapon.PreviewScene.Instantiate());
			}
			else
			{
				mount.AddChild(CreateLetter(UiStyle.GetShortName(type)));
			}
		}

		return picture;
	}

	// Which size fits on a mount that is still empty
	private static Label CreateLetter(string text)
	{
		var label = new Label
		{
			Text = text,
			Size = Vector2.One * 40f,
			Position = Vector2.One * -20f,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};

		label.AddThemeFontSizeOverride("font_size", LetterSize);
		UiStyle.SetTextColor(label, EmptyColor);
		return label;
	}

	private void AddTexts(RunState.PlayerState player, ShipData ship)
	{
		var texts = new VBoxContainer
		{
			Position = new Vector2(Size.X * PicturePart + TextGap, 0f),
			Size = new Vector2(Size.X * (1f - PicturePart) - TextGap, Size.Y),
			Alignment = BoxContainer.AlignmentMode.Center
		};

		AddChild(texts);
		AddText(texts, ship.ShipName, 22, Colors.White);

		if (!player.HasShip)
		{
			AddText(texts, "Destroyed", 16, UiStyle.Bad);
			AddText(texts, "Buy a new ship on the left. It is empty and comes with credits, or has your old items.", 14, UiStyle.Quiet);
			return;
		}

		AddText(texts, Words.T($"Hull {player.Hull}/{player.MaxHull}"), 16, UiStyle.Hull.Lightened(0.25f));
		AddText(texts, Words.T($"Armor {player.Armor}/{RunState.GetMaxArmor(player)}"), 16, UiStyle.Armor);
		AddText(texts, ship.Description, 14, UiStyle.Quiet);
	}

	private static void AddText(VBoxContainer list, string text, int size, Color color)
	{
		var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };

		label.AddThemeFontSizeOverride("font_size", size);
		UiStyle.SetTextColor(label, color);
		list.AddChild(label);
	}
}
