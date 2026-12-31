using System.Collections.Generic;
using System.Linq;
using Godot;

// The map between encounters. Everyone votes for the next stop by clicking it, and the
// host's vote breaks a tie. The run goes from left to right.
public partial class MapScreen : Control, ILooks
{
	// Every stop is a round sign with its name below
	private static readonly float NodeSize = FightInput.IsTouch ? 36f : 44f;
	private static readonly float BossSize = FightInput.IsTouch ? 48f : 58f;
	private static readonly float NameWidth = FightInput.IsTouch ? 118f : 100f;
	private static readonly float NameHeight = FightInput.IsTouch ? 19f : 16f;
	private static readonly int NameSize = FightInput.IsTouch ? 13 : 11;

	// On a phone all of the map is on one page, and the players are in a small row below it
	public const float TouchWidth = 1290f;

	// The titles end before the button for the ship there
	public const float TouchTitleWidth = 800f;

	// A finger means the closest stop that is not further away than this. Those that are
	// open are easier to hit.
	private const float TouchReach = 62f;
	private const float ClosedReach = 0.6f;

	// The names of those who vote for a stop, one below the other
	private const float VoteWidth = 130f;
	private const float VoteHeight = 13f;

	private static readonly Vector2 WherePlace = new(0f, 49f);

	private static readonly Color RockColor = new(0.5f, 0.52f, 0.58f, 0.13f);

	private static readonly Vector2 PanelSize = new(254f, FightInput.IsTouch ? 60f : 104f);
	private const float ItemSize = 20f;

	// How fast the stops that are open light up and fade
	private const float PulseSpeed = 4f;

	private static readonly Color PathColor = new(0.5f, 0.65f, 0.85f, 0.3f);
	private static readonly Color OpenPathColor = new(1f, 1f, 1f, 0.9f);
	private static readonly Color VisitedPathColor = new(0.4f, 0.8f, 1f);

	private static readonly Dictionary<NodeType, Color> TypeColors = new()
	{
		[NodeType.Combat] = new Color(1f, 0.6f, 0.5f),
		[NodeType.Event] = new Color(0.8f, 0.7f, 1f),
		[NodeType.Elite] = new Color(1f, 0.35f, 0.35f),
		[NodeType.Repair] = new Color(0.5f, 1f, 0.6f),
		[NodeType.Shop] = new Color(1f, 0.9f, 0.4f),
		[NodeType.Salvage] = new Color(0.5f, 0.85f, 1f),
		[NodeType.Boss] = new Color(1f, 0.2f, 0.5f)
	};

	// What happens there, shown when somebody points at it
	private static readonly Dictionary<NodeType, string> Explanations = new()
	{
		[NodeType.Combat] = "A fight. Everyone gets credits and picks a reward.",
		[NodeType.Event] = "Something happens, and everyone votes on what to do.",
		[NodeType.Elite] = "A strong enemy. More credits and better rewards.",
		[NodeType.Repair] = "Everyone repairs and refills ammo, or upgrades any weapon.",
		[NodeType.Shop] = "Buy and sell weapons, upgrades and ships.",
		[NodeType.Salvage] = "No fight. Everyone picks a free item.",
		[NodeType.Boss] = "The last fight of this sector."
	};

	// What is shown of it in a popup, and how big: everything but the title and the party
	private static readonly Rect2 LookPart = FightInput.IsTouch
		? new Rect2(6f, 44f, TouchWidth, 482f)
		: new Rect2(16f, 44f, 1120f, 482f);
	private const float LookScale = 0.95f;

	// Between two stops everyone votes here. At a stop it is only there to look at.
	private bool _isOnlyToLook;

	private LobbyManager _lobby;
	private RunManager _run;
	private Label _titleLabel;
	private Label _whereLabel;
	private Control _nodes;
	private HBoxContainer _partyList;
	private float _time;

	// Made again for every new map
	private MapLayout _layout;
	private int _seed;

	public static Popup OpenToLook(Node parent) => Popup.Open(parent, "Map", CreateToLook(LookScale));

