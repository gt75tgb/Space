using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Host only. Finds the places where the enemies of a wave appear, depending on
// where the ships are at that moment. Call it during a physics tick.
public class ArrivalPlanner
{
	// How far outside of the arena enemies from a side appear
	private const float EdgeDistance = 70f;

	// Everybody would be bored before they get there from further away
	private const float MaxEdgeDistance = 2400f;

	// How far away enemies appear that jump in for an ambush
	private const float JumpDistance = 750f;

	// How far those that are there from the start are from all ships, how far when
	// they are all around the party, and both for fights that are over quickly
	private const float StartRoom = 1050f;
	private const float AroundDistance = 1500f;
	private const float CloseStartRoom = 700f;
	private const float CloseAroundDistance = 1000f;

	// Everybody else who comes from an edge stays this far away, if there is one
	private const float FarRoom = 1100f;

	// And how close to a ship they can be at the least
	private const float ShipRoom = 600f;
	private const float AmbushRoom = 450f;

	// An ambush closer than this would pop up in front of somebody, so it needs
	// a warning
	private const float SightDistance = 1000f;

	// How far away the rocks of an ambush can be, and the space behind them
	private const float MaxRockDistance = 1700f;
	private const float RockGap = 50f;
	private const int RocksForAmbush = 3;

	// Space between the enemies of a squad, and between its two rows
	private const float MemberGap = 70f;
	private const float RowDistance = 260f;

	// Looks for free places in rings around the wanted one
	private const int Rings = 9;
	private const float RingStep = 110f;
	private const int PlacesPerRing = 8;
	private const float FreeSpace = 25f;

	private const int Attempts = 12;

	// How many rooms of a built arena those that come later can pick from
	private const int ClosestRooms = 2;

	private readonly Run _run;
	private readonly CombatEncounter _encounter;
	private readonly Random _random;

	private int _lastEdge = -1;

	// Who is already there when the fight starts. The physics don't know them yet.
	private readonly List<Arrival> _there = new();
	private bool _isStart;

	public ArrivalPlanner(Run run, CombatEncounter encounter)
	{
		_run = run;
		_encounter = encounter;
		_random = run.CreateRandom(SeedUse.Arrivals);
	}

	// Enough of them that enemies can hide behind some
	public bool HasRocks => FindRocks().Count >= RocksForAmbush;

	// Is start is for what is already there when the fight starts. It is far away,
	// inside of the arena, and nobody jumps in.
	public List<Arrival> Place(PlannedWave wave, bool isStart)
	{
		_isStart = isStart;

		var arrivals = new List<Arrival>();
		List<PlannedMember> units = wave.Members
			.Where(member => member.MinPlayers <= _run.PlayerCount)
			.SelectMany(member => Enumerable.Repeat(member, member.Count))
			.ToList();

		if (_encounter.Built is { Rooms.Count: > 0 })
			PlaceInside(wave, units, arrivals);
		else if (isStart && wave.Squad != null && _encounter.PickSquadPlace(wave) is { } place)
			PlaceSquad(units, place, arrivals, false);
		else switch (wave.Kind)
		{
			case ArrivalKind.AtPlace:
				PlaceInRow(wave, units, arrivals);
				break;

			case ArrivalKind.TwoSides:
				PlaceOnTwoSides(units, arrivals);
				break;

			case ArrivalKind.Around:
				PlaceAround(units, arrivals);
				break;

			case ArrivalKind.Jump:
				PlaceClose(units, arrivals);
				break;

			case ArrivalKind.Ambush:
				PlaceBehindRocks(wave, units, arrivals);
				break;

			case ArrivalKind.Hangar:
				PlaceInHangar(units, arrivals);
				break;

			default:
				PlaceSquad(units, PickEdge(), arrivals, false);
				break;
		}

		if (isStart)
			_there.AddRange(arrivals);

		_isStart = false;
		return arrivals;
	}

	private float StartDistance => _encounter.Data.ArrivesClose ? CloseStartRoom : StartRoom;

	// =========================
	// BUILT ARENAS
	// =========================

