using System.Collections.Generic;
using System.Linq;
using Godot;

// Every ship of the party with what is on it, so that invaders know who they are up against.
public partial class PartyGear : VBoxContainer
{
	private const float PictureSize = 52f;
	private const float SlotSize = 27f;

	private readonly float _width;
	private RunManager _run;
	private string _shown;

	public PartyGear(float width)
	{
		_width = width;
	}

	// Godot creates one of these without arguments when it loads the script
	public PartyGear()
	{
	}

	public override void _Ready()
	{
		_run = GetNode<RunManager>("/root/RunManager");
		CustomMinimumSize = new Vector2(_width, 0f);
		MouseFilter = MouseFilterEnum.Ignore;
		AddThemeConstantOverride("separation", 8);
		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree() => _run.RunChanged -= Refresh;

	private void Refresh()
	{
		if (_run.State == null || !IsInsideTree())
			return;

		string current = string.Join("|", _run.State.Players.Values.Select(player =>
			$"{player.Name},{player.ShipId},{player.Hull},{player.Armor},{string.Join(",", player.Equipped)}")) + Words.Language;

		if (current == _shown)
			return;

		_shown = current;

		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		foreach (var (id, player) in _run.State.Players.OrderBy(pair => pair.Key))
			AddChild(CreateCard(player, UiStyle.GetPlayerColor(_run.State.Players.Keys, id)));
	}

	private Control CreateCard(RunState.PlayerState player, Color color)
	{
		var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
		var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
		var texts = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
		ShipData ship = GameData.GetShip(player.ShipId);

		panel.AddChild(rows);
		rows.AddThemeConstantOverride("separation", 5);
		rows.AddChild(head);
		head.AddThemeConstantOverride("separation", 10);
		head.AddChild(UiStyle.CreatePicture(ship.Icon, PictureSize));
		head.AddChild(texts);
		texts.AddThemeConstantOverride("separation", -2);

		Label name = Popup.CreateLabel(player.Name, 16, color);

		// Somebody can be called like a button
		name.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
		texts.AddChild(name);
		texts.AddChild(Popup.CreateLabel(
			player.HasShip
				? Words.T($"{ship.ShipName}  ·  {player.Hull} of {player.MaxHull} hull  ·  {player.Armor} armor")
				: "Their ship was destroyed",
			12,
			player.HasShip ? UiStyle.Quiet : UiStyle.Bad
		));

		if (!player.HasShip)
			return panel;

		var slots = new HFlowContainer
		{
			CustomMinimumSize = new Vector2(_width - 40f, 0f),
			MouseFilter = MouseFilterEnum.Ignore
		};

		slots.AddThemeConstantOverride("h_separation", 3);
		slots.AddThemeConstantOverride("v_separation", 3);
		rows.AddChild(slots);

		// Weapons first, the biggest ones at the front, and the same ones only once
		foreach (var group in player.Equipped.Values
			.GroupBy(itemId => GameData.GetItem(itemId).ItemId)
			.OrderBy(group => GameData.GetItem(group.Key) is WeaponData ? 0 : 1)
			.ThenByDescending(group => (int)GameData.GetItem(group.Key).SlotType))
		{
			var slot = new ItemSlot(SlotSize) { FocusMode = FocusModeEnum.None };

			slot.ShowItem(group.First(), "");
			slot.TooltipText = Words.T(GameData.GetItemName(group.First())) +
				(group.Count() > 1 ? $" ×{group.Count()}" : "") + $"\n{slot.TooltipText}";
			slots.AddChild(slot);
		}

		return panel;
	}
}
