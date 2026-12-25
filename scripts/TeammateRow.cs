using System.Collections.Generic;
using System.Linq;
using Godot;

// The other players with their credits, and a button to give them some of your
// own. Keeps itself up to date. Used in markets and after fights.
public partial class TeammateRow : HBoxContainer
{
	private const float PanelHeight = 62f;

	// Only room for the number
	private const float NarrowPanel = 180f;

	[Export]
	public float PanelWidth = 208f;

	// Only visible when there is somebody
	[Export]
	public Label Title;

	private RunManager _run;

	// Kept up to date without building them again, because that could swallow
	// a click
	private readonly Dictionary<long, (Label Label, Button Button)> _teammates = new();

	public override void _Ready()
	{
		_run = GetNode<RunManager>("/root/RunManager");
		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
	}

	private void Refresh()
	{
		// Can still be called once after the screen is closed
		if (!IsInsideTree())
			return;

		long ownId = Multiplayer.GetUniqueId();
		long[] others = _run.State.Players.Keys.Where(id => id != ownId).ToArray();

		// Somebody has left
		if (!others.ToHashSet().SetEquals(_teammates.Keys))
			Rebuild(others);

		Title.Visible = others.Length > 0;

		int credits = _run.State.Players[ownId].Credits;

		foreach (var pair in _teammates)
		{
			RunState.PlayerState player = _run.State.Players[pair.Key];

			pair.Value.Label.Text =
				player.Name + (player.HasShip ? "" : Words.T(" (no ship)")) + Words.T($"\n{player.Credits}{(PanelWidth < NarrowPanel ? "" : " credits")}");
			pair.Value.Button.Disabled = credits <= 0;
		}
	}

	private void Rebuild(long[] others)
	{
		_teammates.Clear();

		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		foreach (long id in others)
			AddTeammate(id);
	}

	private void AddTeammate(long id)
	{
		var panel = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, PanelHeight) };
		var row = new HBoxContainer();
		var label = new Label
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			ClipText = true
		};
		var button = new Button
		{
			Text = $"+{RunState.SendAmount}",
			TooltipText = Words.T($"Give {RunState.SendAmount} of your credits"),
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};

		label.AddThemeFontSizeOverride("font_size", 14);
		UiStyle.SetTextColor(label, UiStyle.GetPlayerColor(_run.State.Players.Keys, id));
		button.Pressed += () =>
		{
			Sounds.Play(Sound.Sell);
			_run.SendCredits(id);
		};
		row.AddChild(label);
		row.AddChild(button);
		panel.AddChild(row);
		AddChild(panel);
		_teammates[id] = (label, button);
	}
}
