using System;

// A button in the popup about an item. One that isn't enabled says why in its
// text.
public readonly record struct PopupAction(
	string Text,
	Action Do,
	bool IsEnabled = true,
	Sound Sound = Sound.Click);
