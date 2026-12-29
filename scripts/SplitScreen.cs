using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// How the window is shared by what is on it
public enum PageKind
{
	Fight,

	// A page of its own for everybody, such as a market
	Own,

	// Once and big, such as the map
	Shared
}

// Shows a part of the window for everybody who plays at this PC. The scene that needs it makes one,
// and puts its pages into the parts. See SeatView.
public partial class SplitScreen : CanvasLayer
{
	// Between the parts, in pixels of a window that is 1080 high
	private const float Gap = 8f;
	private const float Line = 2f;

	private static readonly Color BackColor = new(0.01f, 0.012f, 0.02f);

	private readonly bool _isFight;
	private readonly List<SeatView> _parts = new();
	private PageKind _kind = PageKind.Own;
	private Label _hint;
	private Vector2 _arranged;

	// The one that is there now, null without split screen and in its menus
	public static SplitScreen Open { get; private set; }

	public IReadOnlyList<SeatView> Parts => _parts;

	// With two players every part is high and narrow, so pages need another arrangement
	public bool HasTallPages => _kind == PageKind.Own && _parts.Count == 2;
	public SeatView Shared { get; private set; }

	// Only for the menu that Esc opens, over everything
	public bool NeedsMouse => GetNode<PauseMenu>("/root/PauseMenu").IsOpen;

	public SplitScreen(bool isFight) => _isFight = isFight;

	// Godot creates one of these without arguments when it loads the script
	public SplitScreen()
	{
	}

	public override void _EnterTree()
	{
		Open = this;
		FightInput.Device = InputDevice.Pad;
		KeyBindings.RefreshNames();

		// The window only shows the pictures of the parts. They have to be on a layer, or they
		// would be a part of the world that they show.
		Layer = 0;
		GetViewport().CanvasCullMask = SeatView.NormalLayer;

		var back = new ColorRect { Color = BackColor, MouseFilter = Control.MouseFilterEnum.Ignore };

		back.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(back);

		foreach (Seat seat in Seats.All)
			Add(seat);

		Shared = new SeatView(Seats.First, true, null);
		AddView(Shared);

		_hint = new Label
		{
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			ThemeTypeVariation = "QuietLabel",
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		// Beside the title of the map
		_hint.AddThemeFontSizeOverride("font_size", 14);
		_hint.Position = new Vector2(20f, 14f);
		_hint.Size = new Vector2(300f, 60f);
		AddChild(_hint);
		Arrange(_kind);
	}

	public override void _ExitTree()
	{
		if (Open == this)
			Open = null;

		GetViewport().CanvasCullMask = uint.MaxValue;
	}

	private void AddView(SeatView view)
	{
		AddChild(view);
		AddChild(view.Frame);
	}

	// Instead of the normal way. Godot takes the old scene away at once, but a part of the screen
	// can still be in the middle of the click that has done it.
	public static void ChangeScene(SceneTree tree, string path)
	{
		if (Open == null)
			tree.ChangeSceneToFile(path);
		else
			Callable.From(() => tree.ChangeSceneToFile(path)).CallDeferred();
	}

	// =========================
	// WHO IS HERE
	// =========================

	public SeatView Add(Seat seat)
	{
		var part = new SeatView(seat, false, _isFight ? GetViewport().World2D : null);

		// Nobody has noticed when it was pulled out between two pages
		if (!Gamepad.IsChecking && !Input.GetConnectedJoypads().Contains(seat.Device))
			seat.Device = -1;

		seat.Pad.Device = seat.Device;
		_parts.Add(part);
		_parts.Sort((one, other) => one.Seat.Id.CompareTo(other.Seat.Id));
		AddView(part);
		_arranged = Vector2.Zero;
		return part;
	}

	public void Remove(Seat seat)
	{
		SeatView part = _parts.Find(other => other.Seat == seat);

		if (part == null)
			return;

		_parts.Remove(part);
		part.Frame.QueueFree();

		// At once, or its pages would still hear about a run that this player isn't in any more
		RemoveChild(part);
		part.QueueFree();

		if (Shared.Seat == seat)
			Shared.GiveTo(Seats.First);

		_arranged = Vector2.Zero;
	}

	// What this person uses right now
	public SeatView Find(Seat seat) => _kind == PageKind.Shared ? Shared : _parts.Find(part => part.Seat == seat);

	// Their ship stays where it is
	public void LoseDevice(int device)
	{
		if (Seats.All.FirstOrDefault(seat => seat.Device == device) is not { } lost)
			return;

		lost.Pad.LetGo();
		lost.Device = lost.Pad.Device = -1;
	}

	// A button on a controller that nobody has
	public void HearStranger(int device, JoyButton button)
	{
		if (Seats.All.FirstOrDefault(seat => seat.Device < 0) is { } lost)
		{
			lost.Device = lost.Pad.Device = device;
			Sounds.Play(Sound.Ready);
			return;
		}

		if (button is JoyButton.A or JoyButton.Start)
			GetNode<RunManager>("/root/RunManager").BringBack(device);
	}

	// =========================
	// PLACES
	// =========================

	public void Arrange(PageKind kind)
	{
		_kind = kind;

		if (kind != PageKind.Shared)
			Shared.Keep(null);

		Vector2 window = GetWindow().Size;
		Vector2 scale = GetViewport().GetVisibleRect().Size / window;
		float size = window.Y / 1080f;
		float gap = Mathf.Round(Gap * size);
		Rect2[] places = Divide(_parts.Count, window, gap);

		for (int i = 0; i < _parts.Count; i++)
		{
			_parts[i].SetShown(kind != PageKind.Shared);
			_parts[i].Place(places[i], scale, _parts.Count > 1 ? Mathf.Max(Line * size, 1f) : 0f, Seats.GetColor(this, _parts[i].Seat));
		}

		Shared.SetShown(kind == PageKind.Shared);
		Shared.Place(new Rect2(Vector2.Zero, window), scale, 0f, Colors.Black);
		_arranged = window;
	}

	// In whole pixels, or letters get blurry
	private static Rect2[] Divide(int count, Vector2 window, float gap)
	{
		if (count <= 1)
			return new[] { new Rect2(Vector2.Zero, window) };

		Vector2 half = ((window - Vector2.One * gap) / 2f).Floor();
		Vector2 second = window - half;

		// Ships turn in all directions, so nearly square is best. For pages see SheetView.
		if (count == 2)
			return new Rect2[] { new(0f, 0f, half.X, window.Y), new(second.X, 0f, half.X, window.Y) };

		var places = new List<Rect2> { new(Vector2.Zero, half), new(new Vector2(second.X, 0f), half) };

		if (count == 3)
			places.Add(new Rect2(0f, second.Y, window.X, half.Y));
		else
			places.AddRange(new Rect2[] { new(new Vector2(0f, second.Y), half), new(second, half) });

		return places.ToArray();
	}

	public override void _Process(double delta)
	{
		// The window has another size, or somebody has come or gone
		if (_arranged != (Vector2)GetWindow().Size)
			Arrange(_kind);

		foreach (SeatView view in _kind == PageKind.Shared ? new List<SeatView> { Shared } : _parts)
		{
			if (!view.IsShared && view.Seat.Controls.IsFighting)
				continue;

			using (Seats.As(view.Seat))
				view.Cursor.Watch(delta);
		}

		string away = _kind == PageKind.Shared ? GetNode<RunManager>("/root/RunManager").DescribeAway() : "";

		_hint.Visible = away != "";
		_hint.Text = away;
	}
}