	// The map without anything to vote, for a popup or a page
	public static Control CreateToLook(float scale)
	{
		var map = GD.Load<PackedScene>("res://MapScreen.tscn").Instantiate<MapScreen>();
		var room = new Control
		{
			CustomMinimumSize = LookPart.Size * scale,
			ClipContents = true,
			MouseFilter = MouseFilterEnum.Ignore
		};

		map._isOnlyToLook = true;
		map.SetAnchorsPreset(LayoutPreset.TopLeft);
		map.MouseFilter = MouseFilterEnum.Ignore;
		map.Position = -LookPart.Position * scale;
		map.Size = new Vector2(1152f, 648f);
		map.Scale = Vector2.One * scale;
		room.AddChild(map);
		return room;
	}

	public override void _Ready()
	{
		_lobby = GetNode<LobbyManager>("/root/LobbyManager");
		_run = GetNode<RunManager>("/root/RunManager");
		_titleLabel = GetNode<Label>("TitleLabel");
		_whereLabel = Popup.CreateLabel("", 14, Sectors.GetColor(_run.State.Sector));
		_whereLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_whereLabel.Position = WherePlace;
		_whereLabel.Size = new Vector2(FightInput.IsTouch ? TouchTitleWidth : 1152f, 20f);
		AddChild(_whereLabel);
		_nodes = GetNode<Control>("Nodes");

		if (FightInput.IsTouch)
			PrepareTouch();
		_partyList = GetNode<HBoxContainer>("PartyList");
		_titleLabel.Visible = _partyList.Visible = !_isOnlyToLook;

		if (_isOnlyToLook)
			_whereLabel.Size = new Vector2(LookPart.Position.X * 2f + LookPart.Size.X, 20f);


		_run.RunChanged += Refresh;
		_lobby.LobbyUpdated += Refresh;
		Refresh();
	}

	public void RefreshLook()
	{
		if (IsInsideTree())
			Refresh();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
		_lobby.LobbyUpdated -= Refresh;
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;
		QueueRedraw();
	}

	private MapLayout Layout
	{
		get
		{
			if (_layout == null || _seed != _run.State.Map.Seed)
			{
				_seed = _run.State.Map.Seed;
				_layout = new MapLayout(_run.State.Map);
			}

			return _layout;
		}
	}

	private static float GetSize(MapNode node) => node.Type == NodeType.Boss ? BossSize : NodeSize;

	private void Refresh()
	{
		var players = _run.State.Players;
		int votes = players.Keys.Count(_run.HasVoted);

		_titleLabel.Text = players.Count > 1
			? Seats.IsSplit
				? Words.T($"Vote for the next stop: {votes} of {players.Count} voted")
				: Words.T($"Vote for the next stop: {votes} of {players.Count} voted, the host breaks ties")
			: "Choose where to go next";

		string where = Words.T($"Sector {_run.State.Sector + 1} of {Sectors.Count}: {Sectors.GetPlace(_run.State.Depth)}");

		if (_run.State.Level > 0)
			where += $"  ·  {_run.State.Rules.Name}";

		if (_run.State.CanSkipRow)
			where += Words.T("  ·  You can skip a row");

		if (_run.State.HasMechanic)
			where += Words.T("  ·  Your mechanic repairs 5% at every stop");

		if (CanGoBackTo(_run.State.Position))
			where += FightInput.Adapt("  ·  Click your stop to go back to it");

		// Every run starts on the same day
		if (_run.State.Stop == 0 && _run.State.CurrentNode == null)
			where += $"  ·  {Words.T(Opening.Greeting)}";

		ShowWhere(where);

		foreach (Node child in _nodes.GetChildren())
			child.QueueFree();

		foreach (var pair in _run.State.Map.Nodes)
			AddNode(pair.Key, pair.Value);

		RefreshParty();
	}

	// The stop where the party is, as long as this player has something to do there
	private bool CanGoBackTo(int index)
	{
		return !_isOnlyToLook &&
			index == _run.State.Position &&
			_run.State.FindOpenStop(Seats.IdOf(this)) != null;
	}

