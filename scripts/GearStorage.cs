using Godot;

// The room behind the squares of the storage, so that something can also be dropped there when
// the storage is empty.
public partial class GearStorage : Control
{
	public override bool _CanDropData(Vector2 place, Variant data) => GearSlot.CanTake(this, data, RunState.ItemStorage);

	public override void _DropData(Vector2 place, Variant data) => GearSlot.Take(this, data, RunState.ItemStorage);
}
