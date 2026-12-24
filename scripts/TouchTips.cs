using Godot;

// There is no mouse that can point at something, so holding a finger on it shows the same
// text. Only in menus, a fight has its own way (TouchControls).
public partial class TouchTips : CanvasLayer
{
	// Above everything, also the options
	private const int TipLayer = 90;
	private const double HoldTime = 0.45;
	private const float MaxMove = 14f;
	private const float MaxWidth = 620f;

	private PanelContainer _panel;
	private Label _text;
	private int _finger = -1;
	private Vector2 _place;
	private double _heldFor;

	// The one below the finger, if it does something after a longer time
	private HoldButton _holdButton;

	public override void _Ready()
	{
		Layer = TipLayer;
		_text = Popup.CreateLabel("", 20, Colors.White);
		_panel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
		_panel.AddThemeStyleboxOverride("panel", UiStyle.CreatePopupStyle());
		_panel.AddChild(_text);
		AddChild(_panel);
	}

	public override void _Input(InputEvent @event)
	{
		if (FightInput.Touch?.Visible == true)
			return;

		switch (@event)
		{
			case InputEventScreenTouch { Pressed: true } down when _finger < 0:
				_finger = down.Index;
				_place = down.Position;
				_heldFor = 0.0;
				break;

			case InputEventScreenTouch { Pressed: false } up when up.Index == _finger:
				Stop();
				break;

			case InputEventScreenDrag drag when drag.Index == _finger && drag.Position.DistanceTo(_place) > MaxMove:
				Stop();
				break;
		}
	}

	private void Stop()
	{
		_finger = -1;
		_holdButton = null;
		_panel.Visible = false;
	}

	public override void _Process(double delta)
	{
		if (_finger < 0)
			return;

		_heldFor += delta;

		if (!_panel.Visible)
		{
			if (_heldFor >= HoldTime)
				ShowTip();

			return;
		}

		if (_holdButton == null || _heldFor < HoldButton.HoldTime)
			return;

		HoldButton button = _holdButton;

		// The text would cover what opens
		Stop();

		// The screen can change while the finger is down
		if (IsInstanceValid(button) && button.IsVisibleInTree())
			button.Held?.Invoke();
	}

	private void ShowTip()
	{
		// Whoever has the text can be around what is below the finger
		Control control = GetViewport().GuiGetHoveredControl();

		while (control != null && control.TooltipText == "")
			control = control.GetParent() as Control;

		if (control == null)
		{
			_finger = -1;
			return;
		}

		_holdButton = control as HoldButton;

		// Reading about it doesn't press it
		control.PropagateNotification((int)Control.NotificationScrollBegin);

		_text.AutowrapMode = TextServer.AutowrapMode.Off;
		_text.CustomMinimumSize = Vector2.Zero;
		_text.Text = FightInput.Adapt(control.TooltipText);

		if (_text.GetCombinedMinimumSize().X > MaxWidth)
		{
			_text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			_text.CustomMinimumSize = new Vector2(MaxWidth, 0f);
		}

		_panel.ResetSize();

		// Above the finger, so that it doesn't cover the text
		Vector2 screen = _panel.GetViewportRect().Size;
		Vector2 size = _panel.GetCombinedMinimumSize();
		Vector2 place = _place + new Vector2(-size.X / 2f, -size.Y - 60f);

		if (place.Y < 8f)
			place.Y = _place.Y + 60f;

		_panel.Position = place.Clamp(Vector2.One * 8f, (screen - size - Vector2.One * 8f).Max(Vector2.One * 8f));
		_panel.Visible = true;
	}
}
