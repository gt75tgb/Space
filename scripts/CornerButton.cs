using Godot;

// A button at the top right that is there on the pages of a run. It is a part of the run scene,
// like the button of the menu, and closes what it has opened when it can't be there any more.
public abstract partial class CornerButton : Button
{
	protected readonly FightView View;
	protected readonly RunManager Run;
	private Popup _popup;

	// Godot creates one of these without arguments when it loads the script
	protected CornerButton()
	{
	}

	protected CornerButton(FightView view, RunManager run, string text)
	{
		View = view;
		Run = run;
		Text = text;
		FocusMode = FocusModeEnum.None;
		SetAnchorsPreset(LayoutPreset.TopRight);

		OffsetTop = 14f;
		OffsetBottom = FightInput.IsTouch ? 74f : 48f;

		if (FightInput.IsTouch)
			AddThemeFontSizeOverride("font_size", 20);

		Pressed += Open;
	}

	protected abstract bool CanOpen { get; }

	protected abstract Popup CreatePopup();

	protected abstract void Refresh();

	public override void _Ready()
	{
		Run.RunChanged += OnRunChanged;
		OnRunChanged();
	}

	public override void _ExitTree()
	{
		Run.RunChanged -= OnRunChanged;
	}

	private void OnRunChanged()
	{
		if (IsInsideTree() && Run.State != null)
			Refresh();
	}

	public override void _Process(double delta)
	{
		bool canOpen = CanOpen;

		if (Visible == canOpen)
			return;

		Visible = canOpen;

		if (!canOpen && IsInstanceValid(_popup))
			_popup.QueueFree();
	}

	private void Open()
	{
		if (!IsInstanceValid(_popup) || _popup.IsQueuedForDeletion())
			_popup = CreatePopup();
	}
}
