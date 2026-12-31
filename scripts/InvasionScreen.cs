using System.Collections.Generic;
using System.Linq;
using Godot;

// Before a fight every invader buys enemies here: the first one is what they fly, and with what
// is left they can bring more that the game flies. Everything is sent right away, so nothing
// is lost when the time is over.
public partial class InvasionScreen : Control
{
	private static readonly Vector2 CardSize = new(316f, 80f);
	private static readonly Vector2 ListPlace = new(24f, 106f);

	private const float RightSide = 688f;
	private const float RightWidth = 440f;
	private const float LastSeconds = 6f;

	private RunManager _run;
	private Label _time;
	private Label _threat;
	private Label _own;
	private Label _helpers;
	private Label _others;
	private Button _undo;
	private Button _done;

	private readonly List<(string Kind, ItemCard Card)> _cards = new();
	private readonly List<string> _picked = new();
	private bool _isDone;

	private int Left => _run.OfferedThreat - _picked.Sum(InvasionOffer.GetCost);

	public override void _Ready()
	{
		_run = GetNode<RunManager>("/root/RunManager");
		SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
		OffsetLeft = -576f;
		OffsetRight = 576f;
		OffsetTop = -324f;
		OffsetBottom = 324f;
		MouseFilter = MouseFilterEnum.Ignore;

		EncounterData fight = GameData.GetEncounter(_run.State.EncounterId);

		Label title = AddText("Choose what you fly", 30, Colors.White, new Rect2(24f, 16f, 642f, 44f));

		title.Name = "TitleLabel";
		AddText(
			Words.T($"{fight.EncounterName}: {fight.Objective}"),
			14,
			UiStyle.Quiet,
			new Rect2(24f, 62f, 642f, 22f)
		).Name = "FightLabel";

		var list = new GridContainer { Name = "List", Position = ListPlace, Columns = 2 };

		list.AddThemeConstantOverride("h_separation", 10);
		list.AddThemeConstantOverride("v_separation", 10);
		AddChild(list);

		foreach (string kind in _run.OfferedKinds)
		{
			ItemCard card = CreateCard(kind);

			card.Pressed += () => Pick(kind);
			_cards.Add((kind, card));
			list.AddChild(card);
		}

		AddText(
			"The first one is yours, and the game flies the others. The fight has the same threat as always, so it has less of its own.",
			13,
			UiStyle.Quiet,
			new Rect2(24f, 474f, 642f, 44f)
		).Name = "RuleLabel";

		_time = AddText("", 24, Colors.White, new Rect2(RightSide, 16f, RightWidth - 120f, 36f));
		_time.Name = "TimeLabel";
		_threat = AddText("", 18, UiStyle.Credits, new Rect2(24f, 524f, 642f, 28f));
		_threat.Name = "ThreatLabel";
		_own = AddText("", 16, UiStyle.Good, new Rect2(24f, 552f, 380f, 24f));
		_own.Name = "OwnLabel";
		_helpers = AddText("", 14, Colors.White, new Rect2(24f, 576f, 380f, 22f));
		_helpers.Name = "HelperLabel";
		_others = AddText("", 13, UiStyle.Quiet, new Rect2(24f, 602f, 642f, 22f));
		_others.Name = "OtherLabel";

		_undo = AddButton("UndoButton", new Rect2(412f, 556f, 120f, 40f));
		_undo.Text = "Start over";
		_undo.Pressed += Undo;
		_done = AddButton("DoneButton", new Rect2(542f, 556f, 124f, 40f));
		_done.ThemeTypeVariation = "MainButton";
		_done.Pressed += Finish;

		// There they are at the left edge, see SheetView
		if (FightInput.IsTouch)
			_undo.Position = _done.Position = Vector2.Left * 3000f;

		Label party = AddText("The party", 18, Colors.White, new Rect2(RightSide, 72f, RightWidth, 28f));

		party.Name = "PartyLabel";
		AddChild(new PartyGear(RightWidth) { Name = "Party", Position = new Vector2(RightSide, 106f) });

		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree() => _run.RunChanged -= Refresh;

	private static ItemCard CreateCard(string kind)
	{
		GameData.EnemyInfo info = GameData.GetEnemy(Effects.Load(kind));
		var card = new ItemCard(CardSize, info.Picture, info.Name, null, true) { ExplainsItself = true };
		float life = info.MaxHull + info.MaxArmor + info.MaxShield;

		card.SetCategory(Words.T($"{info.Cost} threat"), UiStyle.Credits);
		card.SetText(Words.T($"{life:0} hull  ·  speed {info.Speed:0}"), InvasionOffer.GetText(kind));
		return card;
	}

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

	private Button AddButton(string name, Rect2 place)
	{
		var button = new Button
		{
			Name = name,
			Position = place.Position,
			Size = place.Size,
			FocusMode = FocusModeEnum.None
		};

		AddChild(button);
		return button;
	}

	private bool CanPick(string kind)
	{
		return !_isDone && _picked.Count < InvasionOffer.MostShips && InvasionOffer.GetCost(kind) <= Left;
	}

	private void Pick(string kind)
	{
		if (!CanPick(kind))
			return;

		_picked.Add(kind);
		Send();
	}

	private void Undo()
	{
		_picked.Clear();
		_isDone = false;
		Send();
	}

	private void Finish()
	{
		_isDone = true;
		Send();
	}

	private void Send()
	{
		_run.Purchase(_picked.ToArray(), _isDone);
		Refresh();
	}

	public override void _Process(double delta)
	{
		int left = Mathf.Max(Mathf.CeilToInt(_run.ChoiceLeft), 0);

		_time.Text = Words.T($"Starts in {left}");
		_time.Modulate = left <= LastSeconds ? UiStyle.Ink(UiStyle.Bad) : Colors.White;
	}

	private static string Describe(IEnumerable<string> kinds)
	{
		return string.Join(", ", kinds
			.GroupBy(kind => kind)
			.Select(kind => Words.T(Enemy.GetName(kind.Key)) + (kind.Count() > 1 ? $" ×{kind.Count()}" : "")));
	}

	// Also called when another invader picks something
	private void Refresh()
	{
		if (!IsInsideTree() || _run.OfferedKinds == null)
			return;

		foreach (var (kind, card) in _cards)
		{
			card.SetAvailable(CanPick(kind));
			card.SetBright(CanPick(kind) || _picked.Contains(kind));
		}

		_threat.Text = Words.T($"{Left} of {_run.OfferedThreat} threat left");
		_own.Text = _picked.Count == 0 ? "Without a choice you fly a Gunship" : Words.T($"You fly: {Describe(_picked.Take(1)):raw}");
		_helpers.Text = _picked.Count < 2 ? "" : Words.T($"With you: {Describe(_picked.Skip(1)):raw}");
		_undo.Disabled = _picked.Count == 0 && !_isDone;
		_done.Disabled = _isDone;
		_done.Text = _isDone ? "Waiting" : "Done";

		_others.Text = string.Join("  ·  ", _run.State.Invaders
			.Where(pair => pair.Key != Seats.First.Id && _run.Purchases.GetValueOrDefault(pair.Key) is { Length: > 0 })
			.Select(pair => Words.T($"{pair.Value.Name:raw} flies: {Describe(_run.Purchases[pair.Key].Take(1)):raw}")));
	}
}
