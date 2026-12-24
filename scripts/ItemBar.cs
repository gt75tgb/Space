using System.Collections.Generic;
using System.Linq;
using Godot;

// The bottom of the screen during a fight: the guns on the left, with those
// that fire lit up and the hangar that the next order is for in blue, and the utility items with their keys on the right. The
// own hull, shield and armor are between them, see OwnStatus.
public partial class ItemBar : HBoxContainer
{
	private static readonly Vector2 SquareSize = new(56f, 56f);

	// Small weapons need no attention, so they are together in two rows
	private static readonly Vector2 SmallSquareSize = new(27f, 27f);
	private const int SmallColumns = 3;
	private const int SmallRows = 2;
	private const int SmallGap = 2;

	private static readonly StyleBoxFlat NormalStyle = CreateStyle(new Color(0.4f, 0.4f, 0.4f));
	private static readonly StyleBoxFlat ActiveStyle = CreateStyle(new Color(1f, 0.85f, 0.3f));
	private static readonly StyleBoxFlat PickedStyle = CreateStyle(new Color(0.35f, 0.85f, 1f));
	private static readonly StyleBoxFlat AutoStyle = CreateStyle(new Color(0.35f, 0.72f, 0.5f), 1);

	private static readonly Color RestingColor = new(1f, 1f, 1f, 0.45f);

	private readonly record struct Square(PanelContainer Panel, Label Text);

	// Mount index -> square
	private readonly Dictionary<int, Square> _guns = new();
	private readonly List<Square> _utilities = new();
	private readonly List<bool> _hadUtility = new();

	private static readonly Color UsedColor = new(1f, 1f, 1f, 0.25f);

	// What the squares were made for
	private Ship _ship;

	// Fingers aren't exact, so a bit around a square counts too
	private const float TouchGrow = 5f;

	// On a phone the squares are buttons, as big as the room for them, in one row or in two.
	// They are never higher than the hull with its power. Small weapons aren't shown there.
	private const float BiggestSquare = 118f;
	private const int ButtonGap = 8;

	private float _squareSize = SquareSize.X;
	private GridContainer _gunGrid;
	private GridContainer _utilityGrid;

	// Makes the squares as big as they fit into this width
	public void Fit(float width)
	{
		if (_ship == null || _gunGrid == null)
			return;

		float room = width - GetNode<Control>("OwnStatus").CustomMinimumSize.X - 2f * GetThemeConstant("separation");
		float one = FindSize(room, 1);
		float two = FindSize(room, 2);
		int rows = two > one ? 2 : 1;
		float size = Mathf.Max(one, two);

		_gunGrid.Columns = GetColumns(_guns.Count, rows);
		_utilityGrid.Columns = GetColumns(_utilities.Count, rows);

		if (Mathf.IsEqualApprox(size, _squareSize))
			return;

		_squareSize = size;
		ResizeSquares();
	}

	private static int GetColumns(int count, int rows) => Mathf.Max(Mathf.CeilToInt(count / (float)rows), 1);

	private float FindSize(float room, int rows)
	{
		int guns = GetColumns(_guns.Count, rows);
		int utilities = GetColumns(_utilities.Count, rows);
		float wide = (room - (guns + utilities - 2) * ButtonGap) / (guns + utilities);
		float high = (BiggestSquare - (rows - 1) * ButtonGap) / rows;

		return Mathf.Floor(Mathf.Max(Mathf.Min(wide, high), 20f));
	}

	private void ResizeSquares()
	{
		foreach (Square square in _guns.Values.Concat(_utilities))
		{
			square.Panel.CustomMinimumSize = Vector2.One * _squareSize;
			square.Text.AddThemeFontSizeOverride("font_size", GetFontSize(14));
		}
	}

	private static GridContainer AddGrid(HBoxContainer list)
	{
		var grid = new GridContainer
		{
			MouseFilter = MouseFilterEnum.Ignore,
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};

		grid.AddThemeConstantOverride("h_separation", ButtonGap);
		grid.AddThemeConstantOverride("v_separation", ButtonGap);

		// Next to each other instead of the same room on both sides of the hull
		list.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		list.AddChild(grid);
		return grid;
	}

	private int GetFontSize(int normal) => Mathf.RoundToInt(normal * Mathf.Clamp(_squareSize / SquareSize.X, 0.8f, 1.6f));

	// The mount of the big gun at this place on the screen, null without one
	public int? FindWeapon(Vector2 place)
	{
		foreach (var pair in _guns)
		{
			if (_ship?.Mounts[pair.Key].Weapon is { IsAutomatic: false } && IsAt(pair.Value, place))
				return pair.Key;
		}

		return null;
	}

