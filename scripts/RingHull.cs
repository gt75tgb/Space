using System.Linq;
using Godot;

// The eight sections of the Ring. Those without weapons are dark, and lost ones are burnt
// out. Every machine works it out from the parts that are there.
public partial class RingHull : Node2D
{
	private static readonly Color UnarmedColor = new(0.55f, 0.55f, 0.6f);

	[Export]
	public Texture2D Section;

	[Export]
	public Texture2D LostSection;

	[Export]
	public PackedScene Fire;

	private readonly Sprite2D[] _sections = new Sprite2D[RingEncounter.Sections];
	private readonly bool[] _wasArmed = new bool[RingEncounter.Sections];
	private readonly bool[] _isLost = new bool[RingEncounter.Sections];

	private Run _run;

	public void Setup(Run run)
	{
		_run = run;

		for (int i = 0; i < _sections.Length; i++)
		{
			float angle = RingEncounter.GetAngle(i);

			_sections[i] = new Sprite2D
			{
				Texture = Section,
				Position = Vector2.Up.Rotated(angle) * RingEncounter.SectionPlace,
				Rotation = angle,
				Modulate = UnarmedColor
			};
			AddChild(_sections[i]);
		}
	}

	public override void _Process(double delta)
	{
		for (int i = 0; i < _sections.Length; i++)
		{
			bool isArmed = _run.Enemies.Any(enemy => enemy is RingPart && enemy.Chain == i && enemy.IsAlive);

			if (isArmed && !_wasArmed[i])
			{
				_wasArmed[i] = true;
				_sections[i].Modulate = Colors.White;
			}

			if (_wasArmed[i] && !isArmed && !_isLost[i])
				ShowLost(i);
		}
	}

	private void ShowLost(int section)
	{
		_isLost[section] = true;
		_sections[section].Texture = LostSection;

		// At both edges of the hole
		foreach (float side in new[] { -0.24f, 0.24f })
		{
			var fire = Fire.Instantiate<Node2D>();

			fire.Position = Vector2.Up.Rotated(RingEncounter.GetAngle(section) + side) * RingEncounter.SectionPlace;
			AddChild(fire);
		}
	}
}
