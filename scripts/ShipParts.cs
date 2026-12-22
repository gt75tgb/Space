using System.Collections.Generic;
using System.Linq;
using Godot;

// Host only. The turrets and engines of a ship that are enemies of their own, see
// CruiserPart.
public class ShipParts
{
	private readonly List<CruiserPart> _parts = new();
	private readonly Enemy _body;
	private readonly Run _run;

	public ShipParts(Run run, Enemy body)
	{
		_run = run;
		_body = body;
	}

	// Place is seen from the middle of the ship, pointing up
	public CruiserPart Add(PackedScene scene, Vector2 place)
	{
		var part = (CruiserPart)_run.SpawnEnemy(scene, _body.ToGlobal(place), _body.Rotation);

		part.Body = _body;
		part.Place = place;
		_parts.Add(part);
		return part;
	}

	// They go down with the ship
	public void DestroyAll()
	{
		foreach (CruiserPart part in _parts.Where(part =>
			GodotObject.IsInstanceValid(part) && !part.IsQueuedForDeletion()))
		{
			_run.DestroyEnemy(part);
		}
	}
}
