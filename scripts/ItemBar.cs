using System.Collections.Generic;
using System.Linq;
using Godot;

// The bottom of the screen during a fight: the guns on the left, with the one
// that fires lit up, and the utility items with their keys on the right. The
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
	public void Show(Ship ship, int activeMount)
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

			bool isActive = pair.Key == activeMount || ship.Data.FiresTogether;
			bool isBlocked = ship.IsBlocked(ship.Mounts[pair.Key]);

			pair.Value.Panel.AddThemeStyleboxOverride(
				"panel",
				isActive ? ActiveStyle : NormalStyle
			);
			pair.Value.Panel.Modulate = isActive ? Colors.White : RestingColor;

			Gun gun = ship.Mounts[pair.Key].Gun;

			if (gun is Hangar)
			{
				Wing wing = ship.Run.Wings.Find(ship.OwnerId, pair.Key);

				pair.Value.Text.Text = $"{DescribeOrder(wing)}\n{wing?.Count ?? 0} +{gun.Ammo}";
				pair.Value.Text.AddThemeFontSizeOverride("font_size", 12);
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
		string text = slot.Data.IsPassive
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

		foreach (Container list in new Container[] { guns, utilities })
		{
			foreach (Node child in list.GetChildren())
				child.QueueFree();
		}

		if (ship == null)
			return;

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
			if (ship.Mounts[i].Weapon is not { } weapon)
				continue;

			_guns[i] = weapon.IsAutomatic
				? AddSquare(small, weapon.Icon, SmallSquareSize, AutoStyle)
				: AddSquare(guns, weapon.Icon, SquareSize, NormalStyle);
		}

		guns.AddChild(small);

		foreach (UtilitySlot slot in ship.Utilities.Take(ship.Data.UtilitySlots))
		{
			_utilities.Add(AddSquare(utilities, slot?.Data.Icon, SquareSize, NormalStyle));
			_hadUtility.Add(slot != null);
		}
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