	private void AddNode(int index, MapNode node)
	{
		bool isOpen = _run.State.CanTravelTo(index);
		bool isVisited = _run.State.Visited.Contains(index);
		Vector2 center = Layout.GetPlace(index);
		float size = GetSize(node);

		bool isCurrent = index == _run.State.Position;

		Color color = isVisited ? VisitedPathColor : node.IsDanger ? DangerColor : TypeColors[node.Type];

		var button = new Button
		{
			Icon = GD.Load<Texture2D>($"res://sprites/Map_{node.Type.ToString().ToLower()}.png"),
			IconAlignment = HorizontalAlignment.Center,
			Size = Vector2.One * size,
			Position = center - Vector2.One * size / 2f,
			TooltipText = CanGoBackTo(index) ? FightInput.Adapt("You are here. Click to go back in.") : Explain(node),
			Disabled = _isOnlyToLook || (!isOpen && !CanGoBackTo(index)),
			MouseFilter = FightInput.IsTouch ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop
		};

		// Open stops are bright, and the rest steps back
		float strength = isOpen || isCurrent ? 1f : isVisited ? 0.75f : 0.5f;
		Color front = isOpen ? Colors.White : new Color(color, strength);
		StyleBox style = UiLook.IsPlain
			? CreateStyle(color, strength, isOpen || isCurrent ? 2 : 1, size)
			: CreateSign(color, isOpen, isVisited, size);
		StyleBox pointed = UiLook.IsPlain ? CreateStyle(Colors.White, 1f, 3, size) : CreatePointed(size);

		foreach (string state in new[] { "normal", "disabled" })
			button.AddThemeStyleboxOverride(state, style);

		foreach (string state in new[] { "hover", "pressed" })
			button.AddThemeStyleboxOverride(state, pointed);

		// The signs themselves already have the right color in the looks of the PC
		if (!UiLook.IsPlain)
		{
			front = isOpen || isVisited ? Colors.White : UiStyle.Quiet;

			if (node.Type == NodeType.Boss)
				front = color;
		}

		Color sign = UiLook.IsPlain ? front : Colors.White;

		foreach (string state in new[] { "icon_normal_color", "icon_hover_color", "icon_disabled_color" })
			button.AddThemeColorOverride(state, sign);

		if (!UiLook.IsPlain && isVisited)
			AddInvertedSign(button, size);

		button.AddThemeConstantOverride("icon_max_width", (int)(size * 0.55f));
		button.Pressed += () => _run.SelectNode(index);
		button.AddToGroup(PadCursor.RoundGroup);

		if (isOpen)
			button.AddToGroup(PadCursor.FirstGroup);

		_nodes.AddChild(button);

		Label name = Popup.CreateLabel(GetName(node), NameSize, front);

		name.HorizontalAlignment = HorizontalAlignment.Center;
		name.ClipText = true;
		name.Size = new Vector2(NameWidth, NameHeight);
		name.Position = center + new Vector2(-NameWidth / 2f, size / 2f);
		name.AddThemeConstantOverride("outline_size", 5);
		name.AddThemeColorOverride("font_outline_color", NameHalo);
		_nodes.AddChild(name);

		// At an event the votes are about something else
		if (!_isOnlyToLook)
			AddVotes(index, center + new Vector2(0f, size / 2f + NameHeight - 2f));
	}

	// =========================
	// FINGERS
	// =========================

	// The stop that was tapped last on a touch screen
	private int _asked = -1;
	private string _where = "";

