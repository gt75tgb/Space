using System.Linq;
using Godot;

// Letters to pick with a controller. Opens when a field for text is clicked with one, and
// writes right into that field.
public partial class PadKeyboard : VBoxContainer
{
	private static readonly Vector2 KeySize = new(52f, 42f);

	// The last ones are for addresses, and for names in the languages of the game
	private static readonly string[] Lines = { "1234567890", "qwertyuiop", "asdfghjkl-", "zxcvbnm.:_", "åäöéèçñüáó" };

	private readonly LineEdit _field;
	private readonly string _before;
	private readonly Label _shown = Popup.CreateLabel("", 22, Colors.White);
	private readonly System.Collections.Generic.List<Button> _letters = new();

	private Popup _popup;
	private bool _isBig;
	private bool _isDone;

	public static void Open(LineEdit field)
	{
		var content = new PadKeyboard(field);
		var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };

		buttons.AddThemeConstantOverride("separation", 10);
		content.AddKey(buttons, "Paste", 120f, () => content.Write(DisplayServer.ClipboardGet().Trim()));
		content.AddKey(buttons, "Cancel", 120f, () => content._popup.Close());
		content.AddKey(buttons, "Done", 140f, content.Finish).ThemeTypeVariation = "MainButton";
		content._popup = Popup.Open(field, field.PlaceholderText, content, buttons);
	}

	private PadKeyboard(LineEdit field)
	{
		_field = field;
		_before = field.Text;
		AddThemeConstantOverride("separation", 6);

		_shown.HorizontalAlignment = HorizontalAlignment.Center;
		_shown.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
		_shown.CustomMinimumSize = new Vector2(0f, 40f);
		_shown.ClipText = true;
		AddChild(_shown);

		foreach (string line in Lines)
		{
			var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };

			row.AddThemeConstantOverride("separation", 6);

			foreach (char letter in line)
			{
				Button key = AddKey(row, letter.ToString(), KeySize.X, null);

				key.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
				key.Pressed += () => Write(key.Text);
				_letters.Add(key);
			}

			AddChild(row);
		}

		// Names and codes start there, and not with a number
		_letters[Lines[0].Length].AddToGroup(PadCursor.FirstGroup);

		var last = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };

		last.AddThemeConstantOverride("separation", 6);
		AddKey(last, "Big letters", 150f, SwitchSize);
		AddKey(last, "Space bar", 220f, () => Write(" "));
		AddKey(last, "Delete", 150f, Delete);
		AddChild(last);

		Label hint = Popup.CreateLabel(Words.T($"{PadSigns.GetName(JoyButton.X)} deletes the last letter"), 14, UiStyle.Quiet);
		hint.HorizontalAlignment = HorizontalAlignment.Center;
		AddChild(hint);
		ShowText();
	}

	// Godot creates one of these without arguments when it loads the script
	public PadKeyboard()
	{
	}

	private Button AddKey(Container row, string text, float width, System.Action press)
	{
		var key = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(width, KeySize.Y),
			FocusMode = FocusModeEnum.None
		};

		if (press != null)
			key.Pressed += press;

		// Much faster than going to the button for it
		key.GuiInput += @event =>
		{
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
				Delete();
		};
		row.AddChild(key);
		return key;
	}

	// Closing it in any other way than with "Done" changes nothing
	public override void _ExitTree()
	{
		if (!_isDone && _field != null && IsInstanceValid(_field) && _field.Text != _before)
			Change(_before);
	}

	private void Write(string text) => Change(_field.Text + text);

	private void Delete()
	{
		if (_field.Text != "")
			Change(_field.Text[..^1]);
	}

	private void Change(string text)
	{
		if (_field.MaxLength > 0 && text.Length > _field.MaxLength)
			text = text[.._field.MaxLength];

		_field.Text = text;
		_field.EmitSignal(LineEdit.SignalName.TextChanged, text);
		ShowText();
	}

	private void ShowText() => _shown.Text = _field.Text + "|";

	private void SwitchSize()
	{
		_isBig = !_isBig;

		foreach (Button key in _letters)
			key.Text = _isBig ? key.Text.ToUpperInvariant() : key.Text.ToLowerInvariant();
	}

	// Like Enter
	private void Finish()
	{
		LineEdit field = _field;

		_isDone = true;
		_popup.Close();
		field.EmitSignal(LineEdit.SignalName.TextSubmitted, field.Text);
	}
}
