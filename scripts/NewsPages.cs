using Godot;

// The panel that shows the pages of News, one after the other.
public partial class NewsPages : VBoxContainer
{
	private const float TextHeight = 66f;

	private readonly NewsPage[] _pages;
	private readonly ColorRect _picture = new()
	{
		Color = new Color(0.02f, 0.03f, 0.055f),
		CustomMinimumSize = NewsPicture.PictureSize
	};
	private readonly Label _title = Popup.CreateLabel("", 20, UiStyle.Power);
	private readonly Label _text = Popup.CreateLabel("", 17, Colors.White);
	private readonly Label _count = Popup.CreateLabel("", 15, UiStyle.Quiet);
	private readonly Button _back = CreateButton("Back");
	private readonly Button _next = CreateButton("");

	private Popup _popup;
	private int _index;

	public static void Open(Node parent, NewsPage[] pages)
	{
		var content = new NewsPages(pages);
		var buttons = new HBoxContainer();

		content._count.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		content._back.Pressed += () => content.ShowPage(content._index - 1);
		content._next.Pressed += content.OnNextPressed;
		buttons.AddThemeConstantOverride("separation", 10);
		buttons.AddChild(content._count);
		buttons.AddChild(content._back);
		buttons.AddChild(content._next);

		content._popup = Popup.Open(parent, "What's new", content, buttons);
		content.ShowPage(0);
	}

	private NewsPages(NewsPage[] pages)
	{
		_pages = pages;
		AddThemeConstantOverride("separation", 10);

		foreach (Label label in new[] { _title, _text })
		{
			label.HorizontalAlignment = HorizontalAlignment.Center;
			label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		}

		_text.CustomMinimumSize = new Vector2(0f, TextHeight);
		AddChild(_title);
		AddChild(_picture);
		AddChild(_text);
	}

	// Godot creates one of these without arguments when it loads the script
	public NewsPages()
	{
	}

	private static Button CreateButton(string text)
	{
		return new Button { Text = text, CustomMinimumSize = new Vector2(140f, 36f) };
	}

	// They name keys, and those of a controller are others
	public override void _EnterTree() => KeyBindings.Changed += OnKeysChanged;
	public override void _ExitTree() => KeyBindings.Changed -= OnKeysChanged;

	private void OnKeysChanged() => ShowPage(_index);

	// Only pages that were really shown count as seen, so closing early leaves
	// the others for the next start
	private void ShowPage(int index)
	{
		NewsPage page = _pages[index];
		bool isLast = index == _pages.Length - 1;

		_index = index;
		_title.Text = page.Title;
		_text.Text = page.Text();
		_count.Text = _pages.Length > 1 ? Words.T($"{index + 1} of {_pages.Length}") : "";
		_back.Visible = index > 0;
		_next.Text = isLast ? "Got it" : "Next";

		foreach (Node child in _picture.GetChildren())
			child.QueueFree();

		_picture.AddChild(page.CreatePicture());
		Progress.SetSeen(page.Id);
	}

	private void OnNextPressed()
	{
		if (_index == _pages.Length - 1)
			_popup.Close();
		else
			ShowPage(_index + 1);
	}
}
