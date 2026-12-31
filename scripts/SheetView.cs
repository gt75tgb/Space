using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Shows a screen that was made for 1152 × 648 on a phone. Its parts are arranged in another
// way there, wide and with less around them, and shown as big as they fit. What doesn't fit
// next to each other is a tab on the left. Nothing scrolls. On a PC nothing of this is there.
//
// Only two parts of a split screen use it too, because they are high and narrow: the left and the
// right half of a page are tabs there, and the bar with those is above it.
public partial class SheetView : Control
{
	private static readonly Vector2 SheetSize = new(1152f, 648f);

	private const float SideWidth = 140f;
	private const float TallSideWidth = 190f;
	private const float SideGap = 10f;
	private const float ButtonHeight = 66f;
	private const float Biggest = 1.6f;

	// In a high part: below the buttons in the corner of every page
	private const float TallTop = 70f;
	private const float TallBiggest = 1.75f;
	private const float TrimMargin = 8f;

	// A button with more letters than this has smaller ones
	private const int LongName = 12;

	// The part of the screen, which can also be outside of what a PC shows. With IsTrimmed,
	// empty room above and below is left out.
	private sealed record Page(string Name, Rect2 Part, bool IsTrimmed = false);

	// Buttons that always have to be there, by their path in the screen
	private sealed record Layout(Page[] Pages, params string[] Buttons)
	{
		// What has another place on a phone, by its path in the screen. Without a size it
		// keeps the one it has.
		public Dictionary<string, Rect2> Moved { get; init; } = new();
	}

	private static readonly Rect2 OutOfSight = new(-3000f, 0f, 0f, 0f);

	// Where screens put what has a page of its own (GearPanel)
	public static readonly Vector2 GearPlace = new(1300f, 62f);
	private static readonly Page GearPage = new("Ship", new Rect2(GearPlace - Vector2.One * 8f, GearPanel.WideSize + Vector2.One * 16f));

	private static Rect2 Box(float left, float top, float width = 0f, float height = 0f) => new(left, top, width, height);

