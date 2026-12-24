using System.Linq;
using Godot;

// Draws the arms of the Kraken between its body and its claws, because only the claws are
// enemies. Every machine works out how they bend.
public partial class KrakenArms : Node2D
{
	// Pieces of every arm, how big the first and the last one are, and how much of a piece
	// the next one leaves free
	private const int Pieces = 20;
	private const float FirstSize = 1f;
	private const float LastSize = 0.5f;
	private const float FreePart = 0.6f;

	private const int StumpPieces = 4;
	private const int Steps = 48;

	// From the middle of a claw to where its arm begins
	private const float ClawEnd = 58f;

	private static readonly Color StumpColor = new(0.55f, 0.5f, 0.5f);

	[Export]
	public Texture2D Piece;

	private Kraken _body;
	private Run _run;

	// The arms that it had when the fight started
	private int _most;

	public void Setup(Kraken body, Run run)
	{
		_body = body;
		_run = run;
	}

	public override void _Process(double delta) => QueueRedraw();

	public override void _Draw()
	{
		if (_body == null)
			return;

		KrakenClaw[] claws = _body.Claws.ToArray();

		_most = Mathf.Max(_most, claws.Select(claw => claw.Arm + 1).DefaultIfEmpty(0).Max());

		for (int arm = 0; arm < _most; arm++)
		{
			if (claws.FirstOrDefault(claw => claw.Arm == arm) is { } claw)
				DrawArm(arm, claw);
			else
				DrawStump(arm);
		}
	}

	private void DrawArm(int arm, KrakenClaw claw)
	{
		Vector2 start = Kraken.Joints[arm];
		Vector2 back = Vector2.Down.Rotated(claw.GlobalRotation - GlobalRotation);
		Vector2 end = ToLocal(claw.GlobalPosition) + back * ClawEnd;
		float reach = start.DistanceTo(end);

		// Leaves the body to the outside, and comes to the claw from behind
		Vector2 first = start + (start.Normalized() + new Vector2(Mathf.Sign(start.X) * 0.5f, 0f)).Normalized() * reach * 0.4f;
		Vector2 second = end + back * reach * 0.35f;
		Vector2 side = (end - start).Normalized().Orthogonal();
		var way = new Vector2[Steps + 1];
		float length = 0f;

		for (int i = 0; i <= Steps; i++)
		{
			float part = i / (float)Steps;
			float wave = Mathf.Sin((float)_run.Time * 1.4f + part * 6f + arm * 1.7f) * 26f * 4f * part * (1f - part);

			way[i] = start.BezierInterpolate(first, second, end, part) + side * wave;

			if (i > 0)
				length += way[i].DistanceTo(way[i - 1]);
		}

		DrawPieces(way, length, Pieces, FirstSize, LastSize, Colors.White);
	}

	private void DrawStump(int arm)
	{
		Vector2 start = Kraken.Joints[arm];
		Vector2 way = start.Normalized().Rotated(Mathf.Sin((float)_run.Time * 1.1f + arm) * 0.25f);
		float length = Piece.GetHeight() * FreePart * StumpPieces;

		DrawPieces(new[] { start, start + way * length }, length, StumpPieces, FirstSize, 0.75f, StumpColor);
	}

	// At the same distance from each other, and as long as they have to be
	private void DrawPieces(Vector2[] way, float length, int count, float firstSize, float lastSize, Color color)
	{
		Vector2 size = Piece.GetSize();

		// Bigger ones take more of the way
		float total = Enumerable.Range(0, count).Sum(i => Mathf.Lerp(firstSize, lastSize, i / (count - 1f)));
		float stretch = length / (total * size.Y * FreePart);
		float gone = 0f;
		float next = 0f;
		int at = 1;

		for (int i = 0; i < count; i++)
		{
			float part = Mathf.Lerp(firstSize, lastSize, i / (count - 1f));
			float own = part * size.Y * FreePart * stretch;
			float middle = next + own / 2f;

			next += own;

			while (at < way.Length - 1 && gone + way[at].DistanceTo(way[at - 1]) < middle)
			{
				gone += way[at].DistanceTo(way[at - 1]);
				at++;
			}

			Vector2 ahead = (way[at] - way[at - 1]).Normalized();
			Vector2 place = way[at - 1] + ahead * (middle - gone);

			// Up is toward the claw
			DrawSetTransform(place, ahead.Angle() + Mathf.Pi / 2f, new Vector2(part, part * Mathf.Clamp(stretch, 0.45f, 1.7f)));
			DrawTexture(Piece, -size / 2f, color);
		}

		DrawSetTransform(Vector2.Zero);
	}
}
