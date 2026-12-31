using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

// The sign of an augment in a hexagon. It is drawn and not a file, so it follows the look by
// itself and is sharp in every size. The color says how rare it is.
public partial class AugmentPicture : Control, ILooks
{
	// How much of the shape the sign fills
	private const float SignSize = 0.6f;
	private const int CirclePoints = 32;

	private readonly Augment _augment;

	// Godot creates one of these without arguments when it loads the script
	public AugmentPicture()
	{
	}

	// None is an empty slot
	public AugmentPicture(Augment augment, float size)
	{
		_augment = augment;
		CustomMinimumSize = Vector2.One * size;
		SizeFlagsVertical = SizeFlags.ShrinkCenter;
		SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void RefreshLook() => QueueRedraw();

	private static Color Back => UiLook.IsLogbook ? UiLook.SlotPaper : UiLook.IsGunmetal ? UiLook.SlotPlate : UiStyle.SlotBack;

	public override void _Draw()
	{
		float size = Mathf.Min(Size.X, Size.Y);
		Vector2 middle = Size / 2f;

		if (_augment == Augment.None)
		{
			DrawShape(middle, size, new Color(Back, 0.4f), new Color(UiStyle.Ink(UiStyle.Quiet), 0.6f));
			return;
		}

		Color color = UiStyle.Ink(Rarities.GetColor(Augments.Get(_augment).Rarity));

		DrawShape(middle, size, Back, color);
		DrawSign(this, _augment, middle, size * SignSize, color);
	}

	private void DrawShape(Vector2 middle, float size, Color back, Color line)
	{
		float radius = (size / 2f - 2f) * 1.04f;
		Vector2[] corners = Enumerable.Range(0, 6)
			.Select(i => middle + Vector2.FromAngle(Mathf.Tau * i / 6f) * radius)
			.ToArray();

		DrawColoredPolygon(corners, back);
		DrawPolyline(corners.Append(corners[0]).ToArray(), line, Mathf.Max(size * 0.04f, 1.5f), true);
	}

	// =========================
	// SIGNS
	// =========================

	// In a square of 100 x 100: C x y r is a circle, O the same only as a line, P a shape with
	// these points, L a line, and A x y r from to an arc in degrees
	private static readonly Dictionary<Augment, string> Signs = new()
	{
		[Augment.PlasmaFire] = "P 52,0 60,24 82,44 84,72 66,96 34,96 16,74 20,48 34,58 38,30",
		[Augment.Electrified] = "C 14 78 11;C 86 78 11;C 50 14 11;L 24,68 38,54 32,44 46,26;L 76,68 62,54 68,44 54,26;L 28,80 42,72 56,88 72,80",
		[Augment.HighVelocity] = "L 14,44 50,8 86,44;L 14,68 50,32 86,68;L 14,92 50,56 86,92",
		[Augment.DeepFrost] = "L 50,2 50,98;L 8,26 92,74;L 8,74 92,26;L 36,10 50,24 64,10;L 36,90 50,76 64,90;L 6,44 24,36 22,16;L 94,56 76,64 78,84;L 6,56 24,64 22,84;L 94,44 76,36 78,16",
		[Augment.Siphon] = "L 50,4 50,50;L 30,34 50,54 70,34;A 50 56 40 0 180;L 10,56 10,44;L 90,56 90,44",
		[Augment.Grudge] = "P 8,72 26,72 26,96 8,96;P 34,50 52,50 52,96 34,96;P 60,26 78,26 78,96 60,96;L 84,20 84,2 66,2;L 84,2 58,18",
		[Augment.PointBlank] = "P 2,20 44,50 2,80;P 98,20 56,50 98,80",
		[Augment.Ambush] = "A 50 86 58 218 322;A 50 14 58 38 142;C 50 50 14",
		[Augment.Overkill] = "O 32 50 22;L 0,50 92,50;L 72,28 96,50 72,72",
		[Augment.ChainReaction] = "C 24 70 20;C 62 48 14;C 86 24 10;L 6,38 14,48;L 34,34 32,44;L 60,20 60,28;L 84,56 76,54;L 52,76 46,74",
		[Augment.Undertow] = "C 50 50 9;L 4,4 32,32;L 32,12 32,32 12,32;L 96,4 68,32;L 68,12 68,32 88,32;L 4,96 32,68;L 32,88 32,68 12,68;L 96,96 68,68;L 68,88 68,68 88,68",
		[Augment.Recycler] = "A 50 50 36 200 330;A 50 50 36 20 150;L 84,8 82,34 56,30;L 16,92 18,66 44,70",
		[Augment.Finisher] = "L 4,64 96,64 96,94 4,94 4,64;P 12,72 32,72 32,86 12,86;L 32,6 68,46;L 68,6 32,46",
		[Augment.BlindSide] = "P 2,50 44,24 34,50 44,76;L 98,50 56,50;L 74,32 56,50 74,68",
		[Augment.Rampage] = "P 8,88 8,26 30,52 50,12 70,52 92,26 92,88",
		[Augment.Suppression] = "P 2,28 46,28 46,56 2,56;P 45,35 60,35 60,49 45,49;L 82,10 82,88;L 66,70 82,90 98,70",
		[Augment.Bypass] = "L 36,2 36,32;L 36,68 36,98;L 60,2 60,32;L 60,68 60,98;L 2,50 94,50;L 78,34 96,50 78,66",
		[Augment.BeamSustainer] = "L 2,20 98,20;L 82,6 98,20 82,34;L 14,50 78,50 78,90 14,90 14,50;P 22,58 44,58 44,82 22,82;L 90,62 90,78",
		[Augment.HeavyProjectiles] = "C 66 50 31;L 2,50 26,50;L 10,28 34,28;L 10,72 34,72",
		[Augment.HeavyRounds] = "P 50,2 74,34 74,82 26,82 26,34;L 22,96 78,96",
		[Augment.Piercing] = "L 2,50 90,50;L 70,30 94,50 70,70;L 44,10 44,34;L 44,66 44,90;O 44 50 14",
		[Augment.Ranging] = "L 6,94 6,72;L 28,94 28,56;L 50,94 50,40;L 72,94 72,22;L 94,94 94,6",
		[Augment.StoppingPower] = "L 4,50 44,50;L 28,32 46,50 28,68;L 58,10 58,90;L 76,22 76,78;L 92,34 92,66",
		[Augment.BigBlast] = "C 50 50 14;O 50 50 28;O 50 50 46",
		[Augment.DirectHit] = "O 50 50 44;O 50 50 26;C 50 50 11",
		[Augment.MoreShells] = "P 50,2 62,24 62,54 38,54 38,24;P 18,34 30,54 30,84 6,84 6,54;P 82,34 94,54 94,84 70,84 70,54",
		[Augment.Cloud] = "C 30 56 21;C 52 40 24;C 72 58 20;L 16,84 46,84;L 58,84 84,84",
		[Augment.BigWarheads] = "P 50,0 80,34 80,50 20,50 20,34;P 36,54 64,54 64,82 36,82;L 30,98 40,84;L 70,98 60,84",
		[Augment.Homing] = "A 40 60 40 180 350;P 98,40 66,48 84,72;C 40 62 9",
		[Augment.FastLoading] = "A 50 50 40 -60 200;P 58,2 88,14 62,34;L 50,26 50,52 68,62",
		[Augment.FastStart] = "P 98,50 66,30 66,70;L 60,50 26,50;L 4,50 14,50;L 50,26 18,26;L 50,74 18,74",
		[Augment.QuickStart] = "P 8,40 40,40 40,60 8,60;P 44,30 96,14 96,86 44,70",
		[Augment.Focus] = "L 4,8 50,50 4,92;L 4,50 50,50;C 72 50 20",
		[Augment.Sweep] = "L 2,50 98,50;O 26 50 15;O 60 50 15;L 82,34 98,50 82,66",
		[Augment.Efficient] = "P 30,14 70,14 70,96 30,96;L 40,4 60,4;L 84,40 84,84;L 72,70 84,86 96,70",
		[Augment.HighVoltage] = "P 40,0 10,54 32,54 24,98 58,42 38,42;P 80,0 50,54 72,54 64,98 98,42 78,42",
		[Augment.MoreBolts] = "L 50,4 50,34 20,58 20,94;L 50,34 50,94;L 50,34 80,58 80,94;C 50 10 10",
		[Augment.Discharge] = "C 14 50 12;L 28,50 44,34 52,62 66,44;O 84 50 14",
		[Augment.Paralysis] = "O 50 50 40;L 22,22 78,78;P 56,18 36,52 50,52 44,82 66,46 52,46",
		[Augment.HotLoads] = "P 28,30 44,54 44,84 12,84 12,54;P 72,30 88,54 88,84 56,84 56,54;L 28,4 28,18;L 72,4 72,18;L 12,97 88,97",
		[Augment.SharpEyes] = "A 50 84 58 216 324;A 50 16 58 36 144;O 50 50 16;C 50 50 6",
		[Augment.Interceptor] = "P 50,6 64,28 64,56 36,56 36,28;L 8,94 92,10;L 8,10 92,94",
		[Augment.RapidFire] = "P 6,40 24,50 6,60;P 34,40 52,50 34,60;P 62,40 80,50 62,60;L 6,20 66,20;L 6,80 66,80",
		[Augment.StrongBeam] = "L 50,6 50,94;L 6,50 94,50;O 50 50 26",
		[Augment.LongArm] = "L 6,50 94,50;L 22,32 6,50 22,68;L 78,32 94,50 78,68;L 50,36 50,64",
		[Augment.TwoAtOnce] = "C 16 50 14;L 32,44 66,24;L 32,56 66,76;C 82 18 14;C 82 82 14",
		[Augment.Afterglow] = "C 50 50 16;A 50 50 32 20 110;A 50 50 32 200 290;A 50 50 46 -40 60;A 50 50 46 140 240",
		[Augment.BiggerWing] = "P 50,4 70,40 30,40;P 22,50 42,86 2,86;P 78,50 98,86 58,86",
		[Augment.Dogfighters] = "P 6,10 44,22 18,48;P 94,90 56,78 82,52;A 50 50 34 -60 30;A 50 50 34 120 210",
		[Augment.FirstStrike] = "P 50,2 70,46 30,46;L 50,56 50,70;L 28,96 50,76 72,96",
		[Augment.QuickDeck] = "P 50,2 72,40 28,40;L 20,54 80,54;L 20,74 80,74;L 20,94 80,94"
	};

	private static readonly char[] Spaces = { ' ', ',' };

	private static void DrawSign(CanvasItem on, Augment augment, Vector2 middle, float size, Color color)
	{
		if (!Signs.TryGetValue(augment, out string sign))
			return;

		float width = Mathf.Max(size * 0.09f, 1.4f);
		float scale = size / 100f;
		Vector2 corner = middle - Vector2.One * size / 2f;

		foreach (string part in sign.Split(';'))
		{
			float[] numbers = part[2..].Split(Spaces).Select(number => float.Parse(number, CultureInfo.InvariantCulture)).ToArray();
			Vector2 first = corner + new Vector2(numbers[0], numbers[1]) * scale;

			switch (part[0])
			{
				case 'C':
					on.DrawCircle(first, numbers[2] * scale, color, true, -1f, true);
					break;

				case 'O':
					on.DrawArc(first, numbers[2] * scale, 0f, Mathf.Tau, CirclePoints, color, width, true);
					break;

				case 'A':
					on.DrawArc(first, numbers[2] * scale, Mathf.DegToRad(numbers[3]), Mathf.DegToRad(numbers[4]), CirclePoints, color, width, true);
					break;

				case 'P':
					on.DrawColoredPolygon(GetPoints(numbers, corner, scale), color);
					break;

				default:
					on.DrawPolyline(GetPoints(numbers, corner, scale), color, width, true);
					break;
			}
		}
	}

	private static Vector2[] GetPoints(float[] numbers, Vector2 corner, float scale)
	{
		var points = new Vector2[numbers.Length / 2];

		for (int i = 0; i < points.Length; i++)
			points[i] = corner + new Vector2(numbers[i * 2], numbers[i * 2 + 1]) * scale;

		return points;
	}
}
