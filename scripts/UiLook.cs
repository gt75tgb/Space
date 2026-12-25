using System.Collections.Generic;
using Godot;

// How menus and the fight screen look on a PC. It follows the style of the pictures: with
// those on paper everything is a page of a logbook, and with the classic ones it is made of
// gunmetal, like a hull. Phones always keep the look that is in ui/theme.tres.
//
// It changes the theme of the project itself, so scenes only need the name of a kind of text
// or button (QuietLabel, CreditsLabel, TitleLabel, BigTitle, SpaceLabel, MainButton,
// CardButton, SlotButton, PopupBox). Colors in code go through UiStyle.SetTextColor or Ink.
public static class UiLook
{
	public static bool IsLogbook { get; private set; }
	public static bool IsGunmetal { get; private set; }
	public static bool IsPlain => !IsLogbook && !IsGunmetal;

	// Texts remember the color that they were given, for when another look is chosen
	public static readonly StringName TextColor = "text_color";

	// For big words, null for the same font as everything else
	public static Font TitleFont { get; private set; }

	// From this size on a text is a title
	public const int TitleSize = 22;

	// Text straight on space, in fights and in the story
	public static Color SpaceText => IsLogbook ? Chalk : IsGunmetal ? Bone : new Color(0.88f, 0.93f, 1f);

	public static readonly Color Paper = new("e2dfd4");
	public static readonly Color Card = new("edeae1");
	public static readonly Color SlotPaper = new("f6f4ed");
	public static readonly Color DimPaper = new("b5b2a8");
	public static readonly Color Ink = new("25242c");
	public static readonly Color Pencil = new("56545f");
	public static readonly Color FaintPencil = new("85828a");
	public static readonly Color Chalk = new("efece3");
	public static readonly Color RedPencil = new("b3302a");
	public static readonly Color BluePen = new("2456a6");

	public static readonly Color Ground = new("161413");
	public static readonly Color Plate = new("282423");
	public static readonly Color Well = new("1d1a19");
	public static readonly Color DarkEdge = new("0a0909");
	public static readonly Color LightEdge = new("6a625c");
	public static readonly Color Bone = new("ece5d8");
	public static readonly Color DimBone = new("b3a99c");
	public static readonly Color FaintBone = new("857c72");
	public static readonly Color DarkText = new("1a1716");
	public static readonly Color SlotPlate = new("4a4541");
	public static readonly Color SlotEdge = new("57504a");
	public static readonly Color Unlit = new("2b2725");
	public static readonly Color LitTop = new("f4eee2");
	public static readonly Color LitBottom = new("d9d0c0");

	// Not brighter, or it looks like the yellow of targets
	public static readonly Color Copper = new("d9793f");

	private const string Fonts = "res://ui/fonts/";

	// Window is what everything is in, because what is open changes right away
	public static void Apply(Window window)
	{
		if (FightInput.IsTouch)
			return;

		bool isLogbook = Settings.Style != VisualStyle.Classic;

		if (isLogbook ? IsLogbook : IsGunmetal)
			return;

		bool isFirst = IsPlain;

		IsLogbook = isLogbook;
		IsGunmetal = !isLogbook;

		var looks = new Theme();
		Theme project = ThemeDB.GetProjectTheme();

		if (isLogbook)
			FillLogbook(looks);
		else
			FillGunmetal(looks);

		project.DefaultFont = looks.DefaultFont;

		// Everything at once, because every change reaches all that is on the screen
		project.MergeWith(looks);

		if (isLogbook)
			Pointer.Apply(window, BluePen, SlotPaper);
		else
			Pointer.Apply(window, Copper, DarkEdge);

		if (!isFirst)
			Refresh(window);
	}

	private static void Refresh(Node node)
	{
		if (node is Control control)
		{
			if (control.HasMeta(TextColor))
				UiStyle.SetTextColor(control, control.GetMeta(TextColor).AsColor());

			control.QueueRedraw();
		}

		if (node is ILooks looks)
			looks.RefreshLook();

		foreach (Node child in node.GetChildren())
			Refresh(child);
	}

	// =========================
	// LOGBOOK
	// =========================

