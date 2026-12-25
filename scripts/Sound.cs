// The sounds of menus and screens, each with a file in audio/ui. When several
// are asked for in the same frame only the last one in this list plays, so that
// buying something doesn't also sound like a click. From Travel on they don't
// come from a button, so those always play.
public enum Sound
{
	Hover,
	Click,
	PopupClose,
	PopupOpen,
	Denied,
	Ready,
	AllReady,
	Equip,
	Sell,
	Buy,
	Reward,
	Travel,
	Countdown,
	FightStart,
	Ping,
	Radio,
	EventOpens,
	EventGood,
	EventBad,
	Unlock
}
