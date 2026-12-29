using System.Collections.Generic;
using System.Linq;
using Godot;

// Everything on the screen that can be clicked right now, for the cursor of a controller.
// Works it out from the nodes like Godot does for the mouse, so that no screen has to list
// its buttons, and what is behind a popup never counts.
public class PadTargets
{
	// What a button sideways costs more than one straight ahead
	private const float SideCost = 2.2f;
	private const float MiddleCost = 0.25f;

	// Disabled ones are only there to be read
	private const float DisabledCost = 1.6f;

	// One further to the side than this, for its distance, only counts when there is no other
	private const float Widest = 2f;

	// Whole screens are at least as big as the size that everything is made for
	private static readonly Vector2 ScreenSize = new(1150f, 646f);

	// Where on a button it is tried, from its middle on. Another button can lie on it.
	private static readonly Vector2[] Points =
	{
		new(0.5f, 0.5f), new(0.25f, 0.5f), new(0.75f, 0.5f), new(0.5f, 0.25f), new(0.5f, 0.75f),
		new(0.1f, 0.15f), new(0.9f, 0.15f), new(0.1f, 0.85f), new(0.9f, 0.85f)
	};

	public sealed record Target(Control Control, Rect2 Area, Vector2 Place, bool IsEnabled);

	private readonly record struct Part(Control Control, Rect2 Area, Rect2 Seen, Control.MouseFilterEnum Filter, int Layer);

	private readonly Rect2 _whole;

	// From the one at the bottom to the one at the top
	private List<Part> _parts = new();

	public List<Target> All { get; } = new();

	// The page or popup in front of everything else, 0 without one
	public ulong Front { get; private set; }

	// The open list of an OptionButton, null without one. Its lines are no nodes.
	public PopupMenu OpenList { get; private set; }

	public PadTargets(Viewport root)
	{
		_whole = root.GetVisibleRect();
		Collect(root, 0, _whole);

		// Stable, so that those of the same layer stay in the order of the tree
		_parts = _parts.OrderBy(part => part.Layer).ToList();

		Part? front = null;

		foreach (Part part in _parts)
		{
			if (part.Filter == Control.MouseFilterEnum.Stop && part.Area.Size.X >= ScreenSize.X && part.Area.Size.Y >= ScreenSize.Y)
				front = part;
		}

		Front = front?.Control.GetInstanceId() ?? 0;

		foreach (Part part in _parts)
		{
			if (IsClickable(part.Control, out bool isEnabled) && FindPlace(part) is { } place)
				All.Add(new Target(part.Control, part.Area, place, isEnabled));
		}
	}

