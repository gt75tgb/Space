using Godot;

// The edges of the screen turn red when you get hit, and stay a bit red while
// there isn't much hull left.
public partial class HurtOverlay : TextureRect
{
	// Seconds until a hit can't be seen any more
	private const float FadeTime = 0.6f;

	// With less than this part of the hull it starts to pulse
	private const float LowHull = 0.3f;
	private const float PulseSpeed = 4f;

	private static readonly Color EdgeColor = new(0.9f, 0.08f, 0.05f);

	// A hit that takes this part of the hull shows the full color
	private const float StrongHit = 0.12f;

	// Seconds that a controller shakes
	private const float RumbleTime = 0.18f;

	// Whose controller shakes
	public Seat Seat { get; set; }

	private float _last = -1f;
	private float _flash;
	private bool _isLow;
	private float _time;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ExpandMode = ExpandModeEnum.IgnoreSize;
		StretchMode = StretchModeEnum.Scale;

		var gradient = new Gradient
		{
			Offsets = new[] { 0.62f, 1f },
			Colors = new[] { new Color(EdgeColor, 0f), EdgeColor }
		};

		Texture = new GradientTexture2D
		{
			Gradient = gradient,
			Width = 256,
			Height = 144,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new Vector2(0.5f, 0.5f),
			FillTo = new Vector2(1.06f, 0.94f)
		};

		Modulate = Colors.Transparent;
	}

	// Life is hull and armor together. Below 0 without a ship.
	public void Show(float life, float hull, float maxHull)
	{
		if (life >= 0f && _last > life)
		{
			float strength = Mathf.Clamp((_last - life) / maxHull / StrongHit, 0.35f, 1f);

			_flash = Mathf.Max(_flash, strength);
			Seat?.Pad.Rumble(strength, RumbleTime);
		}

		_last = life;
		_isLow = life >= 0f && hull < maxHull * LowHull;
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;
		_flash = Mathf.Max(_flash - (float)delta / FadeTime, 0f);

		float low = _isLow ? 0.2f + 0.1f * Mathf.Sin(_time * PulseSpeed) : 0f;

		Modulate = new Color(1f, 1f, 1f, Mathf.Max(_flash * 0.55f, low));
	}
}
