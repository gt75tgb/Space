using System.Collections.Generic;
using System.Linq;
using Godot;

// The own ship with all of its weapons around it, the augment slots of each one below it, and
// the storage for augments. They are moved by dragging, and weapons too, from mount to mount.
// One half of the ShipPage.
public partial class AugmentScreen : Control
{
	public static readonly Vector2 PanelSize = new(1080f, 480f);
	private static readonly Vector2 ShipRoom = new(270f, 350f);

	// The weapons are in up to four rows on both sides of the ship
	private const float SideWidth = 390f;
	private const int MostRows = 4;
	private const float RowHeight = 90f;
	private const float WeaponSize = 46f;
	private const float SlotSize = 34f;
	private const float SlotGap = 4f;

	// The storage has two rows, whatever is in it
	private const int StorageRows = 2;
	private const float StorageSlot = 44f;
	private const float StorageGap = 6f;
	private const float StorageTop = 386f;
	private const float StorageRoom = 480f;

	private const float InfoWidth = 280f;
	private static readonly Vector2 WasteSize = new(170f, 60f);

	private readonly RunManager _run;
	private readonly List<AugmentSlot> _slots = new();
	private readonly Dictionary<int, (Vector2 From, Vector2 To)> _lines = new();

	// Everything about the weapons is bigger when there are only a few
	private float _scale = 1f;

	private Control _lineLayer;
	private Label _name;
	private Label _text;
	private Label _target;
	private AugmentWaste _waste;
	private string _shown;
	private int _pointed = RunState.AugmentStorage;

	// The one that is on its way, by dragging or after a click
	public AugmentSlot Picked { get; private set; }

	private RunState.PlayerState Player => _run.State.Players.GetValueOrDefault(Seats.IdOf(this));

	// Godot creates one of these without arguments when it loads the script
	public AugmentScreen()
	{
	}

	public AugmentScreen(RunManager run)
	{
		_run = run;
		CustomMinimumSize = PanelSize;
	}

	public override void _Ready()
	{
		_run.RunChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_run.RunChanged -= Refresh;
	}

	private void Refresh()
	{
		if (!IsInsideTree() || _run.State == null || Player is not { } player)
			return;

		string shown = $"{player.ShipId}|{player.HasShip}|{string.Join(",", player.Equipped)}|{AugmentTexts.GetSign(player)}|{Words.Language}";

		// Not while something is dragged, just because somebody else did something
		if (shown == _shown)
			return;

		_shown = shown;
		Picked = null;
		_slots.Clear();
		_lines.Clear();

		foreach (Node child in GetChildren())
		{
			// What is explained in a popup stays open
			if (child is CanvasLayer)
				continue;

			RemoveChild(child);
			child.QueueFree();
		}

		BuildShip(player);
		BuildStorage(player);
		BuildInfo();
	}

	// =========================
	// SHIP
	// =========================

	private void BuildShip(RunState.PlayerState player)
	{
		var place = new Vector2((PanelSize.X - ShipRoom.X) / 2f, 0f);
		Color color = UiStyle.GetPlayerColor(_run.State.Players.Keys, Seats.IdOf(this));
		Sprite2D ship = ShipLayout.CreatePicture(player, GameData.GetShip(player.ShipId), color, ShipRoom);

		ship.Position += place;

		var mounts = new List<(int Id, Vector2 Place)>();

		// Empty ones too, because a weapon can go there
		var types = RunState.GetMounts(player);

		foreach (Node node in ship.FindChildren("*", "Node2D", true, false))
		{
			if (node is GunMountScript mount && types.ContainsKey(mount.MountId))
				mounts.Add((mount.MountId, ship.Position + mount.Position * ship.Scale));
		}

		AddChild(ship);

		// Above the ship and below the weapons
		_lineLayer = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_lineLayer.Draw += DrawLines;
		AddChild(_lineLayer);

		// Every weapon goes to its own side, and those in the middle to the one with fewer
		float middle = PanelSize.X / 2f;
		var left = mounts.Where(mount => mount.Place.X < middle - 5f).ToList();
		var right = mounts.Where(mount => mount.Place.X > middle + 5f).ToList();

		foreach (var mount in mounts.Except(left).Except(right).OrderBy(mount => mount.Place.Y).ToArray())
			(left.Count <= right.Count ? left : right).Add(mount);

		_scale = Mathf.Max(left.Count, right.Count) switch { <= 2 => 1.4f, 3 => 1.2f, _ => 1f };
		BuildSide(player, left, true);
		BuildSide(player, right, false);
	}

