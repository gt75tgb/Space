using System;
using Godot;

// A button that does something else when a finger stays on it for long, like a right click
// with a mouse. TouchTips counts the time, because its text is there until then.
public partial class HoldButton : Button
{
	public const double HoldTime = 1.5;

	public Action Held { get; init; }
}