	private static void FillLogbook(Theme theme)
	{
		TitleFont = GD.Load<Font>(Fonts + "PatrickHandSC-Fitted.ttf");
		theme.DefaultFont = GD.Load<Font>(Fonts + "PatrickHand-Fitted.ttf");

		var light = new Color("8d8a88");
		var white = Colors.White;
		var none = new StyleBoxEmpty();

		StyleBox normal = new DraftBox(Card, Ink).WithMargins(12f, 4f);
		StyleBox hover = new DraftBox(white, Ink, 2.4f, true).WithMargins(12f, 4f);
		StyleBox solid = new DraftBox(Ink, Ink, 2.4f).WithMargins(12f, 4f);
		StyleBox off = new DraftBox(new Color("dedacf"), light, 1f).WithMargins(12f, 4f);
		StyleBox focus = new DraftBox(Colors.Transparent, Ink, 2.4f).WithMargins(12f, 4f);

		FillButtons(theme, normal, hover, solid, off, focus);
		SetButtonColors(theme, new[] { "Button", "OptionButton", "CheckButton" }, Ink, Ink, Card, FaintPencil);
		SetButtonColors(theme, new[] { "CardButton", "SlotButton" }, Ink, Ink, Ink, FaintPencil);

		theme.SetStylebox("pressed", "CheckButton", normal);
		theme.SetStylebox("hover_pressed", "CheckButton", hover);
		theme.SetColor("font_pressed_color", "CheckButton", Ink);
		theme.SetColor("font_hover_pressed_color", "CheckButton", Ink);

		theme.SetStylebox("normal", "MainButton", solid);
		theme.SetStylebox("hover", "MainButton", new DraftBox(new Color("3f3d49"), Ink, 3f).WithMargins(12f, 4f));
		SetButtonColors(theme, new[] { "MainButton" }, Card, white, Card, FaintPencil);

		foreach (string state in new[] { "pressed", "hover_pressed" })
			theme.SetStylebox(state, "CardButton", new DraftBox(white, Ink, 3f, true).WithMargins(12f, 4f));

		theme.SetStylebox("normal", "SlotButton", new DraftBox(SlotPaper, Pencil, 1.2f, false, 3f));
		theme.SetStylebox("disabled", "SlotButton", new DraftBox(Paper, light, 1f, false, 3f));

		foreach (string state in new[] { "hover", "pressed", "hover_pressed" })
			theme.SetStylebox(state, "SlotButton", new DraftBox(white, Ink, 2.2f, true, 3f));

		theme.SetStylebox("focus", "SlotButton", none);
		theme.SetStylebox("focus", "CardButton", none);

		StyleBox panel = new DraftBox(Card, Ink).WithMargins(16f, 13f);

		theme.SetStylebox("panel", "Panel", panel);
		theme.SetStylebox("panel", "PanelContainer", panel);
		theme.SetTypeVariation("PopupBox", "PanelContainer");
		theme.SetStylebox("panel", "PopupBox", new DraftBox(Card, Ink).WithMargins(18f, 15f));
		theme.SetStylebox("panel", "TooltipPanel", new DraftBox(SlotPaper, Ink).WithMargins(13f, 10f));
		theme.SetStylebox("panel", "PopupMenu", new DraftBox(SlotPaper, Ink).WithMargins(13f, 10f));
		theme.SetStylebox("hover", "PopupMenu", new StyleBoxFlat { BgColor = new Color(Ink, 0.14f) });

		theme.SetStylebox("normal", "LineEdit", new DraftBox(SlotPaper, Pencil, 1.2f).WithMargins(12f, 4f));
		theme.SetStylebox("focus", "LineEdit", focus);
		theme.SetStylebox("read_only", "LineEdit", off);

		theme.SetStylebox("background", "ProgressBar", new StyleBoxFlat { BgColor = Card, BorderColor = Ink }.WithBorder(1));
		theme.SetStylebox("fill", "ProgressBar", new StyleBoxFlat { BgColor = Pencil });

		var track = new StyleBoxFlat { BgColor = SlotPaper, BorderColor = Ink, ContentMarginTop = 4f, ContentMarginBottom = 4f };

		FillSlider(theme, track.WithBorder(1), Pencil, SlotPaper, Ink);
		FillTexts(theme, Ink, Pencil, new Color("725000"), Ink);
		FillIcons(theme, Ink, SlotPaper, new Color("1f6b35"), light);
	}

	// =========================
	// GUNMETAL
	// =========================