	// The stops are small, so a finger doesn't have to hit them
	private void PrepareTouch()
	{
		var area = new Control { Position = Vector2.Zero, Size = new Vector2(TouchWidth, 526f) };

		area.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } tap)
				Tap(tap.Position);
		};
		AddChild(area);
	}

	private bool CanPick(int index) => !_isOnlyToLook && (_run.State.CanTravelTo(index) || CanGoBackTo(index));

	private void Tap(Vector2 place)
	{
		int closest = -1;
		float best = 1f;

		foreach (int index in _run.State.Map.Nodes.Keys)
		{
			float reach = TouchReach * (_isOnlyToLook || CanPick(index) ? 1f : ClosedReach);
			float distance = Layout.GetPlace(index).DistanceTo(place) / reach;

			if (distance >= best)
				continue;

			best = distance;
			closest = index;
		}

		Sounds.Play(Sound.Click);

		// Nothing can be pointed at with a finger, so the first tap only says what is there
		if (closest >= 0 && closest == _asked && CanPick(closest))
		{
			_asked = -1;
			_run.SelectNode(closest);
		}
		else
			_asked = closest;

		ShowWhere(_where);
	}

	// Where the party is, or what somebody has asked about
	private void ShowWhere(string where)
	{
		bool hasAsked = _run.State.Map.Nodes.TryGetValue(_asked, out MapNode node);

		_where = where;
		_whereLabel.Text = hasAsked
			? ExplainShort(node) + (CanGoBackTo(_asked) ? Words.T("  ·  Tap again to go back in") : CanPick(_asked) ? Words.T("  ·  Tap again to go there") : "")
			: where;
		UiStyle.SetTextColor(_whereLabel, hasAsked ? Colors.White : Sectors.GetColor(_run.State.Sector));
	}

	// In one line
	private static string ExplainShort(MapNode node)
	{
		if (node.EncounterId < 0)
			return Words.T($"{GetTypeName(node.Type)}: {Explanations[node.Type]}");

		EncounterData fight = GameData.GetEncounter(node.EncounterId);
		string text = Words.T($"{fight.EncounterName}: {fight.Objective}");

		if (!node.IsDanger)
			return text;

		Twists.Twist twist = Twists.Get(node.Condition);
		return Words.T($"{text}  ·  DANGER, pays double. {twist.Name}: {twist.Text}");
	}

	// Who votes for this stop, in their own colors
	private void AddVotes(int index, Vector2 top)
	{
		var players = _run.State.Players;

		foreach (long id in players.Keys.Order())
		{
			if (!_run.Suggestions.TryGetValue(id, out int vote) || vote != index)
				continue;

			Label label = Popup.CreateLabel(
				$"▲ {players[id].Name}",
				11,
				UiStyle.GetPlayerColor(players.Keys, id)
			);

			label.HorizontalAlignment = HorizontalAlignment.Center;
			label.ClipText = true;
			label.Size = new Vector2(VoteWidth, NameHeight);
			label.Position = top - new Vector2(VoteWidth / 2f, 0f);
			label.AddThemeConstantOverride("outline_size", 5);
			label.AddThemeColorOverride("font_outline_color", NameHalo);

			// Above the stops that are added later
			label.ZIndex = 1;
			_nodes.AddChild(label);
			top.Y += VoteHeight;
		}
	}

	private static readonly Color DangerColor = new(1f, 0.25f, 0.75f);

	// Everywhere else a shop is called a market
	private static string GetTypeName(NodeType type) => type == NodeType.Shop ? "Market" : type.ToString();

	// Normal fights say which one it is
	private string GetName(MapNode node)
	{
		if (node.Type == NodeType.Boss && _run.State.KnowsBoss)
			return GameData.GetEncounter(_run.State.BossId).EncounterName;

		if (node.EncounterId < 0)
			return GetTypeName(node.Type);

		string name = GameData.GetEncounter(node.EncounterId).EncounterName;
		// With the sign it is no key any more
		return node.IsDanger ? $"! {Words.T(name)}" : name;
	}

	private static string Explain(MapNode node)
	{
		if (node.EncounterId < 0)
			return Explanations[node.Type];

		EncounterData fight = GameData.GetEncounter(node.EncounterId);
		string text = Words.T($"{fight.EncounterName}: {fight.Objective}\n{Explanations[node.Type]}");

		if (!node.IsDanger)
			return text;

		Twists.Twist twist = Twists.Get(node.Condition);
		return Words.T($"{text}\nDANGER, pays double. {twist.Name}: {twist.Text}");
	}

	// =========================
	// LOOKS OF THE PC
	// =========================

	// Paths must not run through the names
	private static Color NameHalo => UiLook.IsLogbook ? UiLook.Paper : UiLook.IsGunmetal ? UiLook.Well : new Color(0.02f, 0.03f, 0.055f);

	// Everything that isn't text straight on the map
	private static readonly Rect2 MapPlace = new(20f, 74f, 1112f, 446f);

	private static StyleBox CreateSign(Color color, bool isOpen, bool isVisited, float size)
	{
		if (UiLook.IsLogbook)
		{
			var circle = new StyleBoxFlat
			{
				BgColor = isVisited ? UiLook.Ink : UiLook.Card,
				BorderColor = isOpen || isVisited ? UiLook.Ink : UiStyle.Ink(color)
			};

			circle.SetBorderWidthAll(isOpen ? 3 : 2);
			circle.SetCornerRadiusAll((int)(size / 2f));
			return circle;
		}

		float cut = size * 0.29f;

		if (isVisited)
			return new PlateBox(UiLook.DarkEdge, UiLook.LitTop, new Color("c9bfae"), Colors.Transparent, cut, 2f);

		return isOpen
			? new PlateBox(color, UiLook.SlotPlate, UiLook.SlotPlate, Colors.Transparent, cut, 2.5f)
			: new PlateBox(UiLook.SlotEdge, UiLook.Plate, UiLook.Plate, Colors.Transparent, cut, 2f);
	}

	private static StyleBox CreatePointed(float size)
	{
		if (UiLook.IsGunmetal)
			return new PlateBox(Colors.White, new Color("6b635c"), new Color("6b635c"), Colors.Transparent, size * 0.29f, 3f);

		var circle = new StyleBoxFlat { BgColor = Colors.White, BorderColor = UiLook.Ink };

		circle.SetBorderWidthAll(4);
		circle.SetCornerRadiusAll((int)(size / 2f));
		return circle;
	}

	// Where the party was, the background has the color of the signs
	private static void AddInvertedSign(Button button, float size)
	{
		var sign = new TextureRect
		{
			Texture = button.Icon,
			Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/invert.gdshader") },
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Size = Vector2.One * size * 0.55f,
			Position = Vector2.One * size * 0.225f,
			MouseFilter = MouseFilterEnum.Ignore
		};

		button.Icon = null;
		button.AddChild(sign);
	}

	private void DrawPcMap(MapLayout layout)
	{
		RunState state = _run.State;

		if (UiLook.IsGunmetal)
			DrawStyleBox(new PlateBox(UiLook.DarkEdge, UiLook.Well, UiLook.Well, Colors.Transparent, 12f, 2f), MapPlace);
		else
			DrawPaperRocks(layout);

		foreach (var pair in state.Map.Nodes)
		{
			foreach (int next in pair.Value.Next)
			{
				int step = state.Visited.IndexOf(pair.Key);
				bool wasTaken = step >= 0 && step + 1 < state.Visited.Count && state.Visited[step + 1] == next;

				DrawWay(layout.GetWay(pair.Key, next), wasTaken, pair.Key == state.Position);
			}
		}

		float pulse = 0.5f + 0.5f * Mathf.Sin(_time * PulseSpeed);

		foreach (var pair in state.Map.Nodes)
		{
			Vector2 place = layout.GetPlace(pair.Key);
			float radius = GetSize(pair.Value) / 2f;

			if (pair.Key == state.Position)
				DrawHere(place, radius);

			if (state.CanTravelTo(pair.Key))
				DrawOpen(place, radius, TypeColors[pair.Value.Type], pulse);
		}
	}

	private void DrawPaperRocks(MapLayout layout)
	{
		foreach (MapLayout.Rock rock in layout.Rocks)
			DrawPolyline(GetRockCorners(rock), new Color(UiLook.Pencil, 0.4f), 1f, true);
	}

	private void DrawWay(Vector2[] way, bool wasTaken, bool isOpen)
	{
		if (UiLook.IsGunmetal)
		{
			DrawPolyline(way, UiLook.DarkEdge, wasTaken || isOpen ? 9f : 5f, true);
			DrawPolyline(way, wasTaken ? UiLook.Bone : isOpen ? UiLook.DimBone : UiLook.SlotEdge, wasTaken ? 5f : isOpen ? 3f : 1.6f, true);
			return;
		}

		if (wasTaken || isOpen)
		{
			DrawPolyline(way, UiLook.Ink, wasTaken ? 4.5f : 2.4f, true);
			return;
		}

		// Every second piece of what nobody has flown yet
		const float Dash = 5f;
		float along = 0f;

		for (int i = 0; i + 1 < way.Length; i++)
		{
			float length = way[i].DistanceTo(way[i + 1]);

			for (float at = 0f; at < length; at += Dash)
			{
				if ((int)((along + at) / Dash) % 2 == 0)
					DrawLine(way[i].Lerp(way[i + 1], at / length), way[i].Lerp(way[i + 1], Mathf.Min(at + Dash, length) / length), UiLook.FaintPencil, 1.2f, true);
			}

			along += Mathf.Round(length / Dash) * Dash;
		}
	}

	private void DrawHere(Vector2 place, float radius)
	{
		if (UiLook.IsLogbook)
		{
			DrawArc(place, radius + 5f, 0f, Mathf.Tau, 48, UiLook.Ink, 1.6f, true);
			return;
		}

		DrawOctagon(place, radius + 5f, UiLook.Bone, 1.8f);
	}

	private void DrawOpen(Vector2 place, float radius, Color color, float pulse)
	{
		if (UiLook.IsGunmetal)
		{
			var box = new Rect2(place, Vector2.Zero).Grow(radius + 4f + 3f * pulse);
			DrawColoredPolygon(PlateBox.GetCorners(box, box.Size.X * 0.29f), new Color(color, 0.18f + 0.2f * pulse));
			return;
		}

		// Somebody has circled it with a red pencil, and didn't quite meet the start
		var circle = new Vector2[41];

		for (int i = 0; i < circle.Length; i++)
		{
			float part = i / (circle.Length - 1f);
			float angle = -1.1f + part * 6.05f;
			float wide = 7f + 2.5f * part;

			circle[i] = place + new Vector2(Mathf.Cos(angle) * (radius + wide), Mathf.Sin(angle) * (radius + wide - 2f)).Rotated(-0.24f);
		}

		DrawPolyline(circle, new Color(UiLook.RedPencil, 0.6f + 0.4f * pulse), 2.4f, true);
	}

	private void DrawOctagon(Vector2 place, float radius, Color color, float width)
	{
		Vector2[] corners = PlateBox.GetCorners(new Rect2(place, Vector2.Zero).Grow(radius), radius * 0.58f);
		var line = new Vector2[corners.Length + 1];

		corners.CopyTo(line, 0);
		line[^1] = corners[0];
		DrawPolyline(line, color, width, true);
	}

	// Solid, so the paths don't run through the text
	private static StyleBoxFlat CreateStyle(Color color, float strength, int border, float size)
	{
		var style = new StyleBoxFlat
		{
			BgColor = new Color(0.03f, 0.045f, 0.08f).Lerp(color, 0.2f * strength),
			BorderColor = new Color(color, strength),
			AntiAliasing = true
		};

		style.SetBorderWidthAll(border);
		style.SetCornerRadiusAll((int)(size / 2f));
		return style;
	}

	private void RefreshParty()
	{
		foreach (Node child in _partyList.GetChildren())
			child.QueueFree();

		foreach (var pair in _run.State.Players)
			_partyList.AddChild(CreatePanel(pair.Key, pair.Value));
	}

	private PanelContainer CreatePanel(long id, RunState.PlayerState player)
	{
		var panel = new PanelContainer { CustomMinimumSize = PanelSize };
		var list = new VBoxContainer();
		var top = new HBoxContainer();

		list.AddThemeConstantOverride("separation", 5);
		panel.AddChild(list);
		list.AddChild(top);

		var name = new Label
		{
			Text = (id == _lobby.LeaderId ? "♛ " : "") + player.Name,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			ClipText = true,
			AutoTranslateMode = AutoTranslateModeEnum.Disabled,
			TooltipText = AugmentTexts.DescribeAll(player),
			MouseFilter = MouseFilterEnum.Pass
		};
		var credits = new Label { Text = player.Credits.ToString(), TooltipText = "Credits" };

		UiStyle.SetTextColor(name, UiStyle.GetPlayerColor(_run.State.Players.Keys, id));
		UiStyle.SetTextColor(credits, UiStyle.Credits);
		top.AddChild(name);
		top.AddChild(credits);

		var bar = new StatBar { CustomMinimumSize = new Vector2(0f, 18f) };
		list.AddChild(bar);

		if (player.HasShip)
		{
			bar.Show(
				Words.T($"Hull {player.Hull}/{player.MaxHull}") +
					(player.Armor > 0 ? Words.T($", armor {player.Armor}") : ""),
				player.MaxHull + RunState.GetMaxArmor(player),
				(player.Hull, UiStyle.Hull),
				(player.Armor, UiStyle.Armor)
			);
		}
		else
		{
			bar.Show("No ship, buy one at a market", 1f);
		}

		// What they have takes too much room on a phone
		if (!FightInput.IsTouch)
			list.AddChild(CreateItems(player));

		return panel;
	}

	// A second row when there are many, because a wider panel would push the last
	// player out of the screen
	private static HFlowContainer CreateItems(RunState.PlayerState player)
	{
		var row = new HFlowContainer();
		row.AddThemeConstantOverride("h_separation", 3);
		row.AddThemeConstantOverride("v_separation", 2);

		foreach (var mount in player.Equipped.OrderBy(pair => pair.Key))
		{
			row.AddChild(new TextureRect
			{
				Texture = UiStyle.GetIcon(GameData.GetItem(mount.Value).Icon),
				CustomMinimumSize = Vector2.One * ItemSize,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				TooltipText = GameData.GetItemLabel(mount.Value)
			});
		}

		return row;
	}

	public override void _Draw()
	{
		RunState state = _run.State;
		MapLayout layout = Layout;

		if (!UiLook.IsPlain)
		{
			DrawPcMap(layout);
			return;
		}

		DrawBackground(layout);

		foreach (var pair in state.Map.Nodes)
		{
			foreach (int next in pair.Value.Next)
			{
				int step = state.Visited.IndexOf(pair.Key);
				bool wasTaken =
					step >= 0 &&
					step + 1 < state.Visited.Count &&
					state.Visited[step + 1] == next;

				Color color = PathColor;

				if (wasTaken)
					color = VisitedPathColor;
				else if (pair.Key == state.Position)
					color = OpenPathColor;

				DrawPolyline(layout.GetWay(pair.Key, next), color, wasTaken ? 4f : 2f, true);
			}
		}

		// A glow that comes and goes behind the stops the party can go to
		float pulse = 0.5f + 0.5f * Mathf.Sin(_time * PulseSpeed);

		foreach (var pair in state.Map.Nodes)
		{
			if (!state.CanTravelTo(pair.Key))
				continue;

			DrawCircle(
				layout.GetPlace(pair.Key),
				GetSize(pair.Value) / 2f + 5f + 4f * pulse,
				new Color(TypeColors[pair.Value.Type], 0.16f + 0.2f * pulse)
			);
		}

		if (state.Map.Nodes.TryGetValue(_asked, out MapNode asked))
			DrawArc(layout.GetPlace(_asked), GetSize(asked) / 2f + 9f, 0f, Mathf.Tau, 48, Colors.White, 2.5f, true);
	}

	private static Texture2D SoftDot => GD.Load<Texture2D>("res://weapons/effects/soft_dot.tres");

	// Dim clouds and rocks, in the color of the sector
	private void DrawBackground(MapLayout layout)
	{
		Color color = Sectors.GetColor(_run.State.Sector);

		foreach (var (place, size) in layout.Clouds)
		{
			DrawTextureRect(
				SoftDot,
				new Rect2(place - Vector2.One * size, Vector2.One * size * 2f),
				false,
				new Color(color, 0.05f)
			);
		}

		foreach (MapLayout.Rock rock in layout.Rocks)
		{
			Vector2[] corners = GetRockCorners(rock);
			DrawColoredPolygon(corners[..^1], RockColor);
		}
	}

	// The last one is the first one again, for lines around it
	private static Vector2[] GetRockCorners(MapLayout.Rock rock)
	{
		var points = new Vector2[rock.Corners + 1];

		for (int i = 0; i < points.Length; i++)
		{
			int corner = i % rock.Corners;

			points[i] = rock.Place + Vector2.FromAngle(rock.Turn + corner * Mathf.Tau / rock.Corners) *
				rock.Size * (0.75f + 0.25f * Mathf.Sin(corner * 2.3f + rock.Turn));
		}

		return points;
	}
}
