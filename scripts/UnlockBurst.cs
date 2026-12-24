using System;
using Godot;

// The light behind a new unlock: sparks that are pulled in, rings, sparks that fly away and
// rays that turn slowly. Its middle is at its own position. See UnlockPopup for the times.
public partial class UnlockBurst : Control
{
	private const float RaysSize = 1300f;
	private const int PulledSparks = 46;
	private const int ThrownSparks = 90;
	private const float GlowSize = 620f;
	private const float RingTime = 0.75f;

	private readonly record struct Spark(float Angle, float Reach, float Start, float Life, float Width, Color Color);

	private readonly Color _color;
	private readonly Spark[] _pulled = Array.Empty<Spark>();
	private readonly Spark[] _thrown = Array.Empty<Spark>();
	private readonly GradientTexture2D _glow;
	private readonly ColorRect _rays;
	private readonly ShaderMaterial _light;
	private float _time;

	public UnlockBurst(Color color)
	{
		_color = color;
		MouseFilter = MouseFilterEnum.Ignore;
		Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

		_glow = new GradientTexture2D
		{
			Width = 128,
			Height = 128,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new Vector2(0.5f, 0.5f),
			FillTo = new Vector2(1f, 0.5f),
			Gradient = new Gradient
			{
				Offsets = new[] { 0f, 0.35f, 0.7f, 1f },
				Colors = new[] { Colors.White, new Color(1f, 1f, 1f, 0.3f), new Color(1f, 1f, 1f, 0.05f), new Color(1f, 1f, 1f, 0f) }
			}
		};

		_light = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/unlock_rays.gdshader") };
		_rays = new ColorRect
		{
			Color = color,
			Size = Vector2.One * RaysSize,
			Position = -Vector2.One * RaysSize / 2f,
			Material = _light,
			ShowBehindParent = true,
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_rays);

		int share = Settings.HasFewerEffects ? 3 : 1;
		var random = new Random();

		_pulled = new Spark[PulledSparks / share];
		_thrown = new Spark[ThrownSparks / share];

		// All of the pulled ones have arrived when it bursts
		const float Charge = UnlockPopup.Burst - UnlockPopup.Slam;

		for (int i = 0; i < _pulled.Length; i++)
		{
			float life = 0.25f + 0.2f * random.NextSingle();
			_pulled[i] = CreateSpark(random, 200f, 380f, UnlockPopup.Slam + (Charge - life) * random.NextSingle(), life);
		}

		for (int i = 0; i < _thrown.Length; i++)
			_thrown[i] = CreateSpark(random, 160f, 560f, UnlockPopup.Burst, 0.6f + 0.9f * random.NextSingle());
	}

	// Godot creates one of these without arguments when it loads the script
	public UnlockBurst()
	{
	}

	private Spark CreateSpark(Random random, float closest, float furthest, float start, float life) => new(
		Mathf.Tau * random.NextSingle(),
		Mathf.Lerp(closest, furthest, random.NextSingle()),
		start,
		life,
		1.5f + 2f * random.NextSingle(),
		_color.Lerp(Colors.White, 0.7f * random.NextSingle())
	);

	public void Show(float time)
	{
		_time = time;
		TurnRays();
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_glow == null)
			return;

		DrawGlow();

		DrawRing(UnlockPopup.Slam, 260f, 5f);
		DrawRing(UnlockPopup.Burst, 520f, 12f);
		DrawRing(UnlockPopup.Burst + 0.12f, 380f, 5f);

		foreach (Spark spark in _pulled)
			DrawSpark(spark, part => 1f - part * part);

		foreach (Spark spark in _thrown)
			DrawSpark(spark, part => 0.1f + 0.9f * (1f - Mathf.Pow(1f - part, 3f)));
	}

	// Grows while light is pulled in, and stays faintly behind the new thing
	private void DrawGlow()
	{
		float strength = _time < UnlockPopup.Burst
			? 0.6f * Mathf.Clamp((_time - UnlockPopup.Slam) / (UnlockPopup.Burst - UnlockPopup.Slam), 0f, 1f)
			: 0.3f + 0.6f * Mathf.Exp(-(_time - UnlockPopup.Burst) * 3f);

		float size = GlowSize * (0.4f + 0.6f * strength);
		DrawTextureRect(_glow, new Rect2(-Vector2.One * size / 2f, Vector2.One * size), false, new Color(_color, strength));
	}

	private void TurnRays()
	{
		float since = Mathf.Max(_time - UnlockPopup.Burst, 0f);

		_rays.Visible = since > 0f;
		_light.SetShaderParameter("open", 1f - Mathf.Exp(-since * 5f));
		_light.SetShaderParameter("turn", Settings.HasFewerEffects ? 0f : since * 0.12f);
	}

	private void DrawRing(float start, float reach, float width)
	{
		float part = (_time - start) / RingTime;

		if (part is <= 0f or >= 1f)
			return;

		float left = 1f - part;
		float radius = Mathf.Lerp(50f, reach, 1f - left * left * left);

		DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 96, new Color(_color.Lightened(0.3f), left * left), 1f + width * left, true);
	}

	// A short line along its way. Place says how far out it is after a part of its life.
	private void DrawSpark(Spark spark, Func<float, float> place)
	{
		const float Tail = 0.07f;
		float part = (_time - spark.Start) / spark.Life;

		if (part is <= 0f or >= 1f)
			return;

		Vector2 way = Vector2.FromAngle(spark.Angle) * spark.Reach;
		float alpha = Mathf.Min(part * 6f, 1f) * Mathf.Min((1f - part) * 2f, 1f);

		DrawLine(
			way * place(Mathf.Max(part - Tail, 0f)),
			way * place(part),
			new Color(spark.Color, alpha),
			spark.Width,
			true
		);
	}
}