	private static void FillGunmetal(Theme theme)
	{
		TitleFont = Fit("SairaStencilOne-Regular.ttf");
		theme.DefaultFont = Fit("SairaSemiCondensed-Medium.ttf");

		var none = new StyleBoxEmpty();
		var hoverLight = new Color("8f857b");

		StyleBox normal = new PlateBox(DarkEdge, new Color("3d3835"), new Color("2d2927"), LightEdge).WithMargins(12f, 4f);
		StyleBox hover = new PlateBox(DarkEdge, new Color("5a524c"), new Color("453f3a"), hoverLight).WithMargins(12f, 4f);
		StyleBox lit = new PlateBox(DarkEdge, LitTop, LitBottom, Colors.White).WithMargins(12f, 4f);
		StyleBox off = new PlateBox(DarkEdge, new Color("211e1d"), new Color("211e1d"), Colors.Transparent).WithMargins(12f, 4f);
		StyleBox focus = new PlateBox(Colors.Transparent, Colors.Transparent, Colors.Transparent, Bone).WithMargins(12f, 4f);

		FillButtons(theme, normal, hover, lit, off, focus);
		SetButtonColors(theme, new[] { "Button", "OptionButton", "CheckButton" }, Bone, Colors.White, DarkText, FaintBone);
		SetButtonColors(theme, new[] { "CardButton", "SlotButton" }, Bone, Colors.White, Colors.White, FaintBone);

		theme.SetStylebox("pressed", "CheckButton", normal);
		theme.SetStylebox("hover_pressed", "CheckButton", hover);
		theme.SetColor("font_pressed_color", "CheckButton", Bone);
		theme.SetColor("font_hover_pressed_color", "CheckButton", Colors.White);

		theme.SetStylebox("normal", "MainButton", lit);
		theme.SetStylebox("hover", "MainButton", new PlateBox(DarkEdge, Colors.White, LitTop, Colors.White).WithMargins(12f, 4f));
		SetButtonColors(theme, new[] { "MainButton" }, DarkText, DarkText, DarkText, FaintBone);

		foreach (string state in new[] { "pressed", "hover_pressed" })
			theme.SetStylebox(state, "CardButton", new PlateBox(Bone, new Color("5a524c"), new Color("453f3a"), hoverLight).WithMargins(12f, 4f));

		theme.SetStylebox("normal", "SlotButton", new PlateBox(SlotEdge, SlotPlate, SlotPlate, Colors.Transparent, 5f, 1.5f));
		theme.SetStylebox("disabled", "SlotButton", new PlateBox(new Color("3a3532"), Well, Well, Colors.Transparent, 5f, 1.5f));

		foreach (string state in new[] { "hover", "pressed", "hover_pressed" })
			theme.SetStylebox(state, "SlotButton", new PlateBox(Bone, new Color("5e5751"), new Color("5e5751"), Colors.Transparent, 5f, 2f));

		theme.SetStylebox("focus", "SlotButton", none);
		theme.SetStylebox("focus", "CardButton", none);

		StyleBox panel = new PlateBox(DarkEdge, Plate, Plate, LightEdge, 12f).WithMargins(16f, 12f);
		StyleBox note = new PlateBox(LightEdge, Well, Well, Colors.Transparent, 6f, 1.5f).WithMargins(12f, 9f);

		theme.SetStylebox("panel", "Panel", panel);
		theme.SetStylebox("panel", "PanelContainer", panel);
		theme.SetTypeVariation("PopupBox", "PanelContainer");
		theme.SetStylebox("panel", "PopupBox", new PlateBox(DarkEdge, Plate, Plate, LightEdge, 14f).WithMargins(18f, 14f));
		theme.SetStylebox("panel", "TooltipPanel", note);
		theme.SetStylebox("panel", "PopupMenu", note);
		theme.SetStylebox("hover", "PopupMenu", new StyleBoxFlat { BgColor = new Color("453f3a") });

		theme.SetStylebox("normal", "LineEdit", new PlateBox(SlotEdge, Well, Well, Colors.Transparent, 6f, 1.5f).WithMargins(12f, 4f));
		theme.SetStylebox("focus", "LineEdit", new PlateBox(Bone, Well, Well, Colors.Transparent, 6f, 1.5f).WithMargins(12f, 4f));
		theme.SetStylebox("read_only", "LineEdit", off);

		theme.SetStylebox("background", "ProgressBar", new StyleBoxFlat { BgColor = Well, BorderColor = DarkEdge }.WithBorder(2));
		theme.SetStylebox("fill", "ProgressBar", new StyleBoxFlat { BgColor = DimBone });

		var track = new StyleBoxFlat { BgColor = Well, BorderColor = DarkEdge, ContentMarginTop = 4f, ContentMarginBottom = 4f };

		FillSlider(theme, track.WithBorder(1), DimBone, Bone, DarkEdge);
		FillTexts(theme, Bone, DimBone, new Color("ffd159"), Bone);
		FillIcons(theme, Bone, Well, new Color("80f28c"), FaintBone);
	}

