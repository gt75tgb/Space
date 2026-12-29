using System.Linq;
using Godot;

// One part of the screen in split screen: what one person sees, their pages and their cursor. The
// big one for the pages that are for everybody belongs to whoever has used its cursor last.
//
// It shows the same world as all others, only with a camera of its own. What only this one may
// show, such as aim lines, is on its OwnLayer.
public partial class SeatView : SubViewport
{
	// Everything that is made for a whole screen has to fit into a part
	public static readonly Vector2 PageSize = new(1152f, 648f);

	// Where Godot puts everything by itself, and where the fight is, which the window itself
	// must not draw again
	public const uint NormalLayer = 1;
	public const uint WorldLayer = 1 << 1;

	// Those of all parts together
	public const uint AllOwnLayers = 0b1111 << 2;

	// The frame around what is chosen is in front of everything else
	private const int CursorLayer = 100;

	// So long the shared cursor still belongs to whoever has moved it, in milliseconds
	private const ulong HandOverTime = 150;

	private readonly World2D _world;
	private ColorRect _frame;
	private Control _lost;
	private Seat _keeper;
	private ulong _lastUsed;

	public Seat Seat { get; private set; }
	public bool IsShared { get; }
	public uint OwnLayer { get; }

	public SeatCursor Cursor { get; private set; }
	public PauseMenu Menu { get; private set; }

	// What shows it in the window
	public TextureRect Picture { get; private set; }

	// World is the one of the fight, null when there is none to see
	public SeatView(Seat seat, bool isShared, World2D world)
	{
		Seat = seat;
		IsShared = isShared;
		OwnLayer = isShared ? 0 : WorldLayer << (int)seat.Id;
		_world = world;
	}

	// Godot creates one of these without arguments when it loads the script
	public SeatView()
	{
	}

	public override void _EnterTree()
	{
		if (Menu != null)
			return;

		CanvasCullMask = NormalLayer | OwnLayer | (_world != null ? WorldLayer : 0);
		Size2DOverrideStretch = true;
		GuiEmbedSubwindows = true;
		UseHdr2D = true;

		// Letters stay sharp when something is shown bigger, see SheetView
		if (!IsShared)
			OversamplingOverride = 2f;

		if (_world != null)
		{
			World2D = _world;
			AudioListenerEnable2D = true;

			// The one of the run scene, which only works for the window itself
			World3D = new World3D
			{
				Environment = new Environment
				{
					BackgroundMode = Environment.BGMode.Canvas,
					GlowEnabled = true,
					GlowBlendMode = Environment.GlowBlendModeEnum.Additive
				}
			};
		}

		AddChild(Menu = new PauseMenu(this));

		// Without a layer it would be in the world, where everybody sees it
		var layer = new CanvasLayer { Layer = CursorLayer };

		AddChild(layer);
		layer.AddChild(_lost = CreateLost());
		Cursor = new SeatCursor(this);
		AddChild(Cursor);
		layer.AddChild(Cursor.Frame);

		// The line around it has the color of its player
		_frame = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore };
		Picture = new TextureRect
		{
			Texture = GetTexture(),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_frame.AddChild(Picture);

		// Without this it doesn't care where the cursor is
		NotifyMouseEntered();
	}

	public ColorRect Frame => _frame;

	private static Control CreateLost()
	{
		var dim = new ColorRect
		{
			// Dark enough to read it over white paper too
			Color = new Color(0f, 0f, 0.02f, 0.85f),
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Visible = false
		};
		var label = new Label
		{
			Text = "Press a button on a controller",
			ThemeTypeVariation = "SpaceLabel",
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};

		label.AddThemeFontSizeOverride("font_size", 34);
		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		dim.AddChild(label);
		return dim;
	}

	// Place and window are in pixels of the window, and scale makes units of it out of them
	public void Place(Rect2 place, Vector2 scale, float line, Color color)
	{
		// Bigger parts show more, and nothing ever gets less room than on a whole screen
		float zoom = Mathf.Min(place.Size.X / PageSize.X, place.Size.Y / PageSize.Y);

		Size = (Vector2I)place.Size.Max(Vector2.One * 2f);
		Size2DOverride = (Vector2I)(place.Size / zoom).Round();

		_frame.Color = color;
		_frame.Position = (place.Position - Vector2.One * line) * scale;
		_frame.Size = (place.Size + Vector2.One * line * 2f) * scale;
		Picture.Position = Vector2.One * line * scale;
		Picture.Size = place.Size * scale;
	}

	public void SetShown(bool isShown)
	{
		_frame.Visible = isShown;
		RenderTargetUpdateMode = isShown ? UpdateMode.Always : UpdateMode.Disabled;
	}

	// =========================
	// INPUT
	// =========================

	// In its own units
	public void Push(InputEvent @event, Seat seat)
	{
		using (Seats.As(seat))
			PushInput(@event, true);
	}

	// Only this person may use the shared one until it is null again
	public void Keep(Seat seat)
	{
		_keeper = seat;

		if (seat != null)
			Seat = seat;
	}

	// Whether this person can use it now
	public bool Take(Seat seat)
	{
		if (!IsShared)
			return true;

		ulong now = Time.GetTicksMsec();

		if (Seat != seat)
		{
			if (_keeper != null || Cursor.IsHolding || HasPopup || now - _lastUsed < HandOverTime)
				return false;

			Seat = seat;

			// The page shows what this player can do now. Not before the click has counted.
			Callable.From(GetNode<Gamepad>("/root/Gamepad").RefreshTexts).CallDeferred();
		}

		_lastUsed = now;
		return true;
	}

	// When the one who had it is gone
	public void GiveTo(Seat seat)
	{
		_keeper = null;
		Seat = seat;
	}

	// Belongs to whoever has opened it
	private bool HasPopup =>
		GetTree().GetNodesInGroup(PopupRoom.Group).OfType<Control>().Any(room => room.IsVisibleInTree() && room.GetViewport() == this);

	public override void _Process(double delta)
	{
		// Whose controller is gone
		_lost.Visible = !IsShared && Seat.Device < 0;
	}
}