	private static readonly Dictionary<string, Layout> Layouts = new()
	{
		["LanderPage"] = new(new[] { new Page("", Box(326f, 80f, 500f, 466f)) }),
		["MultiplayerPage"] = new(new[] { new Page("", Box(14f, 84f, 1124f, 490f)) }),
		["SoloMenu"] = new(
			new[] { new Page("", Box(200f, 110f, 752f, 466f)) },
			"StartButton", "BackButton"
		)
		{
			Moved = new()
			{
				["TitleLabel"] = OutOfSight,
				["StartButton"] = OutOfSight,
				["BackButton"] = OutOfSight,
				["ResumeButton"] = Box(356f, 506f),
				["HintLabel"] = Box(326f, 546f),
				["ShipButton"] = Box(210f, 544f, 224f, 30f)
			}
		},
		["Lobby"] = new(
			new[]
			{
				new Page("Party", Box(14f, 14f, 788f, 476f)),
				new Page("Game", Box(798f, 10f, 670f, 296f)),
				new Page("Invite", Box(1490f, 10f, 340f, 232f))
			},
			"SideButton", "SwapButton", "ReadyToggle", "StartButton", "Button"
		)
		{
			// The two buttons on the side are enough, so a saved run is easier to find
			Moved = new()
			{
				["ReadyToggle"] = OutOfSight,
				["StartButton"] = OutOfSight,
				["Button"] = OutOfSight,
				["SideButton"] = OutOfSight,
				["SwapButton"] = OutOfSight,
				["HintLabel"] = Box(326f, 416f),
				["ResumeButton"] = Box(356f, 446f),
				["FactionPanel"] = Box(24f, 84f),
				["DifficultyPanel"] = Box(1138f, 20f),
				["NgPanel"] = Box(1138f, 132f),
				["AddressPanel"] = Box(1500f, 20f)
			}
		},
		["ShipSetup"] = new(new[] { new Page("", Box(14f, 8f, 1022f, 494f)) }, "ReadyToggle", "StartButton")
		{
			Moved = new()
			{
				["ReadyToggle"] = OutOfSight,
				["StartButton"] = OutOfSight,
				["MoneyLabel"] = Box(401f, 20f),
				["ComingUp"] = Box(24f, 364f),
				["HelpLabel"] = Box(24f, 434f),
				["PartyLabel"] = Box(24f, 478f, 577f, 20f),
				["ShipButton"] = Box(691f, 16f),
				["ShipLabel"] = Box(620f, 56f, 402f, 24f),
				["ShipSprite"] = Box(821f, 214f),
				["ShieldLabel"] = Box(605f, 344f),
				["ShieldButton"] = Box(620f, 370f),
				["EngineButton"] = Box(688f, 370f),
				["UtilityLabel"] = Box(752f, 344f),
				["UtilitySquares"] = Box(752f, 370f),
				["EngineLabel"] = Box(620f, 434f, 402f, 62f)
			}
		},
		["MapScreen"] = new(new[] { new Page("", Box(6f, 10f, MapScreen.TouchWidth, 586f)) })
		{
			Moved = new()
			{
				["TitleLabel"] = Box(6f, 20f, MapScreen.TouchTitleWidth, 36f),
				["PartyList"] = Box(6f, 528f, MapScreen.TouchWidth, 62f)
			}
		},
		["MarketScreen"] = new(
			new[] { new Page("Buy", Box(14f, 8f, 987f, 496f)), GearPage },
			"DoneButton"
		)
		{
			Moved = new()
			{
				["DoneButton"] = OutOfSight,
				["ServiceRow"] = Box(24f, 66f, 967f, 42f),
				["OfferGrid"] = Box(24f, 116f, 967f, 288f),
				["TeammateTitle"] = Box(24f, 412f),
				["TeammateRow"] = Box(24f, 436f),
				["WaitingLabel"] = Box(500f, 452f, 491f, 24f)
			}
		},
		["RewardScreen"] = new(
			new[] { new Page("Reward", Box(14f, 12f, 994f, 486f), true), GearPage }
		)
		{
			Moved = new()
			{
				["TitleLabel"] = Box(24f, 20f, 974f, 40f),
				["RewardLabel"] = Box(24f, 64f, 974f, 52f),
				["RewardCenter"] = Box(24f, 122f, 974f, 244f),
				["PageButton"] = Box(868f, 370f),
				["WaitingLabel"] = Box(144f, 374f, 734f, 26f),
				["TeammateTitle"] = Box(24f, 402f, 974f, 24f),
				["TeammateRow"] = Box(24f, 428f, 974f, 64f)
			}
		},
		["PackageScreen"] = new(
			new[] { new Page("Packages", Box(14f, 12f, 662f, 520f)), GearPage },
			"GoButton", "EndButton"
		),
		["InvasionScreen"] = new(
			new[] { new Page("Enemies", Box(14f, 10f, 662f, 618f)), new Page("Party", Box(678f, 10f, 460f, 618f), true) },
			"UndoButton", "DoneButton"
		),
		["InvaderPage"] = new(
			new[] { new Page("Map", Box(14f, 14f, 923f, 590f)), new Page("Party", Box(1290f, 94f, 312f, 510f), true) }
		),
		["InvaderRoom"] = new(new[] { new Page("", Box(176f, 50f, 800f, 526f)) }),
		["EventScreen"] = new(new[] { new Page("", Box(84f, 20f, 984f, 604f), true) }),
		["RunCompleteScreen"] = new(new[] { new Page("", Box(66f, 80f, 1020f, 540f), true) })
	};

	private static readonly Page TallGear = new("Ship", Box(680f, 56f, 456f, 584f));

	// What stays on the left half needs no other place
	private static readonly Dictionary<string, Layout> TallLayouts = new()
	{
		["ShipSetup"] = new(
			new[] { new Page("Buy", Box(14f, 8f, 660f, 580f)), new Page("Ship", Box(680f, 8f, 456f, 580f)) },
			"ReadyToggle"
		)
		{
			Moved = new() { ["ReadyToggle"] = OutOfSight, ["PartyLabel"] = Box(504f, 536f, 160f, 24f) }
		},
		["MarketScreen"] = new(new[] { new Page("Buy", Box(14f, 8f, 670f, 628f)), TallGear }, "DoneButton")
		{
			Moved = new() { ["DoneButton"] = OutOfSight, ["WaitingLabel"] = Box(470f, 580f, 204f, 48f) }
		},
		["RewardScreen"] = new(new[] { new Page("Reward", Box(14f, 20f, 660f, 624f), true), TallGear }),
		["PackageScreen"] = new(new[] { new Page("Packages", Box(14f, 14f, 662f, 560f)), TallGear }, "GoButton", "EndButton")
	};

	private readonly Control _sheet;
	private readonly Layout _layout;
	private readonly bool _isTall;
	private readonly Control _window = new() { MouseFilter = MouseFilterEnum.Ignore };
	private readonly BoxContainer _side = new() { Vertical = true };
	private readonly List<Button> _tabs = new();
	private readonly List<(Button Copy, string Path)> _copies = new();

