using Godot;

// A shot that has something to do with the ship that has fired it, after it is on its way.
public interface IFromShip
{
	// Set before it enters the tree. The ship can be gone later, and an echo never has one.
	Node2D From { get; set; }
}