	// Its lines are very high, and many cards have four of them
	private static Font Fit(string file) => new FontVariation
	{
		BaseFont = GD.Load<Font>(Fonts + file),
		SpacingTop = -1,
		SpacingBottom = -2
	};

	// =========================
	// BOTH
	// =========================

	private static StyleBoxFlat WithBorder(this StyleBoxFlat box, int width)
	{
		box.SetBorderWidthAll(width);
		return box;
	}

	private static void FillButtons(Theme theme, StyleBox normal, StyleBox hover, StyleBox pressed, StyleBox off, StyleBox focus)
	{
		foreach (string type in new[] { "MainButton", "CardButton", "SlotButton" })
			theme.SetTypeVariation(type, "Button");

		foreach (string type in new[] { "Button", "OptionButton", "CheckButton", "CardButton", "MainButton", "SlotButton" })
		{
			theme.SetStylebox("normal", type, normal);
			theme.SetStylebox("hover", type, hover);
			theme.SetStylebox("pressed", type, pressed);
			theme.SetStylebox("hover_pressed", type, pressed);
			theme.SetStylebox("disabled", type, off);
			theme.SetStylebox("focus", type, type == "CheckButton" ? new StyleBoxEmpty() : focus);
		}
	}

	private static void SetButtonColors(Theme theme, string[] types, Color normal, Color hover, Color pressed, Color off)
	{
		foreach (string type in types)
		{
			theme.SetColor("font_color", type, normal);
			theme.SetColor("font_focus_color", type, normal);
			theme.SetColor("font_hover_color", type, hover);
			theme.SetColor("font_pressed_color", type, pressed);
			theme.SetColor("font_hover_pressed_color", type, pressed);
			theme.SetColor("font_disabled_color", type, off);
		}
	}

	private static void FillTexts(Theme theme, Color text, Color quiet, Color credits, Color title)
	{
		foreach (string type in new[] { "QuietLabel", "CreditsLabel", "TitleLabel", "BigTitle", "SpaceLabel", "StoryLabel" })
			theme.SetTypeVariation(type, "Label");

		theme.SetColor("font_color", "Label", text);
		theme.SetColor("font_color", "QuietLabel", quiet);
		theme.SetColor("font_color", "StoryLabel", text);
		theme.SetColor("font_color", "CreditsLabel", credits);
		theme.SetColor("font_color", "TitleLabel", title);
		theme.SetColor("font_color", "BigTitle", title);
		theme.SetColor("font_outline_color", "BigTitle", Colors.Transparent);
		theme.SetColor("font_color", "SpaceLabel", SpaceText);
		theme.SetFont("font", "TitleLabel", TitleFont);
		theme.SetFont("font", "BigTitle", TitleFont);
		theme.SetColor("font_color", "TooltipLabel", text);

		theme.SetColor("font_color", "PopupMenu", text);
		theme.SetColor("font_hover_color", "PopupMenu", text);
		theme.SetColor("font_disabled_color", "PopupMenu", new Color(quiet, 0.7f));

		theme.SetColor("font_color", "LineEdit", text);
		theme.SetColor("font_uneditable_color", "LineEdit", quiet);
		theme.SetColor("font_placeholder_color", "LineEdit", new Color(quiet, 0.8f));
		theme.SetColor("caret_color", "LineEdit", text);
		theme.SetColor("selection_color", "LineEdit", new Color(quiet, 0.4f));
		theme.SetColor("font_selected_color", "LineEdit", text);
	}

	private static void FillSlider(Theme theme, StyleBox track, Color fill, Color knob, Color edge)
	{
		theme.SetStylebox("slider", "HSlider", track);

		foreach (string state in new[] { "grabber_area", "grabber_area_highlight" })
			theme.SetStylebox(state, "HSlider", new StyleBoxFlat { BgColor = fill, ContentMarginTop = 4f, ContentMarginBottom = 4f });

		Texture2D picture = Draw(12, 20, $"<path d='M1 1H11V15L6 19L1 15Z' fill='{Html(knob)}' stroke='{Html(edge)}' stroke-width='1.6'/>");

		foreach (string state in new[] { "grabber", "grabber_highlight", "grabber_disabled" })
			theme.SetIcon(state, "HSlider", picture);
	}