	private void Collect(Node node, int layer, Rect2 room)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child.IsQueuedForDeletion())
				continue;

			int own = layer;
			Rect2 inside = room;

			switch (child)
			{
				case Viewport:
				case CanvasLayer { Visible: false }:
				case CanvasItem { Visible: false }:
					continue;
				case CanvasLayer canvas:
					own = canvas.Layer;

					// A popup isn't cut off by the page that has opened it
					inside = _whole;
					break;
				case Control control:
					var area = control.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, control.Size);

					if (control is OptionButton options && options.GetPopup().Visible)
						OpenList = options.GetPopup();

					if (control.MouseFilter != Control.MouseFilterEnum.Ignore && area.Intersects(room))
						_parts.Add(new Part(control, area, area.Intersection(room), control.MouseFilter, own));

					if (control.ClipContents)
						inside = area.Intersection(room);

					break;
			}

			Collect(child, own, inside);
		}
	}

	private static bool IsClickable(Control control, out bool isEnabled)
	{
		isEnabled = control switch
		{
			BaseButton button => !button.Disabled,
			LineEdit line => line.Editable,
			Slider slider => slider.Editable,
			_ => false
		};

		return isEnabled || (control is BaseButton && control.TooltipText != "");
	}

	// Somewhere on it where nothing else is in front of it
	private Vector2? FindPlace(Part part)
	{
		// The middle of a slider would change it with a click
		if (part.Control is Slider slider)
		{
			var handle = part.Area.Position + part.Area.Size * new Vector2((float)slider.Ratio, 0.5f);
			return IsInFront(part, handle.Clamp(part.Area.Position + Vector2.One, part.Area.End - Vector2.One)) ? handle : null;
		}

		// Nobody sees the cursor there, and tooltips begin below it and not in front of the text
		if (Seats.IsSplit)
		{
			var low = new Vector2(part.Seen.GetCenter().X, part.Seen.End.Y - 2f);

			if (IsInFront(part, low))
				return low;
		}

		foreach (Vector2 point in Points)
		{
			Vector2 place = part.Seen.Position + part.Seen.Size * point;

			if (IsInFront(part, place))
				return place;
		}

		return null;
	}

	private bool IsInFront(Part part, Vector2 place)
	{
		for (int i = _parts.Count - 1; i >= 0; i--)
		{
			Part other = _parts[i];

			if (!other.Seen.HasPoint(place))
				continue;

			if (other.Control == part.Control)
				return true;

			// What lies on it may let clicks through to it
			for (Node node = other.Control; node != part.Control; node = node.GetParent())
			{
				if (node is null or Control { MouseFilter: Control.MouseFilterEnum.Stop })
					return false;
			}

			return true;
		}

		return false;
	}

	public Target FindAt(Vector2 place)
	{
		return All.LastOrDefault(target => target.Area.HasPoint(place) && IsInFront(new Part(target.Control, target.Area, target.Area, default, 0), place));
	}

	// Where the cursor starts on a page: on the button that goes on
	public Target FindFirst()
	{
		var enabled = All.Where(target => target.IsEnabled).ToList();

		return enabled.LastOrDefault(target => target.Control.IsInGroup(PadCursor.FirstGroup)) ??
			// Pressing the same button once more must not leave a shop or a choice there
			(Seats.IsSplit ? enabled.Find(target => target.Control is ItemCard or PackageCard or AugmentCard) : null) ??
			enabled.Where(target => target.Control.ThemeTypeVariation == "MainButton").MaxBy(target => target.Place.Y) ??
			enabled.FirstOrDefault();
	}

	// For when the one that was there is gone
	public Target FindNearest(Vector2 place)
	{
		return All.MinBy(target =>
			(target.Area.HasPoint(place) ? 0f : target.Area.GetCenter().DistanceTo(place) + 1f) * (target.IsEnabled ? 1f : DisabledCost) +
			target.Place.DistanceTo(place) * 0.01f);
	}

	public Target FindNext(Target from, Vector2 place, Vector2I way)
	{
		return Find(from, place, way, Widest) ?? Find(from, place, way, float.MaxValue, Seats.IsSplit);
	}

	// Without a cursor to see, a jump far to the side is only good for something to press
	private Target Find(Target from, Vector2 place, Vector2I way, float widest, bool onlyEnabled = false)
	{
		Rect2 start = from?.Area ?? new Rect2(place, Vector2.Zero);
		Vector2 middle = start.GetCenter();
		bool isSideways = way.X != 0;
		Target best = null;
		float lowest = float.MaxValue;

		foreach (Target target in All)
		{
			if (target.Control == from?.Control || (onlyEnabled && !target.IsEnabled))
				continue;

			Vector2 step = target.Area.GetCenter() - middle;
			float ahead = step.Dot(way);

			if (ahead < 4f)
				continue;

			// From edge to edge, because buttons have very different sizes
			float gap = Mathf.Max(ahead - GetHalf(start, isSideways) - GetHalf(target.Area, isSideways), 0f);
			float offset = Mathf.Abs(isSideways ? step.Y : step.X);
			float side = Mathf.Max(offset - GetHalf(start, !isSideways) - GetHalf(target.Area, !isSideways), 0f);

			if (side > ahead * widest)
				continue;

			float cost = (gap + side * SideCost + offset * MiddleCost + 1f) * (target.IsEnabled ? 1f : DisabledCost);

			if (cost >= lowest)
				continue;

			lowest = cost;
			best = target;
		}

		return best;
	}

	private static float GetHalf(Rect2 area, bool isWidth) => (isWidth ? area.Size.X : area.Size.Y) / 2f;

	// For tests: enabled ones on the page in front that nothing can click, not even a mouse
	public IEnumerable<Control> FindCovered()
	{
		return _parts
			.SkipWhile(part => Front != 0 && part.Control.GetInstanceId() != Front)
			.Where(part => IsClickable(part.Control, out bool isEnabled) && isEnabled && All.All(target => target.Control != part.Control))
			.Select(part => part.Control);
	}

	// For tests: what can't be reached from the first one, no matter how often it jumps
	public List<Target> FindLost()
	{
		var lost = new List<Target>(All);

		if (FindFirst() is not { } first)
			return lost;

		var open = new Queue<Target>();

		open.Enqueue(first);
		lost.Remove(first);

		while (open.TryDequeue(out Target target))
		{
			foreach (Vector2I way in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
			{
				// On a slider these change it
				if (target.Control is Slider && way.X != 0)
					continue;

				if (FindNext(target, target.Place, way) is { } next && lost.Remove(next))
					open.Enqueue(next);
			}
		}

		return lost;
	}
}
