using Godot;

// The light of a bolt of energy: it shines on ships, rocks and walls that the shot flies
// past, but never on what is behind them. Where the shot hits, it flashes for a moment.
// Only for the eyes, every machine has its own.
public partial class ShotLight : PointLight2D
{
	// How far it reaches
	[Export]
	public float Radius = 120f;

	// High, because everything in space is dark
	[Export]
	public float Brightness = 12f;

	// White paper can't get any brighter, so there the light colors it instead
	private const float PaperEnergy = 1.4f;

	// Stars, darkness and floors are drawn below this
	private const int LowestLit = -4;

	// Godot can't show more than 256 lights at once, and explosions need some too
	private const int Most = 120;

	private const float HitFactor = 1.8f;
	private const float HitTime = 0.16f;
	private const float FadeTime = 0.08f;

	private static int _count;

	private float _strength = 1f;
	private float _fadeTime;
	private float _left = 1f;

	public override void _EnterTree()
	{
		_count++;
	}

	public override void _ExitTree()
	{
		_count--;
	}

	public override void _Ready()
	{
		BlendMode = VisualStyle.IsPaper ? BlendModeEnum.Mix : BlendModeEnum.Add;
		RangeZMin = LowestLit;
		Enabled = _count <= Most && !Settings.HasFewerEffects;
		Shine();

		// The shot is bright already, its own light would only make it white
		GetParent<CanvasItem>().LightMask = 0;

		foreach (Node node in GetParent().GetChildren())
		{
			if (node is CanvasItem item)
				item.LightMask = 0;
		}
	}

	// Only the hue counts, because the colors of shots are above 1
	public void SetHue(Color color)
	{
		float brightest = Mathf.Max(color.R, Mathf.Max(color.G, color.B));
		Color = new Color(color.R / brightest, color.G / brightest, color.B / brightest);
	}

	// Stays behind when the shot is gone, and goes out by itself
	public void Leave(bool hasHit)
	{
		if (!Enabled)
			return;

		_strength = hasHit ? HitFactor : 1f;
		_fadeTime = hasHit ? HitTime : FadeTime;
		Reparent(GetParent().GetParent());
		Shine();
	}

	public override void _Process(double delta)
	{
		if (_fadeTime > 0f)
			_left -= (float)delta / _fadeTime;

		if (_left <= 0f)
		{
			QueueFree();
			return;
		}

		Shine();
	}

	private void Shine()
	{
		float size = Radius * 2f / Texture.GetWidth();

		// Less energy would make paper dark, so there it gets smaller
		if (BlendMode == BlendModeEnum.Mix)
		{
			Energy = PaperEnergy;
			TextureScale = size * Mathf.Sqrt(_strength) * Mathf.Max(_left, 0.01f);
			return;
		}

		Energy = Brightness * _strength * _left * _left;
		TextureScale = size;
	}
}
