using System;
using Godot;

// A few pages of story with a picture each: the opening, and what comes after a run that was
// won, before the page with the numbers. Every player reads them at their own speed. The
// logbook shows the same pages again.
public partial class EndingPages : Control
{
	private const float TextWidth = 860f;
	private const float TextHeight = 168f;

	// Seconds until the text of a page is there
	private const double FadeTime = 0.9;

	private static readonly Color BackColor = new(0.008f, 0.012f, 0.025f);

	private readonly EndingPage[] _pages;
	private readonly Action _onClosed;
	private readonly VBoxContainer _rows = new();
	private readonly Control _place = new() { CustomMinimumSize = EndingPicture.PictureSize };
	private readonly Label _text = Popup.CreateSpaceLabel("", 17, Colors.White);
	private readonly Label _count = Popup.CreateSpaceLabel("", 15, UiStyle.Quiet);
	private readonly Button _back = CreateButton("Back");
	private readonly Button _next = CreateButton("Next");
	private readonly Button _skip = CreateButton("Skip");

	private int _index;
	private double _age;

	public EndingPages(string name, EndingPage[] pages, Action onClosed)
	{
		_pages = pages;
		_onClosed = onClosed;
		SetAnchorsPreset(LayoutPreset.FullRect);

		var back = new ColorRect { Color = BackColor };
		var center = new PopupRoom();
		Label title = Popup.CreateSpaceLabel(name, 28, UiStyle.Power);
		var buttons = new HBoxContainer();

		back.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(back);
		AddChild(center);
		center.AddChild(_rows);

		title.HorizontalAlignment = HorizontalAlignment.Center;
		_text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_text.HorizontalAlignment = HorizontalAlignment.Center;
		_text.VerticalAlignment = VerticalAlignment.Center;
		_text.CustomMinimumSize = new Vector2(TextWidth, TextHeight);
		_rows.AddThemeConstantOverride("separation", 10);
		_rows.AddChild(title);
		_rows.AddChild(_place);
		_rows.AddChild(_text);
		_rows.AddChild(buttons);

		_count.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		buttons.AddThemeConstantOverride("separation", 10);
		buttons.AddChild(_count);

		foreach (Button button in new[] { _skip, _back, _next })
			buttons.AddChild(button);

		_back.Name = "BackButton";
		_next.AddToGroup(PadCursor.FirstGroup);
		_skip.Pressed += Close;
		_back.Pressed += () => ShowPage(_index - 1);
		_next.Pressed += OnNextPressed;
		ShowPage(0);
	}

	// Godot creates one of these without arguments when it loads the script
	public EndingPages()
	{
	}

	private static Button CreateButton(string text)
	{
		return new Button { Text = text, CustomMinimumSize = new Vector2(130f, 38f) };
	}

	private void ShowPage(int index)
	{
		_index = index;
		_age = 0.0;
		_text.Text = _pages[index].Text;
		_text.Modulate = Colors.Transparent;
		_count.Text = Words.T($"{index + 1} of {_pages.Length}");
		_back.Visible = index > 0;
		_skip.Visible = index < _pages.Length - 1;
		_next.Text = index == _pages.Length - 1 ? "Done" : "Next";

		foreach (Node child in _place.GetChildren())
			child.QueueFree();

		_place.AddChild(_pages[index].CreatePicture());
	}

	public override void _Process(double delta)
	{
		_age += delta;
		_text.Modulate = new Color(1f, 1f, 1f, (float)Mathf.Clamp(_age / FadeTime, 0.0, 1.0));
	}

	private void OnNextPressed()
	{
		if (_index == _pages.Length - 1)
			Close();
		else
			ShowPage(_index + 1);
	}

	private void Close()
	{
		QueueFree();
		_onClosed?.Invoke();
	}
}
