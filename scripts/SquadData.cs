using System.Collections.Generic;
using System.Linq;
using Godot;

// Enemies that do a job together, such as a tank and the snipers behind it.
[GlobalClass]
public partial class SquadData : Resource
{
	[Export]
	public string SquadName { get; set; }

	// Only works side by side, so it never arrives from several directions
	[Export]
	public bool KeepsTogether { get; set; }

	// Has something rare and big. Only one of those comes in a fight, or two with
	// three players or more.
	[Export]
	public bool IsRare { get; set; }

	// No NG+ level lets it come earlier. For rare ones that belong to one sector.
	[Export]
	public bool NeverEarly { get; set; }

	[Export]
	public Godot.Collections.Array<SquadMember> Members { get; set; } = new();

	// What it always has on this map row
	public IEnumerable<SquadMember> GetCore(int row)
	{
		return Members.Where(member =>
			member.Count > 0 && GameData.GetEnemy(member.Enemy).FirstRow <= row);
	}

	public int GetCost(int row)
	{
		return GetCore(row).Sum(member => GameData.GetEnemy(member.Enemy).Cost * member.Count);
	}

	// Whether nothing in it has already stopped coming
	public bool StillComes(int row)
	{
		return Members.All(member => row <= GameData.GetEnemy(member.Enemy).LastRow);
	}

	// Whether everything that it needs already comes on this map row
	public bool IsUnlocked(int row)
	{
		return Members.All(member =>
			member.Count == 0 ||
			member.IsOptional ||
			GameData.GetEnemy(member.Enemy).FirstRow <= row);
	}
}
