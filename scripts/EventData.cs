using Godot;

[GlobalClass]
public partial class EventData : Resource
{
	[Export]
	public int EventId { get; set; }

	[Export]
	public string EventName { get; set; }

	[Export(PropertyHint.MultilineText)]
	public string Description { get; set; }

	// Shown next to the text
	[Export]
	public Texture2D Picture { get; set; }

	// The ones after the first page, which is made of the values here
	[Export]
	public Godot.Collections.Array<EventPageData> Pages { get; set; } = new();

	// Counted from 0
	public string GetDescription(int page) => page == 0 ? Description : Pages[page - 1].Description;

	public Godot.Collections.Array<EventChoiceData> GetChoices(int page)
	{
		return page == 0 ? Choices : Pages[page - 1].Choices;
	}

	[Export]
	public Godot.Collections.Array<EventChoiceData> Choices { get; set; } = new();
}