	// Walls are everywhere, so nobody comes from an edge or hides behind a rock. The
	// first ones wait in rooms, and the others jump into rooms far from the party.
	private void PlaceInside(PlannedWave wave, List<PlannedMember> units, List<Arrival> arrivals)
	{
		switch (wave.Kind)
		{
			case ArrivalKind.AtPlace:
				PlaceInRow(wave, units, arrivals);
				return;

			case ArrivalKind.Hangar:
				PlaceInHangar(units, arrivals);
				return;

			case ArrivalKind.Jump when !_isStart:
				PlaceClose(units, arrivals);
				return;
		}

		if (_isStart)
		{
			PlaceSquad(units, PickRoom(), arrivals, false);
			return;
		}

		if (wave.Kind == ArrivalKind.TwoSides)
		{
			PlaceSquad(units.Where((_, i) => i % 2 == 0).ToList(), PickEdge(), arrivals, true);
			PlaceSquad(units.Where((_, i) => i % 2 == 1).ToList(), PickEdge(), arrivals, true);
			return;
		}

		PlaceSquad(units, PickEdge(), arrivals, true);
	}

	// How often every room has been given a squad
	private readonly Dictionary<int, int> _roomUse = new();

	// One far from the party that has the fewest so far, facing the party
	private (Vector2 Position, float Rotation) PickRoom()
	{
		IReadOnlyList<Vector2> rooms = _encounter.Built.Rooms;
		Vector2 center = PartyCenter;
		int[] far = Enumerable.Range(0, rooms.Count)
			.Where(i => rooms[i].DistanceTo(GetClosestShip(rooms[i])) > StartDistance)
			.ToArray();

		if (far.Length == 0)
			far = Enumerable.Range(0, rooms.Count).ToArray();

		int fewest = far.Min(i => _roomUse.GetValueOrDefault(i));
		int[] options = far.Where(i => _roomUse.GetValueOrDefault(i) == fewest).ToArray();
		int room = options[_random.Next(options.Length)];

		_roomUse[room] = fewest + 1;
		return (rooms[room], GetRotation(rooms[room], center));
	}

	// For one that there was no room for. Nobody appears out of nowhere in the middle
	// of the arena, so it comes from an edge.
	public Arrival SendLater(Arrival arrival)
	{
		if (arrival.Jumps || _encounter.Data.FromHangar)
			return arrival;

		var (position, rotation) = PickEdge();
		Vector2 side = Vector2.Right.Rotated(rotation) * (_random.NextSingle() - 0.5f) * 500f;

		return arrival with { Position = position + side, Rotation = rotation };
	}

	// For one that had to wait for its turn, because the ships have moved
	public Arrival Update(Arrival arrival)
	{
		if (!arrival.Jumps)
			return arrival;

		return arrival with
		{
			Position = FindPlace(
				arrival.Position,
				GetSize(arrival.Enemy),
				ShipRoom,
				new List<Arrival>()
			)
		};
	}

	private static float GetSize(PackedScene enemy) => GameData.GetEnemy(enemy).Size;

	private static float GetRotation(Vector2 from, Vector2 to)
	{
		// Drawn pointing up
		return from.AngleToPoint(to) + Mathf.Pi / 2f;
	}

	public Vector2 PartyCenter => _run.Ships.Count == 0
		? Vector2.Zero
		: _run.Ships.Aggregate(Vector2.Zero, (sum, ship) => sum + ship.Position) / _run.Ships.Count;

	private Vector2 GetClosestShip(Vector2 place)
	{
		return _run.Ships
			.Select(ship => ship.Position)
			.DefaultIfEmpty(Vector2.Zero)
			.MinBy(position => position.DistanceSquaredTo(place));
	}

	// =========================
	// PLACES FOR TWISTS
	// =========================

	// How far from the way of a ship something has to be that opens next to it
	private const float AheadAngle = 0.75f;
	private const float MovingSpeed = 12f;

	// Free space around a ship for something of this size. Not in front of it,
	// because collisions go right to the hull. Null when there is none.
	public Vector2? FindCloseTo(Ship ship, float size, float room)
	{
		float start = _random.NextSingle() * Mathf.Tau;

		for (int ring = 0; ring < 4; ring++)
		{
			float distance = (ship.Radius + size + room) * (1f + ring * 0.2f);

			for (int i = 0; i < 16; i++)
			{
				float angle = start + i * Mathf.Tau / 16f;
				Vector2 place = ship.Position + Vector2.FromAngle(angle) * distance;
				bool isAhead =
					ship.LinearVelocity.Length() > MovingSpeed &&
					Mathf.Abs(Mathf.AngleDifference(ship.LinearVelocity.Angle(), angle)) < AheadAngle;

				if (!isAhead && IsFree(place, size, ship.Radius + size + room * 0.8f, new List<Arrival>()))
					return place;
			}
		}

		return null;
	}

	public bool IsFreeFor(Vector2 place, float size)
	{
		return IsFree(place, size, size + 120f, new List<Arrival>());
	}

