using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Shown after the boss is beaten or the whole party is destroyed.
public partial class RunCompleteScreen : Control
{
	private LobbyManager _lobby;
	private RunManager _run;

	// The one that gets the next cells
	private GridContainer _table;

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");

		GetNode<Label>("TitleLabel").Text = _run.State.IsWon ? "Run complete!" : "Run over";
		GetNode<Label>("DetailLabel").Text = _run.State.IsWon
			? Words.T($"{GameData.GetEncounter(_run.State.EncounterId).EncounterName} is destroyed, " +
				$"after {_run.State.Stop + 1} stops")
			: Words.T($"The party was destroyed at {Sectors.DescribeStop(_run.State.Stop)}, {Sectors.DescribePlace(_run.State.Depth)}");

		if (_run.State.IsArena)
			ShowArena();
		else if (_run.IsInvader(Seats.IdOf(this)))
			GetNode<Label>("TitleLabel").Text = _run.State.IsWon ? "The party got through" : "You stopped the party!";
		else
			GetNode<Label>("StoryLabel").Text = Endings.GetLastLine(_run.State);

		// So that it can be compared with what friends have done
		string daily = _run.State.IsDaily ? Words.T($"Daily run of {DailyRun.Describe(_run.State.DailyDate)}, ") : "";

		GetNode<Label>("DetailLabel").Text += $"\n{daily}{_run.State.Rules.Name}";

		if (_run.OpenedLevel is { } level)
		{
			var (name, text, _) = RunRules.Levels[level - 1];
			GetNode<Label>("DetailLabel").Text += Words.T($". NG+{level} is open now: {name}. {text}");
		}

		_table = GetNode<GridContainer>("Center/Tables/Panel/Table");
		ShowTable();

		if (_run.State.IsInvasion)
			ShowInvaders();

		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_lobby.LobbyUpdated -= Refresh;
	}

	private void ShowArena()
	{
		RunState state = _run.State;
		int beaten = state.BeatenWaves;
		string waves = beaten == 1 ? "1 wave" : Words.T($"{beaten} waves");
		string best = _run.HasNewBest
			? "a new record"
			: Words.T($"your best is {Progress.GetBestWave(state.Difficulty)}");

		GetNode<Label>("TitleLabel").Text = state.IsWon ? "Arena won!" : "The arena is over";
		GetNode<Label>("DetailLabel").Text = Words.T($"{waves} beaten, {best}");
	}

	private void ShowTable()
	{
		var players = _run.State.Players;
		Dictionary<long, string> titles = PickTitles(players);

		AddCell("", UiStyle.Quiet);

		foreach (Award award in Awards)
			AddCell(award.Column, UiStyle.Quiet);

		AddCell("Ship", UiStyle.Quiet);

		foreach (var pair in players.OrderByDescending(pair => pair.Value.DamageDealt))
		{
			RunState.PlayerState player = pair.Value;

			AddName(player.Name, UiStyle.GetPlayerColor(players.Keys, pair.Key), titles.GetValueOrDefault(pair.Key));

			foreach (Award award in Awards)
			{
				float value = award.Get(player);

				// The best one stands out, as long as there is somebody to be better than
				bool isBest = players.Count > 1 && value >= 1f && value >= players.Values.Max(award.Get);
				AddCell($"{value:0}", isBest ? UiStyle.Good : Colors.White);
			}

			AddCell(
				player.HasShip ? Words.T($"{player.Hull} of {player.MaxHull} hull") : "Destroyed",
				player.HasShip ? UiStyle.Good : UiStyle.Bad
			);
		}
	}

	// All who have invaded this run, also those who have left
	private void ShowInvaders()
	{
		RunState.InvaderState[] invaders = _run.State.AllInvaders.OrderByDescending(invader => invader.Damage).ToArray();

		if (invaders.Length == 0)
			return;

		string[] columns = { "", "Damage", "Ships destroyed", "Enemies flown", "Best enemy" };
		var panel = new PanelContainer();

		_table = new GridContainer { Columns = columns.Length };
		_table.AddThemeConstantOverride("h_separation", 26);
		_table.AddThemeConstantOverride("v_separation", 6);
		panel.AddChild(_table);
		GetNode("Center/Tables").AddChild(panel);

		foreach (string column in columns)
			AddCell(column, UiStyle.Quiet);

		foreach (RunState.InvaderState invader in invaders)
		{
			AddName(invader.Name, UiStyle.Bad, null);
			AddCell($"{invader.Damage:0}", Colors.White);
			AddCell($"{invader.ShipsDestroyed}", Colors.White);
			AddCell($"{invader.EnemiesFlown}", Colors.White);
			AddCell(invader.BestEnemy == "" ? "None" : Words.T($"{invader.BestEnemy}, {invader.BestDamage:0} damage"), Colors.White);
		}
	}

	// What is counted, and what the best one in the party is called
	private readonly record struct Award(string Column, string Title, Func<RunState.PlayerState, float> Get);

	private static readonly Award[] Awards =
	{
		new("Damage", "Heaviest hitter", player => player.DamageDealt),
		new("Destroyed", "Hunter", player => player.EnemiesDestroyed),
		new("Shot down", "Point defense", player => player.ShotDown),
		new("Blocked", "Shield bearer", player => player.DamageBlocked),
		new("Shields given", "Lifeline", player => player.ShieldGiven)
	};

	// One title for everybody who has earned any. The rare ones are given away first, and
	// nobody gets a second one before the others had a chance.
	private static Dictionary<long, string> PickTitles(IReadOnlyDictionary<long, RunState.PlayerState> players)
	{
		var titles = new Dictionary<long, string>();

		if (players.Count < 2)
			return titles;

		foreach (Award award in Awards.Reverse())
		{
			var best = players.MaxBy(pair => award.Get(pair.Value));

			if (award.Get(best.Value) >= 1f)
				titles.TryAdd(best.Key, award.Title);
		}

		return titles;
	}

	private void AddName(string name, Color color, string title)
	{
		var box = new VBoxContainer();

		box.AddThemeConstantOverride("separation", -4);
		Label called = CreateText(name, color);

		// Somebody can be called like a button
		called.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
		box.AddChild(called);

		if (title != null)
		{
			Label label = CreateText(title, UiStyle.Quiet);

			label.AddThemeFontSizeOverride("font_size", 12);
			box.AddChild(label);
		}

		_table.AddChild(box);
	}

	private void AddCell(string text, Color color)
	{
		_table.AddChild(CreateText(text, color));
	}

	private static Label CreateText(string text, Color color)
	{
		var label = new Label { Text = text };

		UiStyle.SetTextColor(label, color);
		return label;
	}

	// Also called when the leader leaves and somebody else takes over
	private void Refresh()
	{
		GetNode<Button>("LobbyButton").Visible = (Seats.IsSplit || _lobby.IsLeader);
		GetNode<Label>("WaitingLabel").Visible = !(Seats.IsSplit || _lobby.IsLeader);
	}

	private void OnLobbyButtonPressed()
	{
		_run.ReturnToLobby();
	}
}
