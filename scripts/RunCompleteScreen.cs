using System.Linq;
using Godot;

// Shown after the boss is beaten or the whole party is destroyed.
public partial class RunCompleteScreen : Control
{
	private LobbyManager _lobby;
	private RunManager _run;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");

		GetNode<Label>("TitleLabel").Text = _run.State.IsWon ? "Run complete!" : "Run over";
		GetNode<Label>("DetailLabel").Text = _run.State.IsWon
			? $"{GameData.GetEncounter(_run.State.EncounterId).EncounterName} is destroyed, " +
				$"after {_run.State.Depth + 1} stops"
			: $"The party was destroyed at {Sectors.DescribeStop(_run.State.Depth)}, in {Sectors.GetName(_run.State.Sector).ToLower()}";

		GetNode<Label>("DetailLabel").Text += $"\n{_run.State.Rules.Name}";

		if (_run.OpenedLevel is { } level)
		{
			var (name, text) = RunRules.Levels[level - 1];
			GetNode<Label>("DetailLabel").Text += $". NG+{level} is open now: {name}. {text}";
		}

		ShowTable();
		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= Refresh;
	}

	private void ShowTable()
	{
		var players = _run.State.Players;

		AddCell("", UiStyle.Quiet);
		AddCell("Damage dealt", UiStyle.Quiet);
		AddCell("Enemies destroyed", UiStyle.Quiet);
		AddCell("Ship", UiStyle.Quiet);

		foreach (var pair in players.OrderByDescending(pair => pair.Value.DamageDealt))
		{
			RunState.PlayerState player = pair.Value;

			AddCell(player.Name, UiStyle.GetPlayerColor(players.Keys, pair.Key));
			AddCell($"{player.DamageDealt:0}", Colors.White);
			AddCell(player.EnemiesDestroyed.ToString(), Colors.White);
			AddCell(
				player.HasShip ? $"{player.Hull} of {player.MaxHull} hull" : "Destroyed",
				player.HasShip ? UiStyle.Good : UiStyle.Bad
			);
		}
	}

	private void AddCell(string text, Color color)
	{
		GetNode<GridContainer>("Center/Panel/Table").AddChild(new Label
		{
			Text = text,
			Modulate = color
		});
	}

	// Also called when the leader leaves and somebody else takes over
	private void Refresh()
	{
		GetNode<Button>("LobbyButton").Visible = _lobby.IsLeader;
		GetNode<Label>("WaitingLabel").Visible = !_lobby.IsLeader;
	}

	private void OnLobbyButtonPressed()
	{
		_run.ReturnToLobby();
	}
}