	private int _page;

	// =========================
	// OPENING
	// =========================

	// For screens that Run opens. On a PC it is only the screen.
	public static Node Wrap(Control sheet)
	{
		return FindLayout(sheet) is { } layout ? new SheetView(sheet, layout) : sheet;
	}

	// Null for a page that is shown as it is
	private static Layout FindLayout(Node page)
	{
		return FightInput.IsTouch ? Layouts.GetValueOrDefault(GetName(page))
			: SplitScreen.Open is { HasTallPages: true } ? TallLayouts.GetValueOrDefault(GetName(page))
			: null;
	}

	// For scenes that are opened by themselves: takes the screen out of them before it
	// is there. The rest, such as the backdrop, stays.
	public static void WrapIn(Node scene, string child)
	{
		if (FindLayout(scene) is not { } layout)
			return;

		var sheet = scene.GetNode<Control>(child);

		scene.RemoveChild(sheet);
		scene.AddChild(new SheetView(sheet, layout));
	}

	// The one that shows this screen, null on a PC
	public static SheetView Find(Control sheet) => sheet.GetParent()?.GetParent() as SheetView;

	private static string GetName(Node node)
	{
		return node.SceneFilePath != ""
			? node.SceneFilePath.GetFile().GetBaseName()
			: node.GetType().Name;
	}

	private SheetView(Control sheet, Layout layout)
	{
		_sheet = sheet;
		_layout = layout;
		_isTall = !FightInput.IsTouch;
		_side.Vertical = !_isTall;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

		// Only when there is something next to it that has to stay hidden
		_window.ClipContents = layout.Pages.Length > 1;
		AddChild(_window);
		_window.AddChild(sheet);

		// Before the screen is ready, because it may look where its parts are
		foreach (var (path, place) in layout.Moved)
			Move(sheet.GetNode(path), place);
	}

	private static void Move(Node node, Rect2 place)
	{
		if (node is Node2D sprite)
		{
			sprite.Position = place.Position;
			return;
		}

		var control = (Control)node;
		Vector2 size = place.HasArea()
			? place.Size
			: new Vector2(control.OffsetRight - control.OffsetLeft, control.OffsetBottom - control.OffsetTop);

		control.OffsetLeft = place.Position.X;
		control.OffsetTop = place.Position.Y;
		control.OffsetRight = place.Position.X + size.X;
		control.OffsetBottom = place.Position.Y + size.Y;
	}

	// Godot creates one of these without arguments when it loads the script
	public SheetView()
	{
	}

	public override void _Ready()
	{
		if (_sheet == null)
			return;

		_side.AddThemeConstantOverride("separation", (int)SideGap);
		_side.MouseFilter = MouseFilterEnum.Ignore;
		AddChild(_side);

		if (_layout.Pages.Length > 1)
		{
			for (int i = 0; i < _layout.Pages.Length; i++)
			{
				int index = i;
				Button tab = AddSideButton(_layout.Pages[i].Name);

				tab.ToggleMode = true;
				tab.AddToGroup(PadCursor.TabGroup);
				tab.Pressed += () => ShowPage(index);
				_tabs.Add(tab);
			}

			if (_isTall)
				_side.AddChild(PadSigns.CreateTabHint(22));
		}

		// Tabs are at the top, and buttons at the bottom
		if (_layout.Buttons.Length > 0)
		{
			_side.AddChild(new Control
			{
				SizeFlagsVertical = SizeFlags.ExpandFill,
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				MouseFilter = MouseFilterEnum.Ignore
			});
		}

		foreach (string path in _layout.Buttons)
			CopyButton(path);

		ShowPage(0);
	}

	private Button AddSideButton(string text)
	{
		var button = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(_isTall ? TallSideWidth : SideWidth, ButtonHeight),
			FocusMode = FocusModeEnum.None,
			ClipText = true
		};

