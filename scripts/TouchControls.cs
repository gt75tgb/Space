using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// The controls of a fight on a touch screen: the left thumb flies, the right hand aims and
// fires, and there are buttons for the rest. There are two ways to aim, see
// Settings.AimsByTouch: touching the arena, with a tap or a button to fire, or a second
// stick. Weapons and utility items are tapped in the ItemBar. Reads every finger by itself,
// because Godot only turns the first one into a mouse. Nothing here is sent: Run makes a
// normal ShipInput out of it.
public partial class TouchControls : Control
{
	private const float StickRadius = 105f;
	private const float KnobRadius = 38f;
	private const float SideMargin = 30f;
	private const float BottomMargin = 42f;

	// Small moves of a thumb mean nothing
	private const float DeadZone = 0.16f;

	// How far next to a stick a thumb still holds it
	private const float StickReach = 1.7f;

	// The outer ring of the right stick fires. It stops a bit further in, so that it
	// doesn't flicker.
	private const float FireFrom = 0.74f;
	private const float FireUntil = 0.62f;

	// How far above or below the left stick the thumb locks the thrust
	private const float LockFrom = 1.55f;

	private const float ButtonRadius = 37f;

	// A finger that was only there for a moment and has hardly moved
	private const double TapTime = 0.25;
	private const float TapMove = 18f;
	private const double TipTime = 3.0;

	// A second tap this soon and this close holds the trigger for as long as it stays
	private const double DoubleTapTime = 0.3;
	private const float DoubleTapReach = 90f;

	// How far away it aims without an enemy there
	private const float NearAim = 140f;
	private const float FarAim = 620f;

	// The button that fires when the arena is touched to aim
	private const float FireRadius = 64f;

	// Sliding on it moves the aim, once the thumb has really moved
	private const float SlideFrom = 16f;
	private const float SlideFactor = 1.6f;

	// How fast the aim follows the finger
	private const float AimSpeed = 16f;

	// A finger closer to the ship than this turns the aim less, or it would spin around
	private const float CalmReach = 120f;

	// The aim never comes closer to the ship than this
	private const float ClosestAim = 50f;
	private const float CrossSize = 17f;

	// How close to an enemy a finger has to be for every degree of help, in pixels
	private const float HelpPerDegree = 5f;

	// A tap waits until the weapon points there and is loaded. When that takes too long, it
	// is forgotten.
	private const double LongestWait = 4.0;
	private const float AimedAt = 0.06f;
	private const double ShortestShot = 0.12;
	private const double LongestShot = 0.4;

	// A finger that stays this long on a gun links it
	private const double LinkTime = 0.4;

	// A finger that stays this long on something wants to know what it is
	private const double AskTime = 0.5;

	private static readonly Color LineColor = new(0.75f, 0.9f, 1f, 0.34f);
	private static readonly Color FillColor = new(0.05f, 0.09f, 0.16f, 0.36f);
	private static readonly Color KnobColor = new(0.75f, 0.9f, 1f, 0.42f);
	private static readonly Color FireColor = new(1f, 0.5f, 0.38f, 0.75f);
	private static readonly Color OnColor = new(0.35f, 0.85f, 1f, 0.85f);

	private enum Key
	{
		Focus,
		Special,
		Mark,
		Wings,
		Menu
	}

	private sealed class Stick
	{
		public int Finger = -1;
		public Vector2 Middle;
		public Vector2 Way;

		public bool IsHeld => Finger >= 0;

		// Not further than its edge, and nothing in the middle
		public Vector2 Value
		{
			get
			{
				float length = Way.Length();
				float strength = Mathf.Clamp((length - DeadZone) / (1f - DeadZone), 0f, 1f);
				return length > 0f ? Way / length * strength : Vector2.Zero;
			}
		}
	}

	private readonly record struct Finger(Vector2 Start, Vector2 Place, double Time, bool HasMoved);

	private readonly Run _run;
	private readonly Stick _left = new();
	private readonly Stick _right = new();

	// What the fingers do that aren't on a stick
	private readonly Dictionary<int, Key> _onButton = new();
	private readonly Dictionary<int, int> _onItem = new();
	private readonly Dictionary<int, (int Mount, double Since)> _onGun = new();
	private int _onHangar = -1;
	private readonly Dictionary<int, Finger> _fingers = new();

	private readonly Dictionary<Key, Vector2> _places = new();
	private Rect2 _room;

	// The next tap says for whom an order or a mark is
	private Key? _armed;

	// Touching the arena: where on the screen the aim is, and where it goes. A finger only
	// moves it from where it was, so it can be anywhere.
	private int _aimFinger = -1;
	private int _fireFinger = -1;
	private Vector2 _fireStart;
	private bool _isSliding;
	private Vector2? _aimPlace;
	private Vector2 _aimGoal;

