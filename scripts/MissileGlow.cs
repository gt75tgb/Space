using Godot;

// The light of a burning engine: a soft glow that can be seen against the dark,
// and a real light that shines on ships and rocks nearby. It flickers a bit.
public partial class MissileGlow : Node2D
{
	[Export]
	public Color Color = new(1f, 0.6f, 0.25f);

	// How far the light reaches
	[Export]
	public float Radius = 170f;

	// High, because everything in space is dark
	[Export]
	public float Energy = 3.5f;

	// How much of it comes and goes, and how fast
	private const float Flicker = 0.18f;
	private const float FlickerSpeed = 0.023f;

	// The glow is smaller than what it lights up
	private const float HaloPart = 0.4f;
	private const float HaloStrength = 0.28f;

	private Sprite2D _halo;
	private PointLight2D _light;
	private float _phase;

	public override void _Ready()
	{
		_halo = GetNode<Sprite2D>("Halo");
		_light = GetNode<PointLight2D>("Light");
		_phase = GD.Randf() * 100f;

		_halo.Scale = Vector2.One * Radius * HaloPart * 2f / _halo.Texture.GetWidth();
		_light.TextureScale = Radius * 2f / _light.Texture.GetWidth();
		_light.Color = Color;
		Shine(1f);
	}

	public override void _Process(double delta)
	{
		float time = Time.GetTicksMsec() * FlickerSpeed + _phase;

		// Two waves that don't fit together never look like a pattern
		Shine(1f + Flicker * 0.5f * (Mathf.Sin(time) + Mathf.Sin(time * 2.3f)));
	}

	private void Shine(float strength)
	{
		_light.Energy = Energy * strength * VisualStyle.LightFactor;
		_halo.Modulate = new Color(Color, HaloStrength * strength);
	}
}