		button.AddThemeFontSizeOverride("font_size", GetFontSize(text));
		_side.AddChild(button);
		return button;
	}

	private int GetFontSize(string text)
	{
		if (_isTall)
			return text.Length > LongName ? 21 : 28;

		return text.Length > LongName ? 15 : 21;
	}

	// Presses the one in the screen, which can be out of sight
	private void CopyButton(string path)
	{
		if (_sheet.GetNodeOrNull<Button>(path) is not { } source)
			return;

		Button copy = AddSideButton("");

		copy.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		copy.ToggleMode = source.ToggleMode;
		copy.Pressed += () =>
		{
			if (source.ToggleMode)
				source.ButtonPressed = copy.ButtonPressed;
			else
				source.EmitSignal(BaseButton.SignalName.Pressed);
		};
		_copies.Add((copy, path));
	}

	public void ShowPage(int index)
	{
		_page = index;

		for (int i = 0; i < _tabs.Count; i++)
			_tabs[i].SetPressedNoSignal(i == index);
	}

	// =========================
	// EVERY FRAME
	// =========================

	private Rect2 GetPart()
	{
		Page page = _layout.Pages[_page];

		if (!page.IsTrimmed)
			return page.Part;

		float top = page.Part.End.Y;
		float bottom = page.Part.Position.Y;

		foreach (Control child in _sheet.GetChildren().OfType<Control>())
			FindEdges(child, 0f, page.Part, ref top, ref bottom);

		return top < bottom
			? new Rect2(page.Part.Position.X, top, page.Part.Size.X, bottom - top)
			: page.Part;
	}

	// Only what can be seen counts, containers can be empty
	private static void FindEdges(Control control, float above, Rect2 part, ref float top, ref float bottom)
	{
		if (!control.Visible)
			return;

		Rect2 place = new(control.Position + new Vector2(0f, above), control.Size);

		if (control is Container and not PanelContainer)
		{
			foreach (Control child in control.GetChildren().OfType<Control>())
				FindEdges(child, place.Position.Y, part, ref top, ref bottom);

			return;
		}

		if (control is Label { Text: "" } || place.Position.X >= part.End.X || place.End.X <= part.Position.X ||
			place.Position.Y >= part.End.Y || place.End.Y <= part.Position.Y)
		{
			return;
		}

		top = Mathf.Min(top, Mathf.Max(place.Position.Y - TrimMargin, part.Position.Y));
		bottom = Mathf.Max(bottom, Mathf.Min(place.End.Y + TrimMargin, part.End.Y));
	}

	public override void _Process(double delta)
	{
		if (_sheet == null || !IsInstanceValid(_sheet))
			return;

		Rect2 room = SafeRoom.Get(this).Grow(-SideGap);
		Rect2 part = GetPart();
		Vector2 corner = room.Position;

		if (_isTall)
		{
			_side.Position = corner with { Y = TallTop };
			_side.Size = new Vector2(room.Size.X, ButtonHeight);
			room = room.GrowSide(Side.Top, -TallTop - (_side.GetChildCount() > 0 ? ButtonHeight : 0f));
		}
		else
		{
			_side.Position = corner;
			_side.Size = new Vector2(SideWidth, room.Size.Y);

			if (_side.GetChildCount() > 0)
				room = room.GrowSide(Side.Left, -SideWidth - SideGap);
		}

		float scale = Mathf.Min(Mathf.Min(room.Size.X / part.Size.X, room.Size.Y / part.Size.Y), _isTall ? TallBiggest : Biggest);
		Vector2 seen = part.Size * scale;
		Vector2 free = room.Size - seen;

		// Right below the bar, or the eye has to look for it
		if (_isTall)
			free.Y = Mathf.Min(free.Y, SideGap * 4f);

		_window.Position = (room.Position + free / 2f).Floor() - new Vector2(0f, FindKeyboardShift(scale));
		_window.Size = seen;
		_sheet.Size = SheetSize;
		_sheet.Scale = Vector2.One * scale;
		_sheet.Position = -part.Position * scale;

		// A screen can hide itself, for example behind a market
		_side.Visible = _sheet.Visible;

		foreach (var (copy, path) in _copies)
		{
			var source = _sheet.GetNode<Button>(path);

			copy.Visible = source.Visible;
			copy.Disabled = source.Disabled;

			if (copy.Text != source.Text)
			{
				copy.Text = source.Text;
				copy.AddThemeFontSizeOverride("font_size", GetFontSize(source.Text));
			}

			if (source.ToggleMode)
				copy.SetPressedNoSignal(source.ButtonPressed);
		}
	}

	// The keyboard covers the lower half, so the field that somebody types in goes up
	private float FindKeyboardShift(float scale)
	{
		if (!DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard) ||
			DisplayServer.VirtualKeyboardGetHeight() <= 0 ||
			GetViewport().GuiGetFocusOwner() is not LineEdit field ||
			!_sheet.IsAncestorOf(field))
		{
			return 0f;
		}

		float keyboard = DisplayServer.VirtualKeyboardGetHeight() * Size.Y / DisplayServer.WindowGetSize().Y;
		float bottom = field.GetGlobalRect().End.Y + _shift;

		_shift = Mathf.Max(bottom + 14f * scale - (Size.Y - keyboard), 0f);
		return _shift;
	}

	private float _shift;
}
