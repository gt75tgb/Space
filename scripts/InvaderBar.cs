using Godot;

// The bottom of the screen for an invader: what they fly, how long its guns can still fire and
// when its main attack is ready. Without an enemy it has the buttons to take one over.
public partial class InvaderBar : VBoxContainer
{
	private const float Width = 380f;
	private const float Bottom = 14f;
	private const float RowHeight = 17f;
	private const float ButtonHeight = 44f;

	private static readonly Color ChargeColor = new(1f, 0.72f, 0.4f);

	// Until it has filled up a bit again
	private static readonly Color EmptyColor = new(0.55f, 0.5f, 0.5f);
	private static readonly Color StrikeColor = new(1f, 0.5f, 0.55f);

	private readonly FightView _view;
	private Label _name;
	private StatBar _life;
	private StatBar _charge;
	private StatBar _strike;
	private Label _hint;
	private HBoxContainer _buttons;
	private Button _take;

	// The longest pause that was seen since this one was taken over, for the bar
	private double _longestPause;
	private long _shown;

	public InvaderBar(FightView view)
	{
		_view = view;
	}

	// Godot creates one of these without arguments when it loads the script
	public InvaderBar()
	{
	}

	public override void _Ready()
	{
		if (_view == null)
			return;

		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsPreset(LayoutPreset.CenterBottom);
		GrowVertical = GrowDirection.Begin;
		OffsetLeft = -Width / 2f;
		OffsetRight = Width / 2f;
		OffsetTop = OffsetBottom = -Bottom;
		AddThemeConstantOverride("separation", 4);

		_name = AddLabel(18);
		_name.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
		_life = AddBar();
		_charge = AddBar();
		_strike = AddBar();

		_buttons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = AlignmentMode.Center };
		_buttons.AddThemeConstantOverride("separation", 8);
		AddChild(_buttons);
		AddButton("◀", 64f).Pressed += () => _view.ChangeCandidate(-1);
		_take = AddButton("", 220f);
		_take.Pressed += _view.TakeCandidate;
		AddButton("▶", 64f).Pressed += () => _view.ChangeCandidate(1);

		_hint = AddLabel(13);
	}

	private Label AddLabel(int size)
	{
		var label = new Label
		{
			ThemeTypeVariation = "SpaceLabel",
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};

		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeConstantOverride("outline_size", 5);
		label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
		AddChild(label);
		return label;
	}

	private StatBar AddBar()
	{
		var bar = new StatBar { CustomMinimumSize = new Vector2(Width, RowHeight) };

		AddChild(bar);
		return bar;
	}

	private Button AddButton(string text, float width)
	{
		var button = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(width, ButtonHeight),
			FocusMode = FocusModeEnum.None
		};

		_buttons.AddChild(button);
		return button;
	}

	// Own is null while they fly nothing
	public void Show(Enemy own)
	{
		Enemy free = own == null ? _view.Candidate : null;

		_life.Visible = own != null || free != null;
		_charge.Visible = own != null;
		_buttons.Visible = free != null;
		_name.Visible = _life.Visible;

		if (own != null)
			ShowOwn(own);
		else
			ShowFree(free);
	}

	private void ShowLife(Enemy enemy)
	{
		float shield = enemy.Shield?.Current ?? 0f;

		_name.Text = enemy.DisplayName;
		_life.Show(
			Words.T($"{Mathf.CeilToInt(enemy.Hull + enemy.Armor)} hull"),
			enemy.MaxHull + enemy.MaxArmor + (enemy.Shield?.Max ?? 0f),
			(enemy.Hull, UiStyle.Hull),
			(enemy.Armor, UiStyle.Armor),
			(shield, UiStyle.Shield)
		);
	}

	private void ShowOwn(Enemy own)
	{
		Run.PilotStatus status = _view.Run.OwnPilotStatus;

		if (own.Id != _shown)
		{
			_shown = own.Id;
			_longestPause = 0.0;
		}

		ShowLife(own);
		_charge.Visible = own.Mounts.Count > 0;
		_charge.Show(
			status.IsEmpty ? "Guns are loading" : "Guns",
			1f,
			(status.Charge, status.IsEmpty ? EmptyColor : ChargeColor)
		);

		_strike.Visible = status.StrikeIn != null;

		if (status.StrikeIn is { } left)
		{
			_longestPause = System.Math.Max(System.Math.Max(_longestPause, left), 0.1);
			_strike.Show(
				left > 0.05 ? Words.T($"Main attack in {Mathf.CeilToInt(left)}") : "Main attack is ready",
				1f,
				((float)(1.0 - System.Math.Max(left, 0.0) / _longestPause), left > 0.05 ? EmptyColor : StrikeColor)
			);
		}

		float leaving = _view.LeaveProgress;

		_hint.Text = leaving > 0f
			? Words.T($"Leaving it: {Mathf.RoundToInt(leaving * 100f)}%")
			: own is HangarShip
			? Words.T($"{KeyBindings.GetName("wing_order")} sends your wings to a ship, or home")
			: "";
	}

	private void ShowFree(Enemy free)
	{
		double wait = _view.Run.TakeOverIn;

		_strike.Visible = false;

		if (free == null)
		{
			_hint.Text = _view.Run.AreInvadersOut || _view.Run.HasResult || wait > 0.0 ? "" : "Nothing is left that you could fly";
			return;
		}

		ShowLife(free);
		_take.Disabled = !_view.CanTakeOver;
		_take.Text = wait > 0.0 ? Words.T($"Fly it in {Mathf.CeilToInt(wait)}") : "Fly this one";
		_hint.Text = FightInput.IsTouch
			? ""
			: Words.T($"{KeyBindings.GetName("fire")} takes it, {KeyBindings.GetName("previous_weapon")} and {KeyBindings.GetName("next_weapon")} show others");
	}
}