	// Switches and arrows. Those of Godot are made for dark gray.
	private static void FillIcons(Theme theme, Color line, Color back, Color on, Color off)
	{
		foreach (var (state, isOn, color) in new[]
		{
			("checked", true, line),
			("unchecked", false, line),
			("checked_disabled", true, off),
			("unchecked_disabled", false, off)
		})
		{
			int x = isOn ? 21 : 3;
			Color knob = isOn && color == line ? on : color;

			theme.SetIcon(state, "CheckButton", Draw(40, 22,
				$"<rect x='1' y='2' width='38' height='18' fill='{Html(back)}' stroke='{Html(color)}' stroke-width='1.6'/>" +
				$"<rect x='{x + 1}' y='5' width='15' height='12' fill='{Html(knob)}'/>"));
		}

		theme.SetIcon("arrow", "OptionButton", Draw(14, 14, "<path d='M2 4L7 10L12 4' fill='none' stroke='white' stroke-width='2'/>"));
		theme.SetConstant("modulate_arrow", "OptionButton", 1);
		theme.SetConstant("arrow_margin", "OptionButton", 12);
		theme.SetIcon("radio_checked", "PopupMenu", Draw(14, 14, $"<circle cx='7' cy='7' r='5' fill='{Html(line)}'/>"));
		theme.SetIcon("radio_unchecked", "PopupMenu", Draw(14, 14, $"<circle cx='7' cy='7' r='5' fill='none' stroke='{Html(line)}' stroke-width='1.4'/>"));
	}

	private static string Html(Color color) => $"#{color.ToHtml(false)}";

	private static Texture2D Draw(int width, int height, string shapes)
	{
		return DpiTexture.CreateFromString(
			$"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}'>{shapes}</svg>"
		);
	}

	// =========================
	// COLORS
	// =========================

	// Bars on paper: what a pencil of this color leaves behind, and its lines on top of that
	public static Color Shade(Color color) => color.Lerp(Card, 0.22f).Darkened(0.06f);

	public static Color Stroke(Color color) => color.Darkened(0.42f);

	// What can't be had yet is see-through. On paper that would be too pale to read.
	public static Color Waiting(float alpha) => new(1f, 1f, 1f, IsLogbook ? Mathf.Lerp(alpha, 1f, 0.45f) : alpha);

	// Text on a picture or a bar, and the edge around it that keeps it readable
	public static Color OverPicture => IsLogbook ? Ink : Colors.White;
	public static Color Halo => IsLogbook ? SlotPaper : IsGunmetal ? DarkEdge : Colors.Black;

	private static readonly Dictionary<Color, Color> _onPaper = new();
	private static readonly Dictionary<Color, Color> _onPlates = new();

	// Colors are written for a dark screen. This is the one with the same meaning that can be
	// read on what is behind texts in this look.
	public static Color Adapt(Color color)
	{
		if (IsPlain)
			return color;

		Dictionary<Color, Color> known = IsLogbook ? _onPaper : _onPlates;

		if (!known.TryGetValue(color, out Color adapted))
			known[color] = adapted = IsLogbook ? PutOnPaper(color) : PutOnPlate(color);

		return adapted;
	}

	// Below this difference between its parts a color is a gray
	private const float GrayRange = 0.2f;

	// How much lighter or darker than its background a text has to be
	private const float Contrast = 5f;

	private static Color PutOnPaper(Color color)
	{
		if (GetRange(color) < GrayRange)
		{
			float light = color.Luminance;
			return new Color(light > 0.75f ? Ink : light > 0.5f ? Pencil : FaintPencil, color.A);
		}

		color.ToHsv(out float hue, out float saturation, out float value);
		saturation = Mathf.Max(saturation, 0.68f);

		Color dark = Color.FromHsv(hue, saturation, value, color.A);

		while (Compare(dark, Card) < Contrast && value > 0.05f)
			dark = Color.FromHsv(hue, saturation, value -= 0.03f, color.A);

		return dark;
	}

	private static Color PutOnPlate(Color color)
	{
		if (GetRange(color) < GrayRange)
		{
			float light = color.Luminance;
			return new Color(light > 0.75f ? Bone : light > 0.5f ? DimBone : FaintBone, color.A);
		}

		Color bright = color;

		for (int i = 0; i < 10 && Compare(bright, Plate) < Contrast; i++)
			bright = bright.Lightened(0.08f);

		return bright;
	}

	private static float GetRange(Color color)
	{
		return Mathf.Max(color.R, Mathf.Max(color.G, color.B)) - Mathf.Min(color.R, Mathf.Min(color.G, color.B));
	}

	// The same formula that is used for websites, from 1 to 21
	private static float Compare(Color one, Color other)
	{
		float a = Measure(one);
		float b = Measure(other);
		return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
	}

	private static float Measure(Color color)
	{
		Color linear = color.SrgbToLinear();
		return 0.2126f * linear.R + 0.7152f * linear.G + 0.0722f * linear.B;
	}
}
