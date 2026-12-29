using Godot;

// Where the power goes with the shield charging on the left, and without it on
// the right.
public partial class ShieldSwitchPicture : NewsPicture
{
	private const float RightHalf = 490f;

	private static readonly Vector2 PowerPlace = new(205f, 78f);
	private static readonly Vector2 PowerSize = new(130f, 30f);
	private static readonly Vector2 ShieldPlace = new(105f, 215f);
	private static readonly Vector2 WeaponPlace = new(315f, 215f);
	private static readonly Vector2 KeyPlace = new(430f, 150f);
	private static readonly Vector2 KeySize = new(52f, 52f);

	private static readonly Color OffColor = new(0.45f, 0.5f, 0.58f);

	public override void _Ready()
	{
		AddOwnStatus(ShieldPlace, 1f).ShowExample((100, 100), (34, 60), (25, 50));
		AddOwnStatus(GetRight(ShieldPlace), 1f).ShowExample((100, 100), (34, 60), (25, 50), false);
	}

	private static Vector2 GetRight(Vector2 place) => place + new Vector2(RightHalf, 0f);

	public override void _Draw()
	{
		DrawHalf(Vector2.Zero, true);
		DrawHalf(GetRight(Vector2.Zero), false);
		DrawKey(KeyPlace);
	}

	private void DrawHalf(Vector2 corner, bool isCharging)
	{
		Vector2 power = corner + PowerPlace;
		var bar = new Rect2(power - PowerSize / 2f, PowerSize);

		Write(isCharging ? "Shield charging on" : "Shield charging off", power - new Vector2(0f, 50f), 18, Colors.White);
		DrawRect(bar, UiStyle.Power.Darkened(0.35f));
		DrawRect(bar, UiStyle.Power, false, 2f);
		Write("Power", power, 17, Colors.White);

		Vector2 toShield = corner + ShieldPlace + new Vector2(0f, -58f);
		Vector2 toWeapon = corner + WeaponPlace + new Vector2(0f, -58f);
		Vector2 fromLeft = power + new Vector2(-40f, PowerSize.Y / 2f + 5f);
		Vector2 fromRight = power + new Vector2(40f, PowerSize.Y / 2f + 5f);

		if (isCharging)
		{
			DrawArrow(fromLeft, toShield, UiStyle.Shield, 1.4f);
			DrawArrow(fromRight, toWeapon, UiStyle.Power, 1.4f);
		}
		else
		{
			DrawArrow(fromLeft, toShield, OffColor);
			DrawCross((fromLeft + toShield) / 2f);
			DrawArrow(fromRight, toWeapon, UiStyle.Power, 2.8f);
		}

		DrawIcon(GD.Load<Texture2D>("res://sprites/Beam_lance.png"), corner + WeaponPlace, 92f);
		Write("Shield", corner + ShieldPlace + new Vector2(0f, 70f), 16, UiStyle.Shield);
		Write("Weapons", corner + WeaponPlace + new Vector2(0f, 70f), 16, UiStyle.Power);
	}

	private void DrawCross(Vector2 middle)
	{
		foreach (float side in new[] { -1f, 1f })
		{
			var reach = new Vector2(9f, 9f * side);
			DrawLine(middle - reach, middle + reach, UiStyle.Bad, 4f, true);
		}
	}

	// The key of this player, with an arrow to what it does
	private void DrawKey(Vector2 middle)
	{
		string key = KeyBindings.GetKeyName("toggle_shield", true);
		Font font = GetThemeDefaultFont();
		float width = Mathf.Max(KeySize.X, font.GetStringSize(key, fontSize: 24).X + 20f);
		var place = new Rect2(middle - new Vector2(width, KeySize.Y) / 2f, new Vector2(width, KeySize.Y));
		var cap = new StyleBoxFlat { BgColor = UiStyle.SlotBack, BorderColor = Colors.White };

		cap.SetBorderWidthAll(2);
		cap.BorderWidthBottom = 5;
		cap.SetCornerRadiusAll(7);
		DrawStyleBox(cap, place);
		Write(key, middle - new Vector2(0f, 2f), 24, Colors.White);
		DrawArrow(middle + new Vector2(-32f, 46f), middle + new Vector2(32f, 46f), Colors.White);
	}
}
