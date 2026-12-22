// One line of the popup about an item: what it is, how much, and what that means.
// Faint is for what it could have, bright for what it has learned.
public readonly record struct ItemStat(
	string Name,
	string Value,
	string Text,
	bool IsFaint = false,
	bool IsBright = false);