	// Anywhere this far from the middle of the party, and where it is allowed
	public Vector2? FindSpot(float size, float closest, float furthest, Func<Vector2, bool> isAllowed = null)
	{
		Vector2 center = PartyCenter;

		for (int i = 0; i < 40; i++)
		{
			Vector2 place = center +
				Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) *
				Mathf.Lerp(closest, furthest, _random.NextSingle());

			if (isAllowed?.Invoke(place) != false && IsFree(place, size, size + 260f, new List<Arrival>()))
				return place;
		}

		return null;
	}

	// Always finds something
	public Vector2 FindFree(Vector2 wanted, float size)
	{
		return FindPlace(wanted, size, size + 260f, new List<Arrival>());
	}

	// Far from the party, behind a rock if there is one
	public Vector2 FindRefuge()
	{
		Vector2 center = PartyCenter;
		Node2D rock = FindRocks()
			.Where(other => other.GlobalPosition.DistanceTo(center) is > 750f and < 1800f)
			.MaxBy(GameData.GetBodySize);

		if (rock != null)
		{
			Vector2 way = (rock.GlobalPosition - center).Normalized();
			return FindPlace(
				rock.GlobalPosition + way * (GameData.GetBodySize(rock) + 190f),
				90f,
				ShipRoom,
				new List<Arrival>()
			);
		}

		Vector2 half = _encounter.ArenaSize / 2f - Vector2.One * 400f;

		return new[]
		{
			new Vector2(half.X, half.Y), new Vector2(-half.X, half.Y),
			new Vector2(half.X, -half.Y), new Vector2(-half.X, -half.Y)
		}.MinBy(corner => Mathf.Abs(corner.DistanceTo(center) - 1400f));
	}

	// =========================
	// THE WAYS TO ARRIVE
	// =========================

	private void PlaceInHangar(List<PlannedMember> units, List<Arrival> arrivals)
	{
		foreach (PlannedMember unit in units)
		{
			arrivals.Add(new Arrival(
				unit.Enemy,
				unit.Variant,
				unit.Trick,
				false,
				false,
				_encounter.PickHangarPlace(),
				Mathf.Pi,
				false
			)
			{
				FlownBy = unit.FlownBy
			});
		}
	}

	private void PlaceInRow(
		PlannedWave wave,
		List<PlannedMember> units,
		List<Arrival> arrivals)
	{
		// All of the fight together, or guards would be on the other side than their leader
		_isTurned ??= _run.IsArena && _encounter.Data.Type != NodeType.Boss && IsBetterTurned(wave.Position);

		Vector2 middle = _isTurned.Value ? -wave.Position : wave.Position;
		float rotation = Mathf.DegToRad(wave.FacingDegrees) + (_isTurned.Value ? Mathf.Pi : 0f);
		Vector2 side = Vector2.Right.Rotated(rotation) * wave.Spacing;

		for (int i = 0; i < units.Count; i++)
		{
			arrivals.Add(new Arrival(
				units[i].Enemy,
				units[i].Variant,
				units[i].Trick,
				wave.IsLeader,
				wave.IsFixed,
				middle + side * (i - (units.Count - 1) / 2f),
				rotation,
				false,
				wave.Chain,
				wave.Toughness
			)
			{
				FlownBy = units[i].FlownBy
			});
		}
	}

	// In an arena the ships stay where the last wave has ended, and that can be right where
	// somebody big always appears. Then that happens on the other side.
	private bool? _isTurned;

	private bool IsBetterTurned(Vector2 place)
	{
		float room = place.DistanceTo(GetClosestShip(place));
		return room < StartRoom && (-place).DistanceTo(GetClosestShip(-place)) > room;
	}

	private void PlaceOnTwoSides(List<PlannedMember> units, List<Arrival> arrivals)
	{
		var (position, rotation) = PickEdge();

		PlaceSquad(
			units.Where((_, i) => i % 2 == 0).ToList(),
			(position, rotation),
			arrivals,
			false
		);
		PlaceSquad(
			units.Where((_, i) => i % 2 == 1).ToList(),
			_encounter.MayArriveAt(-position) ? (-position, rotation + Mathf.Pi) : PickEdge(),
			arrivals,
			false
		);
	}

	private void PlaceAround(List<PlannedMember> units, List<Arrival> arrivals)
	{
		Vector2 center = PartyCenter;
		float start = _random.NextSingle() * Mathf.Tau;

		for (int i = 0; i < units.Count; i++)
		{
			Vector2 wanted = center +
				Vector2.FromAngle(start + i * Mathf.Tau / units.Count) *
				(_encounter.Data.ArrivesClose ? CloseAroundDistance : AroundDistance);

			AddJump(units[i], wanted, center, arrivals);
		}
	}

	private void PlaceClose(List<PlannedMember> units, List<Arrival> arrivals)
	{
		Ship[] ships = _run.Ships.ToArray();
		Vector2 ship = ships.Length > 0
			? ships[_random.Next(ships.Length)].Position
			: Vector2.Zero;
		Vector2 place = ship;

		for (int i = 0; i < Attempts; i++)
		{
			place = ship + Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) * JumpDistance;

			if (IsFree(place, 120f, ShipRoom, arrivals))
				break;
		}

		PlaceSquad(units, (place, GetRotation(place, ship)), arrivals, true);
	}

	private void PlaceBehindRocks(
		PlannedWave wave,
		List<PlannedMember> units,
		List<Arrival> arrivals)
	{
		float shipRoom = _isStart ? StartDistance : AmbushRoom;
		Node2D[] rocks = FindRocks()
			.Where(rock =>
				!_isStart ||
				rock.GlobalPosition.DistanceTo(GetClosestShip(rock.GlobalPosition)) > shipRoom * 0.8f)
			.ToArray();

		if (rocks.Length == 0)
		{
			if (_isStart)
			{
				PlaceSquad(units, PickEdge(), arrivals, false);
				return;
			}

			PlaceClose(units, arrivals);
			return;
		}

		_random.Shuffle(rocks);

		for (int i = 0; i < units.Count; i++)
		{
			Node2D rock = rocks[wave.Squad.KeepsTogether ? 0 : i % rocks.Length];
			Vector2 ship = GetClosestShip(rock.GlobalPosition);
			float size = GetSize(units[i].Enemy);

			// On the other side of it, seen from the closest ship
			Vector2 wanted = rock.GlobalPosition +
				(rock.GlobalPosition - ship).Normalized() *
				(GameData.GetBodySize(rock) + size + RockGap);
			Vector2 place = FindPlace(wanted, size, shipRoom, arrivals);
			bool isInSight = place.DistanceTo(GetClosestShip(place)) < SightDistance;

			arrivals.Add(new Arrival(
				units[i].Enemy,
				units[i].Variant,
				units[i].Trick,
				false,
				false,
				place,
				GetRotation(place, ship),
				isInSight && !_isStart
			)
			{
				FlownBy = units[i].FlownBy
			});
		}
	}

	// =========================
	// HELPERS
	// =========================

	// Those that aren't right next to a ship or too far away
	private List<Node2D> FindRocks()
	{
		return Nearby.Find(_encounter, PartyCenter, MaxRockDistance, Layers.Obstacles)
			.Where(rock =>
				rock.GlobalPosition.DistanceTo(GetClosestShip(rock.GlobalPosition)) >
				AmbushRoom / 2f)
			.ToList();
	}

	// Another one than the last time, and not where a ship is
	private (Vector2 Position, float Rotation) PickEdge()
	{
		if (_encounter.Built is { Rooms.Count: > 0 } built)
			return PickEntrance(built.Rooms);

		Vector2 size = _encounter.ArenaSize;
		Vector2 half = size / 2f;
		var edges = CreateEdges();
		int[] good = GetGood();

		// Somewhere else along the edges when none of these is any good
		for (int i = 0; i < Attempts && good.Length == 0; i++)
		{
			edges = CreateEdges();
			good = GetGood();
		}

		_lastEdge = good.Length > 0
			? good[_random.Next(good.Length)]
			: Enumerable.Range(0, edges.Length)
				.Where(edge => edge != _lastEdge)
				.OrderByDescending(edge => _encounter.MayArriveAt(edges[edge].Position))
				.ThenByDescending(GetRoom)
				.First();
		return edges[_lastEdge];

		(Vector2 Position, float Rotation)[] CreateEdges()
		{
			float along = (_random.NextSingle() - 0.5f) * 0.7f;

			return new[]
			{
				(new Vector2(along * size.X, -half.Y - EdgeDistance), Mathf.Pi),
				(new Vector2(half.X + EdgeDistance, along * size.Y), -Mathf.Pi / 2f),
				(new Vector2(along * size.X, half.Y + EdgeDistance), 0f),
				(new Vector2(-half.X - EdgeDistance, along * size.Y), Mathf.Pi / 2f)
			};
		}

		int[] GetGood()
		{
			return Enumerable.Range(0, edges.Length)
				.Where(edge =>
					edge != _lastEdge &&
					_encounter.MayArriveAt(edges[edge].Position) &&
					GetRoom(edge) is > FarRoom and < MaxEdgeDistance)
				.ToArray();
		}

		float GetRoom(int edge)
		{
			return edges[edge].Position.DistanceTo(GetClosestShip(edges[edge].Position));
		}
	}

	// One of the closest rooms where no ship is, but not the last one. From the other end of
	// a long arena nobody would get to the party in time.
	private (Vector2 Position, float Rotation) PickEntrance(IReadOnlyList<Vector2> entrances)
	{
		float GetRoom(int entrance)
		{
			return entrances[entrance].DistanceTo(GetClosestShip(entrances[entrance]));
		}

		int[] others = Enumerable.Range(0, entrances.Count)
			.Where(entrance => entrance != _lastEdge || entrances.Count == 1)
			.ToArray();
		int[] good = others
			.Where(entrance => GetRoom(entrance) > FarRoom)
			.OrderBy(GetRoom)
			.Take(ClosestRooms)
			.ToArray();

		_lastEdge = good.Length > 0 ? good[_random.Next(good.Length)] : others.MaxBy(GetRoom);

		Vector2 place = entrances[_lastEdge];
		return (place, GetRotation(place, PartyCenter));
	}

	// Side by side, with the second row behind the first one
	private void PlaceSquad(
		List<PlannedMember> units,
		(Vector2 Position, float Rotation) anchor,
		List<Arrival> arrivals,
		bool jumps)
	{
		Vector2 ahead = Vector2.Up.Rotated(anchor.Rotation);
		Vector2 side = Vector2.Right.Rotated(anchor.Rotation);
		bool hasFront = units.Exists(unit => !unit.IsBehind);

		foreach (var row in units.GroupBy(unit => unit.IsBehind && hasFront))
		{
			float x = -row.Sum(unit => GetSize(unit.Enemy) * 2f + MemberGap) / 2f;

			foreach (PlannedMember unit in row)
			{
				float room = GetSize(unit.Enemy) * 2f + MemberGap;
				Vector2 place = anchor.Position +
					side * (x + room / 2f) -
					ahead * (row.Key ? RowDistance : 0f);

				x += room;

				if (jumps)
				{
					AddJump(unit, place, place + ahead, arrivals);
					continue;
				}

				if (_isStart)
					place = FindPlace(place, GetSize(unit.Enemy), StartDistance, arrivals);

				arrivals.Add(new Arrival(
					unit.Enemy,
					unit.Variant,
					unit.Trick,
					false,
					false,
					place,
					anchor.Rotation,
					false
				)
				{
					FlownBy = unit.FlownBy
				});
			}
		}
	}

	private void AddJump(
		PlannedMember unit,
		Vector2 wanted,
		Vector2 lookAt,
		List<Arrival> arrivals)
	{
		arrivals.Add(new Arrival(
			unit.Enemy,
			unit.Variant,
			unit.Trick,
			false,
			false,
			FindPlace(wanted, GetSize(unit.Enemy), _isStart ? StartDistance : ShipRoom, arrivals),
			GetRotation(wanted, lookAt),
			!_isStart
		)
		{
			FlownBy = unit.FlownBy
		});
	}

	// The closest free one, or the wanted one when everything is taken
	private Vector2 FindPlace(
		Vector2 wanted,
		float size,
		float shipRoom,
		List<Arrival> others)
	{
		Vector2 half = _encounter.ArenaSize / 2f - Vector2.One * (size + FreeSpace);

		wanted = wanted.Clamp(-half, half);

		for (int ring = 0; ring < Rings; ring++)
		{
			for (int i = 0; i < (ring == 0 ? 1 : PlacesPerRing); i++)
			{
				Vector2 place = wanted +
					Vector2.FromAngle(i * Mathf.Tau / PlacesPerRing) * ring * RingStep;

				if (IsFree(place, size, shipRoom, others))
					return place;
			}
		}

		return wanted;
	}

	private bool IsFree(Vector2 place, float size, float shipRoom, List<Arrival> others)
	{
		const uint solid = Layers.Enemies | Layers.Obstacles | Layers.Walls;

		Vector2 toEdge = _encounter.ArenaSize / 2f - place.Abs();

		return toEdge.X > size &&
			toEdge.Y > size &&
			place.DistanceTo(GetClosestShip(place)) >= shipRoom &&
			others.Concat(_isStart ? _there : Enumerable.Empty<Arrival>()).All(other =>
				other.Position.DistanceTo(place) > size + GetSize(other.Enemy) + FreeSpace) &&
			Nearby.Find(_encounter, place, size + FreeSpace, solid)
				.All(body => body.IsInGroup(CombatEncounter.EdgeGroup));
	}
}