	public int? FindUtility(Vector2 place)
	{
		int index = _utilities.FindIndex(square => IsAt(square, place));
		return index >= 0 ? index : null;
	}

	private bool IsAt(Square square, Vector2 place)
	{
		return IsVisibleInTree() && square.Panel.GetGlobalRect().Grow(TouchGrow).HasPoint(place);
	}

	private static StyleBoxFlat CreateStyle(Color border, int width = 3)
	{
		var style = new StyleBoxFlat
		{
			BgColor = new Color(UiStyle.SlotBack, 0.85f),
			BorderColor = border
		};

		style.SetBorderWidthAll(width);
		style.SetCornerRadiusAll(4);
		return style;
	}

	// Ship is null when the player has none.
	public void Show(Ship ship)
	{
		if (ship != _ship)
			CreateSquares(ship);

		if (ship == null)
			return;

		foreach (var pair in _guns)
		{
			if (ship.Mounts[pair.Key].Weapon.IsAutomatic)
			{
				ShowAutomatic(ship, pair.Value, ship.Mounts[pair.Key]);
				continue;
			}

			bool isHangar = ship.Mounts[pair.Key].Gun is Hangar;
			bool isActive = !isHangar && (ship.Run.IsChosen(pair.Key) || ship.Data.FiresTogether);
			bool isPicked = isHangar && ship.Run.PickedHangar == pair.Key;
			bool isBlocked = ship.IsBlocked(ship.Mounts[pair.Key]);

			pair.Value.Panel.AddThemeStyleboxOverride(
				"panel",
				isPicked ? PickedStyle : isActive ? ActiveStyle : NormalStyle
			);
			pair.Value.Panel.Modulate = isActive || isPicked || (isHangar && ship.Run.Wings.Find(ship.OwnerId, pair.Key)?.Order != WingOrder.Land)
				? Colors.White
				: RestingColor;

			Gun gun = ship.Mounts[pair.Key].Gun;

			if (gun is Hangar)
			{
				Wing wing = ship.Run.Wings.Find(ship.OwnerId, pair.Key);

				pair.Value.Text.Text = $"{DescribeOrder(wing)}\n{wing?.Count ?? 0} +{gun.Ammo}";
				pair.Value.Text.AddThemeFontSizeOverride("font_size", GetFontSize(12));
				pair.Value.Text.Modulate = Colors.White;
				continue;
			}

			pair.Value.Text.Text = isBlocked ? "blocked" : DescribeState(gun);
			pair.Value.Text.Modulate = isBlocked ? UiStyle.Bad : Colors.White;
		}

		for (int i = 0; i < _utilities.Count; i++)
			ShowUtility(ship, i);
	}

	private static string DescribeOrder(Wing wing) => wing?.Order switch
	{
		WingOrder.Attack => "attack",
		WingOrder.Land => wing.Count > 0 ? "landing" : "inside",
		_ => "defend"
	};

	// How strong a beam is or the time until the next shot if there is any, otherwise the
	// ammo
	private static string DescribeState(Gun gun)
	{
		if (gun is SalvoGun { Loaded: > 0 } salvo)
			return $"{salvo.Loaded}/{salvo.MaxLoaded}";

		if (gun is GrowingBeamGun { IsFiring: true } beam)
			return $"{beam.Strength * 100f:0}%";

		if (gun is ChargeGun { IsCharging: true } ball)
			return $"{ball.Energy * 100f:0}%";

		// Faster ones would only flicker
		if (gun.FireRate <= 1f && gun.CooldownLeft > 0.05)
			return $"{gun.CooldownLeft:0.0} s";

		return gun.MaxAmmo > 0 ? gun.Ammo.ToString() : "";
	}

	// Darker while there isn't enough power for it
	private static void ShowAutomatic(Ship ship, Square square, GunMountScript mount)
	{
		square.Panel.AddThemeStyleboxOverride("panel", AutoStyle);
		square.Panel.Modulate = ship.IsBlocked(mount)
			? UiStyle.Bad
			: ship.HasPowerToSpare(mount.Gun) ? Colors.White : RestingColor;
	}

