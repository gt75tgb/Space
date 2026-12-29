using System.Collections.Generic;
using Godot;

// A very thin and faint line from the big weapons of the own ship to the first
// thing in their way. It shows where a weapon points right now, not where the
// mouse is. Lightning also has a circle that shows how far it goes.
public partial class AimLines : Node2D
{
	private static readonly Color LineColor = new(0.75f, 0.9f, 1f, 0.2f);

	// While the weapon can't fire
	private const float RestingPart = 0.45f;
	private const float DotRadius = 2.2f;
	private const int CircleParts = 128;

	private readonly record struct Line(Vector2 From, Vector2 To, bool Hits, bool IsReady);
	private readonly record struct Circle(Vector2 Center, float Radius, bool IsReady);

	private readonly FightView _view;
	private readonly List<Line> _lines = new();
	private readonly List<Circle> _circles = new();

	public AimLines(FightView view)
	{
		_view = view;
		ZIndex = 1;
	}

	// Godot creates one of these without arguments when it loads the script
	public AimLines()
	{
	}

	// The physics has to be asked during its own tick
	public override void _PhysicsProcess(double delta)
	{
		_lines.Clear();
		_circles.Clear();

		if (_view?.Run.Encounter != null && Settings.ShowsAimLine && _view.OwnShip is { } ship)
		{
			for (int i = 0; i < ship.Mounts.Count; i++)
			{
				GunMountScript mount = ship.Mounts[i];

				if (mount.Weapon is not { IsAutomatic: false } || mount.Gun is GrowingBeamGun { IsFiring: true })
					continue;

				// The one that is chosen, or all that can fire at the mouse
				if (ship.Data.FiresTogether
					? mount.CanPointAt(_view.Controls.GetAim(this))
					: _view.IsChosen(i))
				{
					if (mount.Gun.HasAimLine)
						_lines.Add(Cast(mount));

					if (mount.Gun.HasRangeCircle)
						_circles.Add(Reach(mount));
				}
			}
		}

		QueueRedraw();
	}

	private static bool IsReady(Gun gun) => gun.HasAmmo && gun.CooldownLeft <= 0.0;

	private static Color GetColor(bool isReady)
	{
		return isReady ? LineColor : new Color(LineColor, LineColor.A * RestingPart);
	}

	private static Circle Reach(GunMountScript mount)
	{
		Gun gun = mount.Gun;
		float range = GameData.GetWeaponStats(mount.Weapon, gun.Upgrades).Range;

		// An aimed bolt starts at the barrel, which turns around the mount
		if (gun.HasAimLine)
		{
			float barrel = mount.GlobalPosition.DistanceTo(gun.MuzzlePosition);
			return new Circle(mount.GlobalPosition, range + barrel, IsReady(gun));
		}

		return new Circle(gun.MuzzlePosition, range, IsReady(gun));
	}

	private Line Cast(GunMountScript mount)
	{
		Gun gun = mount.Gun;
		Vector2 from = gun.MuzzlePosition;
		Vector2 way = Vector2.Right.Rotated(gun.FireRotation);
		float range = GameData.GetWeaponStats(mount.Weapon, gun.Upgrades).Range;
		bool isReady = IsReady(gun);

		// Shells fly over everything and land where the mouse is
		if (gun.LandsAtMouse)
		{
			float distance = Mathf.Min(from.DistanceTo(_view.Controls.GetAim(this)), range);
			return new Line(from, from + way * distance, true, isReady);
		}

		var ray = PhysicsRayQueryParameters2D.Create(from, from + way * range, gun.AimMask);

		// Shots of a ship that is inside of a shield or a rock start there too
		ray.HitFromInside = false;

		var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);

		return hit.Count > 0
			? new Line(from, hit["position"].AsVector2(), true, isReady)
			: new Line(from, from + way * range, false, isReady);
	}

	public override void _Draw()
	{
		// Below 0 it is always one pixel wide, like the lines
		foreach (Circle circle in _circles)
			DrawArc(circle.Center, circle.Radius, 0f, Mathf.Tau, CircleParts, GetColor(circle.IsReady), -1f);

		foreach (Line line in _lines)
		{
			Color color = GetColor(line.IsReady);

			// Below 0 it is always one pixel wide, no matter how far away
			DrawLine(line.From, line.To, color, -1f);

			if (line.Hits)
				DrawCircle(line.To, DotRadius, new Color(color, color.A * 2.2f));
		}
	}
}
