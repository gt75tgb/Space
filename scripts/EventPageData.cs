using Godot;

// Another page of an event, that a choice leads to.
[GlobalClass]
public partial class EventPageData : Resource
{
	[Export(PropertyHint.MultilineText)]
	public string Description { get; set; } = "";

	[Export]
	public Godot.Collections.Array<EventChoiceData> Choices { get; set; } = new();
}