	private void ShowUtility(Ship ship, int index)
	{
		Square square = _utilities[index];
		UtilitySlot slot = ship.Utilities[index];

		// Empty from the start, or bulkheads that have saved the ship
		if (slot == null && !_hadUtility[index])
			return;

		if (slot == null || slot.IsUsedUp)
		{
			square.Text.Text = "used";
			square.Panel.Modulate = UsedColor;
			return;
		}

		bool isReady = slot.CooldownLeft <= 0.0 && ship.Power.Has(slot.PowerCost);

		// Passive items have nothing to press
		// Nothing to press on a touch screen but the square itself
		string text = slot.Data.IsPassive || FightInput.IsTouch
			? ""
			: KeyBindings.GetShortName($"utility_{index + 1}");

		switch (slot.Data.Kind)
		{
			case UtilityKind.DirectedShield when ship.Projector.IsUp:
				text = $"{Mathf.CeilToInt(ship.Projector.Charge)} left";
				isReady = true;
				break;

			case UtilityKind.RepairKit when ship.Run.GetHullShare(ship.OwnerId) >= 1f:
				isReady = false;
				break;

			case UtilityKind.ShieldWave or UtilityKind.ShieldLink when isReady:
				isReady = ship.Shield is { IsUp: true, Current: >= 1f };
				break;

			case UtilityKind.Countermeasures when isReady:
				isReady = ship.Run.HasCounterTarget(ship, slot.Numbers.Radius);
				break;

			default:
				break;
		}

		if (slot.CooldownLeft > 0.0 && !isReady)
			text = ship.IsJammed ? "jammed" : $"{Mathf.CeilToInt(slot.CooldownLeft)} s";

		square.Text.Text = text;
		square.Panel.Modulate = isReady ? Colors.White : RestingColor;
	}

	private void CreateSquares(Ship ship)
	{
		_ship = ship;
		_guns.Clear();
		_utilities.Clear();
		_hadUtility.Clear();

		var guns = GetNode<HBoxContainer>("Guns");
		var utilities = GetNode<HBoxContainer>("Utilities");

		_gunGrid = _utilityGrid = null;

		foreach (Container list in new Container[] { guns, utilities })
		{
			foreach (Node child in list.GetChildren())
				child.QueueFree();
		}

		if (ship == null)
			return;

		Container gunList = guns;
		Container utilityList = utilities;

		if (FightInput.IsTouch)
		{
			gunList = _gunGrid = AddGrid(guns);
			utilityList = _utilityGrid = AddGrid(utilities);
		}

		var small = new GridContainer
		{
			Columns = Mathf.Max(
				SmallColumns,
				Mathf.CeilToInt(ship.Mounts.Count(mount => mount.Weapon?.IsAutomatic == true) / (float)SmallRows)
			),
			MouseFilter = MouseFilterEnum.Ignore,
			SizeFlagsVertical = SizeFlags.ShrinkCenter
		};

		small.AddThemeConstantOverride("h_separation", SmallGap);
		small.AddThemeConstantOverride("v_separation", SmallGap);

		for (int i = 0; i < ship.Mounts.Count; i++)
		{
			if (ship.Mounts[i].Weapon is not { } weapon || (FightInput.IsTouch && weapon.IsAutomatic))
				continue;

			_guns[i] = weapon.IsAutomatic
				? AddSquare(small, weapon.Icon, SmallSquareSize, AutoStyle)
				: AddSquare(gunList, weapon.Icon, SquareSize, NormalStyle);
		}

		if (FightInput.IsTouch)
			small.Free();
		else
			guns.AddChild(small);

		foreach (UtilitySlot slot in ship.Utilities.Take(ship.Data.UtilitySlots))
		{
			_utilities.Add(AddSquare(utilityList, slot?.Data.Icon, SquareSize, NormalStyle));
			_hadUtility.Add(slot != null);
		}

		if (FightInput.IsTouch)
			ResizeSquares();
	}

	private static Square AddSquare(Container list, Texture2D icon, Vector2 size, StyleBoxFlat style)
	{
		var panel = new PanelContainer
		{
			CustomMinimumSize = size,
			SizeFlagsVertical = SizeFlags.ShrinkCenter,
			MouseFilter = MouseFilterEnum.Ignore
		};

		panel.AddThemeStyleboxOverride("panel", style);
		panel.AddChild(new TextureRect
		{
			Texture = UiStyle.GetIcon(icon),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore
		});

		var text = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Right,
			SizeFlagsVertical = SizeFlags.ShrinkEnd
		};

		text.AddThemeFontSizeOverride("font_size", 14);
		text.AddThemeConstantOverride("outline_size", 4);
		text.AddThemeColorOverride("font_outline_color", Colors.Black);
		panel.AddChild(text);

		list.AddChild(panel);
		return new Square(panel, text);
	}
}