	private void BuildSide(RunState.PlayerState player, List<(int Id, Vector2 Place)> mounts, bool isLeft)
	{
		if (mounts.Count == 0)
			return;

		int columns = Mathf.CeilToInt(mounts.Count / (float)MostRows);
		int rows = Mathf.CeilToInt(mounts.Count / (float)columns);
		float width = SideWidth / Mathf.Max(columns, 2);
		float top = (ShipRoom.Y - rows * RowHeight * _scale) / 2f + 4f;
		var sorted = mounts.OrderBy(mount => mount.Place.Y).ToArray();

		for (int i = 0; i < sorted.Length; i++)
		{
			var (mountId, end) = sorted[i];
			int row = i / columns;

			// In a row the one that is closer to the edge of the ship is outside
			var inRow = sorted.Skip(row * columns).Take(columns).OrderBy(mount => Mathf.Abs(mount.Place.X - PanelSize.X / 2f)).ToArray();
			int column = System.Array.FindIndex(inRow, mount => mount.Id == mountId);
			float x = isLeft ? SideWidth - (column + 0.5f) * width : PanelSize.X - SideWidth + (column + 0.5f) * width;

			AddWeapon(player, mountId, new Vector2(x, top + row * RowHeight * _scale), end);
		}
	}

	// Place is the middle of its upper edge, end where it is on the ship
	private void AddWeapon(RunState.PlayerState player, int mountId, Vector2 place, Vector2 end)
	{
		int? itemId = player.Equipped.TryGetValue(mountId, out int there) ? there : null;
		float weaponSize = WeaponSize * _scale;
		float slotSize = SlotSize * _scale;
		int count = RunState.CountSlots(player, mountId);
		var augments = RunState.GetAugments(player, mountId);
		var weapon = new GearSlot(weaponSize, mountId, itemId)
		{
			Disabled = itemId == null,
			Position = place - new Vector2(weaponSize / 2f, 0f),
			Size = Vector2.One * weaponSize
		};

		weapon.ShowItem(itemId, UiStyle.GetShortName(RunState.GetMounts(player)[mountId]));
		weapon.TooltipText = "";
		weapon.Pressed += () => GearPanel.OpenGear(this, _run, new GearPanel.Selection(false, mountId));
		weapon.MouseEntered += () => PointAt(mountId);
		AddChild(weapon);

		float width = count * slotSize + (count - 1) * SlotGap;

		for (int i = 0; i < count; i++)
		{
			AddSlot(
				mountId,
				i < augments.Count ? augments[i] : Augment.None,
				slotSize,
				new Vector2(place.X - width / 2f + i * (slotSize + SlotGap), place.Y + weaponSize + 3f)
			);
		}

		_lines[mountId] = (place + new Vector2(0f, weaponSize / 2f), end);
	}

	private void AddSlot(int mountId, Augment augment, float size, Vector2 place)
	{
		var slot = new AugmentSlot(this, mountId, augment, size) { Position = place };

		_slots.Add(slot);
		AddChild(slot);
	}

	private void DrawLines()
	{
		// The one that the pointer is on is above the others
		foreach (var (mountId, line) in _lines.OrderBy(pair => pair.Key == _pointed))
		{
			bool isPointed = mountId == _pointed;
			Color color = UiStyle.Ink(isPointed ? UiStyle.Good : UiStyle.Quiet);

			_lineLayer.DrawLine(line.From, line.To, isPointed ? color : new Color(color, 0.3f), isPointed ? 2f : 1f, true);
		}
	}

	// =========================
	// STORAGE
	// =========================

	private void BuildStorage(RunState.PlayerState player)
	{
		int stored = player.StoredAugments.Count;

		// More than there is room for only happens when weapons or a ship are gone
		int columns = Mathf.CeilToInt(Mathf.Max(stored, AugmentRules.StorageSize) / (float)StorageRows);
		float size = Mathf.Min(StorageSlot, StorageRoom / columns - StorageGap);
		float left = (PanelSize.X - columns * (size + StorageGap) + StorageGap) / 2f;
		bool isFull = stored >= AugmentRules.StorageSize;
		Label title = Popup.CreateLabel(
			Words.T($"Storage: {stored} of {AugmentRules.StorageSize}"),
			14,
			isFull ? UiStyle.Bad : UiStyle.Quiet
		);

		title.Position = new Vector2((PanelSize.X - StorageRoom) / 2f, StorageTop - 24f);
		title.Size = new Vector2(StorageRoom, 20f);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		AddChild(title);

		for (int i = 0; i < columns * StorageRows; i++)
		{
			AddSlot(
				RunState.AugmentStorage,
				i < stored ? player.StoredAugments[i] : Augment.None,
				size,
				new Vector2(left + i % columns * (size + StorageGap), StorageTop + i / columns * (size + StorageGap))
			);
		}

		_waste = new AugmentWaste(this)
		{
			Position = new Vector2(PanelSize.X - WasteSize.X - 20f, StorageTop + 16f),
			Size = WasteSize
		};
		AddChild(_waste);
	}

