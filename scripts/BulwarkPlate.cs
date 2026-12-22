using Godot;

// The part of a bulwark that stops shots.
public partial class BulwarkPlate : AnimatableBody2D, IDamageable, ISlowable
{
	public Bulwark Bulwark;

	private Sprite2D _sprite;

	public void Setup(Texture2D texture, float size, float distance)
	{
		SyncToPhysics = false;
		CollisionMask = 0;
		Position = new Vector2(0f, distance);

		_sprite = new Sprite2D { Texture = texture, Scale = Vector2.One * size };
		AddChild(_sprite);
		AddChild(new CollisionShape2D
		{
			Name = "CollisionShape2D",
			Shape = new RectangleShape2D { Size = texture.GetSize() * size }
		});
	}

	public void SetRaised(bool isUp)
	{
		_sprite.Visible = isUp;
		CollisionLayer = isUp ? Layers.Enemies : 0;
	}

	public void TakeDamage(
		float damage,
		DamageKind kind = DamageKind.Normal,
		Attacker attacker = default,
		bool ignoresShields = false)
	{
		Bulwark.HitPlate(damage, kind, attacker);
	}

	public void Slow(double seconds)
	{
		Bulwark.Slow(seconds);
	}
}