	// Where the ship was on the screen in the last frame
	private Vector2? _shipPlace;

	// Two fingers that zoom: how far apart they were and how far away the camera was. The
	// first one has already moved the aim, which goes back then.
	private (int First, int Second)? _pinch;
	private float _pinchFrom;
	private float _zoomFrom;
	private Vector2 _aimBefore;

	// Seconds that a tap still waits, and that it has pulled the trigger
	private double _shotLeft;
	private double _shotTime;

	// The last tap, and the finger that has the trigger: one that came right after a tap, or
	// a second one next to the finger that aims
	private double _tapEnd = double.MinValue;
	private Vector2 _tapPlace;
	private int _holdFinger = -1;

	// Which weapons a tap fires, and what they had left to reload in the last frame
	private readonly Dictionary<Gun, double> _tapped = new();

	private bool _isFiring;
	private bool _isFocusing;
	private Vector2 _aimWay;
	private double _time;

	// To know how fast enemies are. Clients only get their places.
	private readonly Dictionary<long, (Vector2 Place, Vector2 Speed)> _seen = new();

	// What a finger has asked about, in the arena
	private Vector2 _tipPlace;
	private double _tipLeft;

	public TouchControls(Run run)
	{
		_run = run;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	// Godot creates one of these without arguments when it loads the script
	public TouchControls()
	{
	}

	// The point in the arena that the right stick means
	public Vector2 Aim { get; private set; }

	public float Thrust => IsActive ? -Straighten(_left.Value).Y : 0f;
	public float Turn => IsActive ? Straighten(_left.Value).X : 0f;

	// Where the name of a thing is shown, null without one
	public Vector2? TipPlace => _tipLeft > 0.0 ? _tipPlace : null;

	// That finger stays, so it isn't only a tap
	private bool IsHolding =>
		_fingers.TryGetValue(_holdFinger, out Finger finger) && _time - finger.Time >= TapTime;

	// Two fingers that come at the same time zoom instead
	private bool IsAiming =>
		_fingers.TryGetValue(_aimFinger, out Finger finger) && (finger.HasMoved || _time - finger.Time >= TapTime);

	private bool IsActive => _run?.CanControl == true;

	// Nobody can push a stick exactly up, so a bit of the other direction doesn't count
	private static Vector2 Straighten(Vector2 way)
	{
		const float slack = 0.22f;
		float length = way.Length();

		if (length <= 0f)
			return way;

		float Without(float part) => Mathf.Sign(part) * Mathf.Max(Mathf.Abs(part) - slack * length, 0f) / (1f - slack);

		return new Vector2(Without(way.X), Without(way.Y));
	}

	public override void _EnterTree() => FightInput.Touch = this;

	public override void _ExitTree()
	{
		if (FightInput.Touch == this)
			FightInput.Touch = null;
	}

	// For a new fight, or when something else is in front of it
	public void LetGo()
	{
		_left.Finger = _right.Finger = -1;
		_left.Way = _right.Way = Vector2.Zero;
		_onButton.Clear();
		_onItem.Clear();
		_onGun.Clear();
		_onHangar = -1;
		_fingers.Clear();
		_pinch = null;
		_isFiring = false;
		_aimFinger = _fireFinger = _holdFinger = -1;
		_tapEnd = double.MinValue;
		_shotLeft = _shotTime = 0.0;
	}

	public void Reset()
	{
		LetGo();
		_isFocusing = false;
		_armed = null;
		_aimWay = Vector2.Zero;
		_aimPlace = null;
		_tipLeft = 0.0;
		_seen.Clear();
	}

	public bool IsPressed(string action)
	{
		if (!IsActive)
			return false;

		switch (action)
		{
			case "thrust_forward":
				return Thrust > 0.3f;
			case "thrust_reverse":
				return Thrust < -0.3f;
			case "rotate_left":
				return Turn < -0.3f;
			case "rotate_right":
				return Turn > 0.3f;
			case "fire":
				return _isFiring || _fireFinger >= 0 || IsHolding || _shotTime > 0.0;
			case "focus":
				return _isFocusing;
			case "ship_special":
				return _onButton.ContainsValue(Key.Special);
			case "wing_order":
				return _onButton.ContainsValue(Key.Wings);
			default:
				return action.StartsWith("utility_") && _onItem.ContainsValue(action[^1] - '1');
		}
	}

	// =========================
	// FINGERS
	// =========================

	public override void _Input(InputEvent @event)
	{
		if (!IsActive)
			return;

		if (@event is InputEventScreenTouch { Pressed: true } down)
			Press(down.Index, down.Position);
		else if (@event is InputEventScreenTouch up)
			Release(up.Index, up.Position, up.Canceled);
		else if (@event is InputEventScreenDrag drag)
			Move(drag.Index, drag.Position);
	}

	private void Press(int finger, Vector2 place)
	{
		// Anything that this finger did before is over, also when its end got lost
		Forget(finger);

		foreach (var pair in _places)
		{
			if (!IsShown(pair.Key) || pair.Value.DistanceTo(place) > ButtonRadius + 8f)
				continue;

			_onButton[finger] = pair.Key;
			Use(pair.Key);
			return;
		}

		if (_run.ItemBar.FindWeapon(place) is { } mount)
		{
			PressWeapon(finger, mount);
			return;
		}

		if (_run.ItemBar.FindUtility(place) is { } slot)
		{
			_onItem[finger] = slot;
			return;
		}

		if (Settings.AimsByTouch && place.DistanceTo(GetFirePlace()) < FireRadius + 10f)
		{
			_fireFinger = finger;
			_fireStart = place;
			_isSliding = false;
			_shotLeft = _shotTime = 0.0;
			return;
		}

		_fingers[finger] = new Finger(place, place, _time, false);

		// The next finger only picks a target
		if (HoldStick(finger, place) || _armed != null)
			return;

		// One finger aims and another one fires. No further one may end a shot that is held,
		// but the one that aims can be lifted and come back.
		bool wasHeld = IsHolding;

		if (wasHeld && _aimFinger >= 0)
			return;

		if (!wasHeld && IsAiming)
		{
			_holdFinger = finger;
			return;
		}

		if (!wasHeld && (StartPinch(finger) || !Settings.AimsByTouch))
			return;

		_aimFinger = finger;
		_aimBefore = _aimGoal;

		if (!wasHeld && _time - _tapEnd < DoubleTapTime && _tapPlace.DistanceTo(place) < DoubleTapReach)
			_holdFinger = finger;
	}

	// A hangar waits for its target. A gun waits to see if the finger stays.
	private void PressWeapon(int finger, int mount)
	{
		Sounds.Play(Sound.Click);

		if (_run.OwnShip?.Mounts[mount].Gun is not Hangar)
		{
			_onGun[finger] = (mount, _time);
			return;
		}

		bool wasPicked = _armed == Key.Wings && _run.PickedHangar == mount;

		_armed = wasPicked ? null : Key.Wings;
		_run.PickHangar(wasPicked ? -1 : mount);

		if (!wasPicked)
			_onHangar = finger;
	}

	// Held for a moment it fires together with the others
	private void WatchGuns()
	{
		foreach (var (finger, (mount, since)) in _onGun)
		{
			if (_time - since < LinkTime)
				continue;

			_onGun.Remove(finger);
			_run.ToggleLink(mount);
			Sounds.Play(Sound.Click);
			return;
		}
	}

	// The sticks always stay in their places, so a thumb finds them without looking
	private bool HoldStick(int finger, Vector2 place)
	{
		foreach (Stick stick in Settings.AimsByTouch ? new[] { _left } : new[] { _left, _right })
		{
			Vector2 home = GetHome(stick == _left != Settings.HasSticksSwapped);
			Vector2 way = place - home;

			if (stick.IsHeld || Mathf.Abs(way.X) > Radius * StickReach || way.Y < -Radius * StickReach)
				continue;

			stick.Finger = finger;
			stick.Middle = home;
			stick.Way = way / Radius;

			if (stick == _left)
				_run.Cruise.Stop();
			else
				FollowRight();

			return true;
		}

		return false;
	}

	// The second finger on the arena, next to one that isn't on a stick
	private bool StartPinch(int finger)
	{
		if (_pinch != null || _armed != null)
			return false;

		foreach (var pair in _fingers)
		{
			if (pair.Key == finger || pair.Key == _left.Finger || pair.Key == _right.Finger)
				continue;

			int other = pair.Key;
			Finger first = pair.Value;
			Finger second = _fingers[finger];

			if (_aimFinger == other)
			{
				_aimFinger = _holdFinger = -1;
				_aimGoal = _aimBefore;
			}

			// Neither of them is a tap any more
			_fingers[other] = first with { HasMoved = true };
			_fingers[finger] = second with { HasMoved = true };
			_pinch = (other, finger);
			_pinchFrom = Mathf.Max(first.Place.DistanceTo(second.Place), 40f);
			_zoomFrom = _run.ZoomOut;
			return true;
		}

		return false;
	}

	private void Slide(Vector2 place)
	{
		if (!_isSliding)
		{
			if (_fireStart.DistanceTo(place) < SlideFrom)
				return;

			_isSliding = true;
			_fireStart = place;
		}

		_aimGoal = (_aimGoal + (place - _fireStart) * SlideFactor).Clamp(_room.Position, _room.End);
		_fireStart = place;
	}

	// A finger that goes around the ship turns the aim by the same angle, and one that goes
	// away from it moves the aim away
	private void TurnAim(Vector2 from, Vector2 to)
	{
		if (_run.OwnShip is not { } ship || _aimPlace == null)
			return;

		Vector2 middle = _run.GetViewport().CanvasTransform * ship.GlobalPosition;
		Vector2 aim = _aimGoal - middle;

		if (aim.Length() < 1f)
			aim = Vector2.Up.Rotated(ship.GlobalRotation);

		// Also when it jumps across the ship
		float closest = Geometry2D.GetClosestPointToSegment(middle, from, to).DistanceTo(middle);
		float turn = (from - middle).AngleTo(to - middle) * Mathf.Min(closest / CalmReach, 1f);
		float distance = aim.Length() + to.DistanceTo(middle) - from.DistanceTo(middle);
		Vector2 way = aim.Normalized().Rotated(turn);

		_aimGoal = middle + way * Mathf.Max(Mathf.Min(distance, GetRoomToward(middle, way)), ClosestAim);
	}

	// The ship leaves the middle of the screen at the edge of the arena, and when the camera
	// zooms there. The aim goes with it, or it would turn without a finger.
	private void FollowShip()
	{
		if (_run.OwnShip is not { } ship || _aimPlace is not { } aim)
		{
			_shipPlace = null;
			return;
		}

		Vector2 middle = _run.GetViewport().CanvasTransform * ship.GlobalPosition;
		Vector2 step = middle - (_shipPlace ?? middle);

		_shipPlace = middle;
		_aimPlace = aim + step;
		_aimBefore += step;
		_aimGoal += step;

		// Closer, but never to another side
		Vector2 way = (_aimGoal - middle).Normalized();

		if (way != Vector2.Zero && _aimGoal.DistanceTo(middle) > Mathf.Max(GetRoomToward(middle, way), ClosestAim))
			_aimGoal = middle + way * Mathf.Max(GetRoomToward(middle, way), ClosestAim);
	}

	// How far it is to the edge of the screen
	private float GetRoomToward(Vector2 from, Vector2 way)
	{
		Vector2 edge = new(
			way.X > 0f ? _room.End.X : _room.Position.X,
			way.Y > 0f ? _room.End.Y : _room.Position.Y
		);

		return Mathf.Min(
			Mathf.IsZeroApprox(way.X) ? float.MaxValue : (edge.X - from.X) / way.X,
			Mathf.IsZeroApprox(way.Y) ? float.MaxValue : (edge.Y - from.Y) / way.Y
		);
	}

	private void Move(int finger, Vector2 place)
	{
		if (finger == _fireFinger)
			Slide(place);
		else if (finger == _aimFinger)
			TurnAim(_fingers[finger].Place, place);

		if (_fingers.TryGetValue(finger, out Finger known))
			_fingers[finger] = known with { Place = place, HasMoved = known.HasMoved || known.Start.DistanceTo(place) > TapMove };

		// Apart is closer
		if (_pinch is var (first, second) && (finger == first || finger == second))
			_run.ZoomOut = _zoomFrom * _pinchFrom / Mathf.Max(_fingers[first].Place.DistanceTo(_fingers[second].Place), 1f);

		foreach (Stick stick in new[] { _left, _right })
		{
			if (stick.Finger != finger)
				continue;

			stick.Way = (place - stick.Middle) / Radius;
		}

		if (_right.Finger == finger)
			FollowRight();
	}

	private void FollowRight()
	{
		float strength = _right.Way.Length();
		bool wasFiring = _isFiring;

		if (strength > DeadZone)
			_aimWay = _right.Way.Normalized();

		_isFiring = strength > (_isFiring ? FireUntil : FireFrom);

		if (!_isFiring || wasFiring)
			return;

		FindAim();
	}

	private void Release(int finger, Vector2 place, bool isCanceled)
	{
		bool wasAiming = _aimFinger == finger;
		bool wasHolding = _holdFinger == finger && IsHolding;
		bool wasTrigger = _holdFinger == finger && !wasAiming;
		bool isTap = !isCanceled &&
			_fingers.TryGetValue(finger, out Finger known) &&
			!known.HasMoved &&
			(_time - known.Time < TapTime || _armed != null);

		// On a stick it was only a short push
		isTap &= _left.Finger != finger && _right.Finger != finger && !wasHolding;

		if (!isCanceled && _onGun.TryGetValue(finger, out var gun))
			_run.ChooseWeapon(gun.Mount);

		// From the hangar to the target without lifting the finger
		if (!isCanceled && _onHangar == finger && _armed == Key.Wings && !_run.ItemBar.GetGlobalRect().Grow(12f).HasPoint(place))
			Tap(place);

		// Let go above or below the stick, and the ship keeps flying
		if (_left.Finger == finger && !isCanceled && FindLock() is var way and not 0)
			_run.Cruise.Lock(way);

		Forget(finger);

		if (isTap && wasAiming)
		{
			// Fingers always move a bit
			_aimGoal = _aimBefore;
			_tapEnd = _time;
			_tapPlace = place;
			Shoot();
		}
		else if (isTap && wasTrigger)
			Shoot();
		else if (isTap)
			Tap(place);
	}

	// One shot at where the aim is
	private void Shoot()
	{
		// It is already pressed
		if (_fireFinger >= 0)
			return;

		_aimPlace = _aimGoal;
		FindAim();
		_shotLeft = LongestWait;
		_shotTime = 0.0;
	}

	private void WaitForShot(double delta)
	{
		if (_shotLeft <= 0.0 || _run.OwnShip is not { } ship || GetActiveMount(ship) is not { Gun: not (null or Hangar) })
		{
			_shotLeft = _shotTime = 0.0;
			return;
		}

		// The finger has the trigger now
		if (IsHolding)
		{
			_shotLeft = _shotTime = 0.0;
			return;
		}

		_shotLeft -= delta;

		if (_shotTime > 0.0)
		{
			_shotTime += delta;

			// The time until the next one starts when it was fired. The first one is enough, or
			// a fast weapon would fire twice while a slow one takes its time.
			bool hasFired = _tapped.Any(pair => IsInstanceValid(pair.Key) && pair.Key.CooldownLeft > pair.Value);

			// What charges must not be let go while the second tap may still become a long one
			if ((hasFired && _shotTime > ShortestShot) || (_shotTime > LongestShot && _holdFinger < 0))
				_shotLeft = _shotTime = 0.0;

			if (!hasFired)
				Remember();

			return;
		}

		// Some ships fire all of their big weapons together, and not all of them reach there
		List<GunMountScript> guns = ship.Mounts
			.Where((mount, index) => ship.Data.FiresTogether || _run.IsChosen(index))
			.Where(mount => mount.Weapon is { IsAutomatic: false } && mount.Gun is not (null or Hangar))
			.ToList();

		_tapped.Clear();

		foreach (GunMountScript mount in guns.Where(IsLoaded))
			_tapped[mount.Gun] = mount.Gun.CooldownLeft;

		// Linked ones fire at the same moment, so the first one waits for those that still turn
		if (_run.HasLinkedGuns && guns.Any(mount => mount.Gun.HasAmmo && mount.Gun.CooldownLeft <= 0.0 && !IsLoaded(mount)))
			return;

		if (_tapped.Count > 0)
			_shotTime = 0.001;
	}

	private void Remember()
	{
		foreach (Gun gun in _tapped.Keys.Where(IsInstanceValid).ToList())
			_tapped[gun] = gun.CooldownLeft;
	}

	private bool IsLoaded(GunMountScript mount)
	{
		float wanted = mount.GlobalPosition.AngleToPoint(Aim) + Mathf.Pi / 2f;

		return mount.Gun.CooldownLeft <= 0.0 && Mathf.Abs(Mathf.AngleDifference(mount.GlobalRotation, wanted)) < AimedAt;
	}

	private GunMountScript GetActiveMount(Ship ship)
	{
		return _run.ActiveMount < ship.Mounts.Count ? ship.Mounts[_run.ActiveMount] : null;
	}

	private void Forget(int finger)
	{
		// The other one does nothing until it is lifted too, or the aim would jump to it
		if (_pinch is var (first, second) && (finger == first || finger == second))
			_pinch = null;

		if (_aimFinger == finger)
			_aimFinger = -1;

		if (_fireFinger == finger)
			_fireFinger = -1;

		if (_holdFinger == finger)
			_holdFinger = -1;

		_onButton.Remove(finger);
		_onItem.Remove(finger);
		_onGun.Remove(finger);

		if (_onHangar == finger)
			_onHangar = -1;

		_fingers.Remove(finger);

		if (_left.Finger == finger)
		{
			_left.Finger = -1;
			_left.Way = Vector2.Zero;
		}

		if (_right.Finger != finger)
			return;

		// The aim stays, because some weapons only fire when they are let go
		_right.Finger = -1;
		_right.Way = Vector2.Zero;
		_isFiring = false;
	}

	// 1 above the stick, -1 below it, 0 anywhere else
	private int FindLock()
	{
		if (!Settings.HasCruise || !_left.IsHeld || Mathf.Abs(_left.Way.Y) < LockFrom ||
			Mathf.Abs(_left.Way.X) > Mathf.Abs(_left.Way.Y) * 0.5f)
		{
			return 0;
		}

		return _left.Way.Y < 0f ? 1 : -1;
	}

	private void Tap(Vector2 place)
	{
		Vector2 world = _run.GetViewport().CanvasTransform.AffineInverse() * place;

		if (_armed == Key.Mark)
			_run.SendPing(world);
		else if (_armed == Key.Wings)
			_run.OrderWings(world);
		else
		{
			_tipPlace = world;
			_tipLeft = TipTime;
		}

		_armed = null;
	}

	private void Use(Key key)
	{
		Sounds.Play(Sound.Click);

		switch (key)
		{
			case Key.Focus:
				_isFocusing = !_isFocusing;
				break;
			case Key.Special:
				_run.ToggleSpecial();
				break;
			case Key.Mark:
			case Key.Wings:
				// The button is for all wings, also when only one was picked
				_armed = _armed == key && _run.PickedHangar < 0 ? null : key;
				_run.PickHangar(-1);
				break;
			case Key.Menu:
				LetGo();
				_run.OpenMenu();
				break;
		}
	}

	private bool IsShown(Key key) => key switch
	{
		Key.Special => _run.OwnShip?.Data.CanHide == true,
		Key.Wings => _run.OwnShip?.Mounts.Exists(mount => mount.Gun is Hangar) == true,
		Key.Menu => true,
		_ => _run.OwnShip != null
	};

	private bool IsOn(Key key) => key switch
	{
		Key.Focus => _isFocusing,
		Key.Special => _run.UsesSpecial,
		Key.Wings => _armed == key && _run.PickedHangar < 0,
		_ => _armed == key || _onButton.ContainsValue(key)
	};

	// =========================
	// AIM
	// =========================

	private void FindAim()
	{
		if (_run.OwnShip is not { } ship)
		{
			Aim = _run.ViewCenter;
			return;
		}

		if (Settings.AimsByTouch)
		{
			FindTouchAim(ship);
			return;
		}

		// Straight ahead until somebody has aimed
		Vector2 way = _aimWay == Vector2.Zero ? Vector2.Up.Rotated(ship.GlobalRotation) : _aimWay;
		GunMountScript mount = GetActiveMount(ship);
		GameData.WeaponStats stats = mount?.Weapon is { } weapon
			? GameData.GetWeaponStats(weapon, mount.Gun.Upgrades)
			: default;
		float reach = Mathf.Clamp(stats.Range, NearAim, FarAim);
		float strength = _right.IsHeld ? Mathf.Clamp(_right.Way.Length(), 0f, 1f) : 0.7f;

		Aim = FindTarget(ship, way, Mathf.Max(stats.Range, reach)) is { } target
			? AimAhead(mount?.GlobalPosition ?? ship.GlobalPosition, target, stats.Speed)
			: ship.GlobalPosition + way * Mathf.Lerp(NearAim, reach, strength);
	}

	// Where the fingers have moved it, like a mouse that nobody moves. Close to an enemy it means
	// the enemy.
	private void FindTouchAim(Ship ship)
	{
		Transform2D canvas = _run.GetViewport().CanvasTransform;

		if (_aimPlace == null)
		{
			_aimGoal = canvas * (ship.GlobalPosition + Vector2.Up.Rotated(ship.GlobalRotation) * FarAim * 0.4f);
			_aimGoal = _aimGoal.Clamp(_room.Position, _room.End);
			_aimPlace = _aimGoal;
		}

		Vector2 world = canvas.AffineInverse() * _aimPlace.Value;
		GunMountScript mount = GetActiveMount(ship);

		Aim = FindClosest(world, Settings.AimHelp * HelpPerDegree / canvas.Scale.X) is { } target
			? AimAhead(
				mount?.GlobalPosition ?? ship.GlobalPosition,
				target,
				mount?.Weapon is { } weapon ? GameData.GetWeaponStats(weapon, mount.Gun.Upgrades).Speed : 0f
			)
			: world;
	}

	private Enemy FindClosest(Vector2 place, float help)
	{
		if (help <= 0f)
			return null;

		return _run.Enemies
			.Where(enemy => enemy.IsAlive && !enemy.IsUnseen && !enemy.IsObstacle && !enemy.IsFriendly)
			.Select(enemy => (Enemy: enemy, Distance: enemy.GlobalPosition.DistanceTo(place)))

			// Whoever touches a big one in another place wants to hit that place
			.Where(pair => pair.Distance < help + Mathf.Min(pair.Enemy.Size, help))
			.OrderBy(pair => pair.Distance)
			.Select(pair => pair.Enemy)
			.FirstOrDefault();
	}

	// The enemy that is closest to the line, if it is close enough to it. A thumb isn't as
	// exact as a mouse.
	private Enemy FindTarget(Ship ship, Vector2 way, float range)
	{
		float help = Mathf.DegToRad(Settings.AimHelp);

		if (help <= 0f)
			return null;

		Enemy best = null;
		float bestAngle = float.MaxValue;

		foreach (Enemy enemy in _run.Enemies)
		{
			if (!enemy.IsAlive || enemy.IsUnseen || enemy.IsObstacle || enemy.IsFriendly)
				continue;

			Vector2 to = enemy.GlobalPosition - ship.GlobalPosition;
			float distance = to.Length();

			if (distance - enemy.Size > range * 1.1f || distance < 1f)
				continue;

			// Nothing when the line already goes through it
			float angle = Mathf.Max(Mathf.Abs(way.AngleTo(to)) - Mathf.Atan2(enemy.Size, distance), 0f);

			// Of two that are both hit, the closer one
			float order = angle + distance * 0.00002f;

			if (angle > help || order >= bestAngle)
				continue;

			best = enemy;
			bestAngle = order;
		}

		return best;
	}

	private Vector2 AimAhead(Vector2 from, Enemy target, float shotSpeed)
	{
		Vector2 place = target.GlobalPosition;

		if (shotSpeed <= 0f || !_seen.TryGetValue(target.Id, out var known))
			return place;

		// Where it is when the shot gets there. Twice is close enough.
		float seconds = from.DistanceTo(place) / shotSpeed;
		seconds = from.DistanceTo(place + known.Speed * seconds) / shotSpeed;
		return place + known.Speed * Mathf.Min(seconds, 1.5f);
	}

	private void WatchEnemies(float delta)
	{
		if (delta <= 0f)
			return;

		var now = new Dictionary<long, (Vector2, Vector2)>();

		foreach (Enemy enemy in _run.Enemies)
		{
			Vector2 place = enemy.GlobalPosition;
			Vector2 speed = _seen.TryGetValue(enemy.Id, out var last)
				? last.Speed.Lerp((place - last.Place) / delta, 1f - Mathf.Exp(-8f * delta))
				: Vector2.Zero;

			// It has jumped
			now[enemy.Id] = (place, speed.Length() > 1500f ? Vector2.Zero : speed);
		}

		_seen.Clear();

		foreach (var pair in now)
			_seen[pair.Key] = pair.Value;
	}

	// =========================
	// PICTURE
	// =========================

	private static float Radius => StickRadius * Settings.TouchScale;

	public override void _Process(double delta)
	{
		_time += delta;
		_tipLeft -= delta;
		Visible = IsActive && !_run.ShowsBoss;

		if (!Visible)
		{
			LetGo();
			return;
		}

		_room = SafeRoom.Get(this);
		PlaceButtons();
		WatchEnemies((float)delta);
		WatchGuns();

		FollowShip();

		if (_aimPlace is { } aim)
			_aimPlace = aim.Lerp(_aimGoal, 1f - Mathf.Exp(-AimSpeed * (float)delta));

		FindAim();
		WaitForShot(delta);

		if (_fingers.TryGetValue(_aimFinger, out Finger finger) && !finger.HasMoved && _holdFinger < 0 && _time - finger.Time > AskTime)
		{
			_tipPlace = _run.GetViewport().CanvasTransform.AffineInverse() * finger.Start;
			_tipLeft = TipTime;
		}

		QueueRedraw();
	}

	// Where the ItemBar can be, from its left to its right
	public Vector2 GetRoomBetween()
	{
		Rect2 room = SafeRoom.Get(this);
		float stick = SideMargin + Radius * 2f + 14f;
		float fire = Settings.AimsByTouch ? SideMargin + Radius + FireRadius - (Radius - FireRadius) * 0.7f + 14f : stick;
		bool isSwapped = Settings.HasSticksSwapped;

		return new Vector2(
			room.Position.X + (isSwapped ? fire : stick),
			room.End.X - (isSwapped ? stick : fire)
		);
	}

	private Vector2 GetHome(bool isLeftSide)
	{
		float side = SideMargin + Radius;

		return new Vector2(
			isLeftSide ? _room.Position.X + side : _room.End.X - side,
			_room.End.Y - BottomMargin - Radius
		);
	}

	// In the corner of the thumb that doesn't fly
	private Vector2 GetFirePlace()
	{
		Vector2 home = GetHome(Settings.HasSticksSwapped);
		float outward = Settings.HasSticksSwapped ? -1f : 1f;

		return home + new Vector2(outward, 1f) * (Radius - FireRadius) * 0.7f;
	}

	private void PlaceButtons()
	{
		Vector2 fire = Settings.AimsByTouch ? GetFirePlace() : GetHome(Settings.HasSticksSwapped);
		float inward = Settings.HasSticksSwapped ? 1f : -1f;
		float around = (Settings.AimsByTouch ? FireRadius : Radius) + ButtonRadius + 26f;

		// Around the stick that fires, from its outside to its inside
		foreach (var (key, angle) in new[] { (Key.Focus, 72f), (Key.Special, 114f) })
		{
			float turn = Mathf.DegToRad(angle);
			_places[key] = fire + new Vector2(-inward * Mathf.Cos(turn), -Mathf.Sin(turn)) * around;
		}

		float top = _room.Position.Y + ButtonRadius + 12f;
		float right = _room.End.X - ButtonRadius - 14f;
		float step = ButtonRadius * 2f + 14f;

		_places[Key.Menu] = new Vector2(right, top);
		_places[Key.Mark] = new Vector2(right, top + step);
		_places[Key.Wings] = new Vector2(right - step, top + step);
	}

	public override void _Draw()
	{
		if (_run?.OwnShip != null)
		{
			DrawStick(_left, GetHome(!Settings.HasSticksSwapped), false);

			if (Settings.AimsByTouch)
				DrawAim();
			else
				DrawStick(_right, GetHome(Settings.HasSticksSwapped), true);
		}

		foreach (var pair in _places)
		{
			if (IsShown(pair.Key))
				DrawButton(pair.Key, pair.Value);
		}

		if (_armed is { } armed)
		{
			string text = armed == Key.Mark ? "Tap what you want to mark" : "Tap an enemy to attack, or a friend to defend";
			Write(text, new Vector2(Size.X / 2f, Size.Y * 0.32f), 24, Colors.White);
		}
	}

	// The button that fires, and where the aim is
	private void DrawAim()
	{
		Vector2 fire = GetFirePlace();
		bool isHeld = _fireFinger >= 0;

		DrawCircle(fire, FireRadius, isHeld ? new Color(FireColor, 0.4f) : new Color(FillColor, 0.55f));
		DrawArc(fire, FireRadius, 0f, Mathf.Tau, 56, isHeld ? FireColor : LineColor, isHeld ? 5f : 3f, true);
		Write("FIRE", fire, 22, Colors.White);

		if (_aimPlace == null)
			return;

		// On an enemy it shows where the shot goes, and orange that a tap still waits for it
		Vector2 place = _run.GetViewport().CanvasTransform * Aim;
		Color color = isHeld || IsHolding || _shotLeft > 0.0 ? FireColor : new Color(1f, 1f, 1f, 0.8f);

		DrawArc(place, CrossSize, 0f, Mathf.Tau, 32, color, 2f, true);

		foreach (Vector2 way in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
			DrawLine(place + way * (CrossSize - 6f), place + way * (CrossSize + 7f), color, 2f, true);
	}

	private void DrawStick(Stick stick, Vector2 home, bool fires)
	{
		Vector2 middle = stick.IsHeld ? stick.Middle : home;
		Vector2 knob = middle + stick.Way.LimitLength(1f) * Radius;

		DrawCircle(middle, Radius, FillColor);
		DrawArc(middle, Radius, 0f, Mathf.Tau, 64, fires && _isFiring ? FireColor : LineColor, fires ? 5f : 2.5f, true);

		if (fires)
			DrawArc(middle, Radius * FireFrom, 0f, Mathf.Tau, 48, new Color(LineColor, 0.2f), 1.5f, true);

		DrawCircle(knob, KnobRadius * Settings.TouchScale, fires && _isFiring ? FireColor : KnobColor);

		if (fires)
		{
			Write(_isFiring ? "" : "FIRE", middle - new Vector2(0f, Radius * 0.87f), 13, new Color(1f, 1f, 1f, 0.6f));
			return;
		}

		if (!Settings.HasCruise)
			return;

		// Where the thumb goes to keep flying
		int locked = FindLock();

		foreach (int way in new[] { 1, -1 })
		{
			Vector2 place = middle + new Vector2(0f, -way * Radius * 1.24f);
			var arrow = new[]
			{
				place + new Vector2(-11f, way * 6f),
				place + new Vector2(0f, -way * 6f),
				place + new Vector2(11f, way * 6f)
			};

			DrawPolyline(arrow, locked == way || _run.Cruise.Way == way ? OnColor : LineColor, 4f, true);
		}
	}

	private void DrawButton(Key key, Vector2 place)
	{
		bool isOn = IsOn(key);

		DrawCircle(place, ButtonRadius, isOn ? new Color(0.1f, 0.3f, 0.42f, 0.62f) : new Color(FillColor, 0.55f));
		DrawArc(place, ButtonRadius, 0f, Mathf.Tau, 40, isOn ? OnColor : LineColor, isOn ? 3f : 2f, true);
		Write(key == Key.Special ? "CLOAK" : key.ToString().ToUpperInvariant(), place, 15, Colors.White);
	}

	private void Write(string text, Vector2 middle, int size, Color color)
	{
		if (text == "")
			return;

		text = Words.T(text);
		Font font = GetThemeDefaultFont();
		float width = font.GetStringSize(text, fontSize: size).X;
		Vector2 place = middle + new Vector2(-width / 2f, (font.GetAscent(size) - font.GetDescent(size)) / 2f);

		DrawStringOutline(font, place, text, fontSize: size, size: 5, modulate: new Color(0f, 0f, 0f, 0.8f * color.A));
		DrawString(font, place, text, fontSize: size, modulate: color);
	}
}