	private void BuildInfo()
	{
		var lines = new VBoxContainer { Position = new Vector2(0f, StorageTop - 14f), Size = new Vector2(InfoWidth, 0f) };

		lines.AddThemeConstantOverride("separation", 0);
		_name = AddLine(lines, 16);
		_text = AddLine(lines, 14);
		_target = AddLine(lines, 12);
		AddChild(lines);
		ShowHint();
	}

	private static Label AddLine(VBoxContainer lines, int size)
	{
		Label label = Popup.CreateLabel("", size, Colors.White);

		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.CustomMinimumSize = new Vector2(InfoWidth, 0f);
		lines.AddChild(label);
		return label;
	}

	private void ShowHint()
	{
		_name.Text = "";
		_waste.Disabled = true;
		_text.Text = Seats.IsSplit
			? "Pick an augment, and then where it should go"
			: FightInput.Adapt("Drag augments between the slots and your storage. Or click one, and then where it should go");
		_target.Text = "";
		UiStyle.SetTextColor(_text, UiStyle.Quiet);
	}

	private void Explain(Augment augment)
	{
		_name.Text = AugmentTexts.GetName(augment);
		_text.Text = AugmentTexts.Describe(augment);
		_target.Text = AugmentTexts.GetTarget(augment);
		UiStyle.SetTextColor(_name, Rarities.GetColor(Augments.Get(augment).Rarity));
		UiStyle.SetTextColor(_text, Colors.White);
		UiStyle.SetTextColor(_target, UiStyle.Quiet);
	}

	private void PointAt(int mountId)
	{
		_pointed = mountId;
		_lineLayer.QueueRedraw();

		if (Picked != null || !Player.Equipped.TryGetValue(mountId, out int itemId))
			return;

		ItemData item = GameData.GetItem(itemId);

		_name.Text = item.ItemName;
		_text.Text = item is WeaponData weapon ? Words.T($"{item.Category}  ·  {AugmentTexts.GetName(weapon.Style)}") : "";
		_target.Text = "";
		UiStyle.SetTextColor(_name, Rarities.GetColor(item.Rarity));
		UiStyle.SetTextColor(_text, Colors.White);
	}

	// =========================
	// MOVING THEM
	// =========================

	// The pointer is on it
	public void Point(AugmentSlot slot)
	{
		if (slot.Mount != RunState.AugmentStorage)
			PointAt(slot.Mount);

		// What is on its way stays explained
		if (Picked == null && slot.Augment != Augment.None)
			Explain(slot.Augment);
	}

	// Null puts it down again
	public void Pick(AugmentSlot slot)
	{
		Picked = slot;
		_waste.Disabled = slot == null;

		if (slot != null)
			Explain(slot.Augment);

		foreach (AugmentSlot other in _slots)
			other.ShowTarget(slot == null ? null : CanMove(slot, other), slot == other);
	}

	// The same without dragging
	public void Click(AugmentSlot slot)
	{
		if (Picked != null && CanMove(Picked, slot))
			Move(Picked, slot);
		else
			Pick(Picked == slot || slot.Augment == Augment.None ? null : slot);
	}

	public bool CanMove(AugmentSlot from, AugmentSlot to) => FindSwap(from, to) != null;

	// What gives way: None when nothing has to, and null when it can't go there
	private Augment? FindSwap(AugmentSlot from, AugmentSlot to)
	{
		if (IsQueuedForDeletion() || Player is not { } player || !_slots.Contains(from) || from.Augment == Augment.None)
			return null;

		if (RunState.CanMoveAugment(player, from.Augment, from.Mount, to.Mount, to.Augment))
			return to.Augment;

		// Every place of the storage takes what comes from a weapon, also when there is something
		// in it that couldn't go the other way
		return to.Mount == RunState.AugmentStorage &&
			RunState.CanMoveAugment(player, from.Augment, from.Mount, to.Mount, Augment.None) ? Augment.None : null;
	}

	public void Move(AugmentSlot from, AugmentSlot to)
	{
		if (FindSwap(from, to) is not { } without)
			return;

		Sounds.Play(Sound.Equip);
		Pick(null);
		_run.MoveAugment(from.Augment, from.Mount, to.Mount, without);
	}

	public void ThrowAway(AugmentSlot from)
	{
		if (from == null || !_slots.Contains(from) || from.Augment == Augment.None)
			return;

		Sounds.Play(Sound.Sell);
		Pick(null);
		ShowHint();
		_run.MoveAugment(from.Augment, from.Mount, RunState.AugmentWaste);
	}
}
