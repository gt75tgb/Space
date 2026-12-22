using System.Collections.Generic;
using Godot;

public static class Nearby
{
	private const int MaxResults = 64;

	// Every body that a circle touches. Call it during a physics tick.
	public static List<Node2D> Find(Node2D from, Vector2 center, float radius, uint collisionMask)
	{
		var circle = new CircleShape2D { Radius = radius };
		return Find(from, circle, new Transform2D(0f, center), collisionMask);
	}

	// The same for any shape.
	public static List<Node2D> Find(
		Node2D from,
		Shape2D shape,
		Transform2D transform,
		uint collisionMask)
	{
		var query = new PhysicsShapeQueryParameters2D
		{
			Shape = shape,
			Transform = transform,
			CollisionMask = collisionMask
		};

		var bodies = new List<Node2D>();

		foreach (var result in from.GetWorld2D().DirectSpaceState.IntersectShape(query, MaxResults))
		{
			if (result["collider"].AsGodotObject() is not Node2D hit)
				continue;

			Node2D body = ShieldBubble.GetBody(hit);

			// A body made of several shapes is found once for each of them, and
			// once more for its shield
			if (!bodies.Contains(body))
				bodies.Add(body);
		}

		return bodies;
	}
}
