using System.Collections.Generic;
using Godot;

// A square with something that a player has, which can be dragged to another one: from mount to
// mount, or between the ship and the storage. Without dragging the same is done with the buttons
// of its popup, see GearPanel.OpenGear.
public partial class GearSlot : ItemSlot
{
	private static readonly Color OtherColor = new(1f, 1f, 1f, 0.35f);

	// The mount, or RunState.ItemStorage
	private readonly int _place;
	private readonly int? _itemId;

	// Godot creates one of these without arguments when it loads the script
	public GearSlot()
	{
	}

	public GearSlot(float size, int place, int? itemId) : base(size)
	{
		_place = place;
		_itemId = itemId;
	}

	private static RunState.PlayerState FindPlayer(Node node) =>
		node.GetNode<RunManager>("/root/RunManager").State?.Players.GetValueOrDefault(Seats.IdOf(node));

	// What is on its way is the item and the place where it comes from. Not the square itself,
	// because all of them are made again when somebody else does something.
	public static bool CanTake(Control target, Variant data, int place)
	{
		return data.VariantType == Variant.Type.Vector2I &&
			FindPlayer(target) is { } player &&
			RunState.CanMoveItem(player, data.AsVector2I().X, data.AsVector2I().Y, place);
	}

	public static void Take(Control target, Variant data, int place)
	{
		if (!CanTake(target, data, place))
			return;

		Sounds.Play(Sound.Equip);
		target.GetNode<RunManager>("/root/RunManager").MoveItem(data.AsVector2I().X, data.AsVector2I().Y, place);
	}

	public override Variant _GetDragData(Vector2 place)
	{
		if (_itemId is not int itemId || RunState.IsBuiltIn(itemId) || FindPlayer(this)?.HasShip != true)
			return default;

		// In the middle of the pointer, and as big as here, also on a phone
		float size = Size.X * GetGlobalTransform().Scale.X;
		var preview = new Control();

		preview.AddChild(new TextureRect
		{
			Texture = UiStyle.GetIcon(GameData.GetItem(itemId).Icon),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Size = Vector2.One * size,
			Position = Vector2.One * -size / 2f
		});
		SetDragPreview(preview);
		return new Vector2I(itemId, _place);
	}

	public override bool _CanDropData(Vector2 place, Variant data) => CanTake(this, data, _place);

	public override void _DropData(Vector2 place, Variant data) => Take(this, data, _place);

	// While something is on its way, the places where it can't go step back
	public override void _Notification(int what)
	{
		if (what == NotificationDragEnd)
			Modulate = Colors.White;
		else if (what == NotificationDragBegin && IsInsideTree() &&
			GetViewport().GuiGetDragData() is { VariantType: Variant.Type.Vector2I } data)
		{
			bool isSource = data.AsVector2I() == new Vector2I(_itemId ?? -1, _place);

			Modulate = isSource || CanTake(this, data, _place) ? Colors.White : OtherColor;
		}
	}
}
