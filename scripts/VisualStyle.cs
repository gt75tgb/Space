using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

// How the pictures of the game look. Every style has its own folder with the same file
// names, and its pictures have the same shape and size as the normal ones. Only what
// is on the graphics card is exchanged, so no scene and no hitbox knows about it, and
// it works in the middle of a fight. Every player chooses for themselves.
public static class VisualStyle
{
	// Saved as "normal", because that was its name before
	public const string Classic = "normal";
	public const string Workshop = "workshop";

	private const string Pictures = "res://sprites/";

	// Keeps them in memory, because a picture that is loaded again would look normal
	private class Picture
	{
		public Texture2D Texture;
		public Image Original;

		// The part that isn't empty, in the size of the normal picture
		public Rect2 Used;
	}

	private static readonly Dictionary<Texture2D, Picture> _changed = new();

	// The pictures are dark normally, and lights are made for that. White paper would
	// shine so much that nothing can be seen on it.
	private const float PaperLight = 0.25f;

	public static float LightFactor { get; private set; } = 1f;

	// More light on white paper is only more white
	public static bool IsPaper => LightFactor < 1f;

	// Window is what everything is drawn in
	public static void Apply(Window window)
	{
		string style = Settings.Style;

		Restore();

		if (style != Classic)
		{
			string folder = $"{Pictures}{style}/";
			string[] files = ResourceLoader.ListDirectory(folder)
				.Where(file => file.EndsWith(".png") && ResourceLoader.Exists(Pictures + file))
				.ToArray();

			foreach (var (file, image, used) in Load(folder, files))
			{
				if (image != null)
					Change(GD.Load<Texture2D>(Pictures + file), image, used);
			}
		}

		LightFactor = style == Classic ? 1f : PaperLight;

		// They have many more pixels than the screen shows
		window.CanvasItemDefaultTextureFilter = style == Classic
			? Viewport.DefaultCanvasItemTextureFilter.Linear
			: Viewport.DefaultCanvasItemTextureFilter.LinearWithMipmaps;
		UiStyle.RefreshIcons();
		UiLook.Apply(window);
	}

	// Opening them takes the longest, so that happens on several threads. They are
	// imported as images, because textures would go to the graphics card and back.
	private static (string File, Image Image, Rect2 Used)[] Load(string folder, string[] files)
	{
		foreach (string file in files)
			ResourceLoader.LoadThreadedRequest(folder + file, "Image");

		// The same order, because the threads only fill in their own place
		Image[] images = files
			.Select(file => (Image)ResourceLoader.LoadThreadedGet(folder + file))
			.ToArray();
		var loaded = new (string, Image, Rect2)[files.Length];

		Parallel.For(0, files.Length, i =>
		{
			// Not imported yet, so this one stays normal
			if (images[i] == null)
				return;

			// Smaller copies, for when the picture is far away
			images[i].GenerateMipmaps();
			loaded[i] = (files[i], images[i], images[i].GetUsedRect());
		});
		return loaded;
	}

	private static void Change(Texture2D texture, Image image, Rect2 used)
	{
		Vector2 size = texture.GetSize();
		Vector2 scale = size / image.GetSize();

		_changed[texture] = new Picture
		{
			Texture = texture,
			Original = texture.GetImage(),
			Used = new Rect2(used.Position * scale, used.Size * scale)
		};

		Replace(texture, image);
	}

	private static void Restore()
	{
		foreach (Picture picture in _changed.Values)
			Replace(picture.Texture, picture.Original);

		_changed.Clear();
	}

	// The size stays that of the normal picture, no matter how many pixels it has
	private static void Replace(Texture2D texture, Image image)
	{
		RenderingServer.TextureReplace(texture.GetRid(), RenderingServer.Texture2DCreate(image));
		RenderingServer.TextureSetSizeOverride(texture.GetRid(), texture.GetWidth(), texture.GetHeight());
	}

	// Always the normal picture. For everything that isn't only there to be looked at,
	// because that has to be the same on every machine.
	public static Image GetImage(Texture2D texture)
	{
		return _changed.TryGetValue(texture, out Picture picture) ? picture.Original : texture.GetImage();
	}

	// The part of it that isn't empty in this style, null when there is none
	public static Rect2? GetUsedRect(Texture2D texture)
	{
		if (_changed.TryGetValue(texture, out Picture picture))
			return picture.Used;

		Image image = texture.GetImage();
		return image == null || image.IsCompressed() ? null : image.GetUsedRect();
	}
}
