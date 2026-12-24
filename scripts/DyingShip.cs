using System.Collections.Generic;
using Godot;

// What is left of a big enemy: small explosions run along its hull, then it breaks in
// two, and the halves drift apart and burn out. Only for the eyes. Every machine makes
// its own from what it shows, and nothing can hit it any more.
public partial class DyingShip : Node2D
{
	// It has to break before the screen after the last fight opens
	private const float BurnTime = 1.5f;
	private const float DriftTime = 2.8f;
	private const float FadeTime = 1.3f;

	// Seconds between two small explosions, which come faster and faster
	private const float FirstPause = 0.24f;
	private const float LastPause = 0.08f;
	private const float SmallestBlast = 24f;
	private const float BiggestBlast = 52f;
	private const float SmallVolume = -9f;

	private const float DriftSpeed = 34f;
	private const float SpinSpeed = 0.17f;

	// How much of its speed is left after a second
	private const float SpeedLeft = 0.45f;

	private static readonly Color BlastColor = new(2.2f, 1f, 0.3f);
	private static readonly Color PrimeTint = new(1f, 0.42f, 0.46f);

	private readonly List<ShaderMaterial> _materials = new();
	private readonly Node2D[] _halves = { new(), new() };
	private Vector2 _size;
	private Vector2 _velocity;
	private float _wreckRadius;
	private float _age;
	private float _blastIn;

	private bool IsBroken => _age >= BurnTime;

	// Before the enemy is gone
	public static DyingShip Create(Enemy enemy)
	{
		var ship = new DyingShip
		{
			Position = enemy.Position,
			Rotation = enemy.Rotation,
			Modulate = enemy.Modulate,

			// It was below the ships before, and stays there
			ZIndex = -1,
			_size = enemy.BodySize,
			_velocity = enemy.Velocity,
			_wreckRadius = Mathf.Max(enemy.WreckRadius, enemy.Size) * 1.15f
		};

		var shader = GD.Load<Shader>("res://ui/wreck.gdshader");
		Transform2D toShip = enemy.GlobalTransform.AffineInverse();
		float seed = GD.Randf();

		foreach (Node node in enemy.FindChildren("*", "Sprite2D", true, false))
		{
			// The script of a gun hides that it is a sprite, so only ask for its values.
			// Outlines are behind the picture, and what shines has a material.
			if (node is not Node2D picture ||
				!picture.IsVisibleInTree() ||
				picture.ShowBehindParent ||
				picture.Material is CanvasItemMaterial ||
				picture.Get("texture").As<Texture2D>() is not { } texture)
			{
				continue;
			}

			Transform2D place = toShip * picture.GlobalTransform;

			for (int half = 0; half < 2; half++)
			{
				var material = new ShaderMaterial { Shader = shader };

				material.SetShaderParameter("across", place.X);
				material.SetShaderParameter("along", place.Y);
				material.SetShaderParameter("middle", place.Origin);
				material.SetShaderParameter("side", half == 0 ? -1f : 1f);
				material.SetShaderParameter("seed", seed);
				ship._materials.Add(material);
				ship._halves[half].AddChild(new Sprite2D
				{
					Transform = place,
					Texture = texture,
					Offset = picture.Get("offset").AsVector2(),
					Centered = picture.Get("centered").AsBool(),
					FlipH = picture.Get("flip_h").AsBool(),
					FlipV = picture.Get("flip_v").AsBool(),
					Hframes = picture.Get("hframes").AsInt32(),
					Vframes = picture.Get("vframes").AsInt32(),
					Frame = picture.Get("frame").AsInt32(),
					RegionEnabled = picture.Get("region_enabled").AsBool(),
					RegionRect = picture.Get("region_rect").AsRect2(),
					SelfModulate = picture.SelfModulate,
					Material = material
				});
			}
		}

		if (enemy.IsPrime)
			ship.SetAll("tint", new Vector3(PrimeTint.R, PrimeTint.G, PrimeTint.B));

		foreach (Node2D half in ship._halves)
			ship.AddChild(half);

		return ship;
	}

	private void SetAll(string name, Variant value)
	{
		foreach (ShaderMaterial material in _materials)
			material.SetShaderParameter(name, value);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		bool wasBroken = IsBroken;

		_age += dt;
		_velocity *= Mathf.Pow(SpeedLeft, dt);
		Position += _velocity * dt;

		if (!IsBroken)
		{
			Burn(dt);
			return;
		}

		if (!wasBroken)
			Blast(Position, _wreckRadius, 0f);

		Drift(dt);

		if (_age >= BurnTime + DriftTime)
			QueueFree();
	}

	private void Burn(float delta)
	{
		float part = _age / BurnTime;

		// The line where it is going to break already glows
		SetAll("heat", part * part * 0.5f);
		SetAll("burnt", part * 0.4f);
		_blastIn -= delta;

		if (_blastIn > 0f)
			return;

		_blastIn = Mathf.Lerp(FirstPause, LastPause, part);

		var place = new Vector2(
			(float)GD.RandRange(-0.36, 0.36) * _size.X,
			(float)GD.RandRange(-0.44, 0.44) * _size.Y
		);

		Blast(ToGlobal(place), (float)GD.RandRange(SmallestBlast, BiggestBlast), SmallVolume);
	}

	private void Drift(float delta)
	{
		float since = _age - BurnTime;
		float slower = 1f - since / DriftTime * 0.6f;

		for (int i = 0; i < 2; i++)
		{
			float side = i == 0 ? -1f : 1f;

			_halves[i].Position += Vector2.Down * side * DriftSpeed * slower * delta;
			_halves[i].Rotation += side * SpinSpeed * slower * delta;
		}

		SetAll("heat", Mathf.Max(1f - since / 1.4f, 0f));
		SetAll("burnt", Mathf.Lerp(0.4f, 1f, Mathf.Min(since, 1f)));
		Modulate = Modulate with { A = Mathf.Min((DriftTime - since) / FadeTime, 1f) };
	}

	private void Blast(Vector2 place, float radius, float volume)
	{
		Explosion explosion = Explosion.Create(place, radius, BlastColor);

		explosion.Volume = volume;
		GetParent().AddChild(explosion);
	}
}
