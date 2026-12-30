using System.Linq;
using Godot;

// A thin line around a gun while its Rampage goes on. Only a picture, every machine has its
// own.
public partial class RampageOutline : Node2D
{
	private const float Faintest = 0.25f;
	private const float Strongest = 0.6f;
	private const double FadeTime = 1.0;

	// Around the picture, in pixels. Many guns go up to the edge of theirs.
	private const float Room = 2f;

	private static readonly Color LineColor = new(1f, 0.55f, 0.2f);

	private readonly Gun _gun;
	private readonly Texture2D _picture;
	private double _timeLeft;
	private float _strength;

	// Godot creates one of these without arguments when it loads the script
	public RampageOutline()
	{
	}

	private RampageOutline(Gun gun)
	{
		_gun = gun;
		_picture = gun.Get("texture").As<Texture2D>();

		var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/thin_outline.gdshader") };

		material.SetShaderParameter("line_color", LineColor);
		material.SetShaderParameter("picture_size", _picture.GetSize());
		Material = material;
	}

	// Part is how much of the most bonus it has. When it is already there, its time starts over.
	public static void Show(Gun gun, float part)
	{
		RampageOutline outline = gun.GetChildren().OfType<RampageOutline>().FirstOrDefault();

		if (outline == null)
		{
			outline = new RampageOutline(gun);
			gun.AddChild(outline);
		}

		outline._timeLeft = AugmentRules.RampageTime;
		outline._strength = Mathf.Lerp(Faintest, Strongest, part);
		outline.Refresh();
	}

	public override void _Process(double delta)
	{
		_timeLeft -= delta;

		if (_timeLeft <= 0.0)
			QueueFree();
		else
			Refresh();
	}

	// The picture of a big gun jumps back with every shot
	private void Refresh()
	{
		Position = _gun.Get("offset").AsVector2();
		SelfModulate = new Color(1f, 1f, 1f, _strength * (float)Mathf.Min(_timeLeft / FadeTime, 1.0));
	}

	// Bigger than the picture, which is in the middle of it
	public override void _Draw()
	{
		if (_picture == null)
			return;

		Vector2 size = _picture.GetSize();
		Vector2[] corners = { new(-0.5f, -0.5f), new(0.5f, -0.5f), new(0.5f, 0.5f), new(-0.5f, 0.5f) };

		DrawColoredPolygon(
			corners.Select(corner => corner * (size + Vector2.One * Room * 2f)).ToArray(),
			Colors.White,
			corners.Select(corner => corner * (size + Vector2.One * Room * 2f) / size + Vector2.One / 2f).ToArray(),
			_picture
		);
	}
}
