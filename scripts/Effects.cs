using System.Collections.Generic;
using Godot;

// Keeps the scenes that fights need all the time in memory. Otherwise Godot
// throws them away and loads them from the disk again for every explosion.
public static class Effects
{
	private static readonly Dictionary<string, PackedScene> Scenes = new();

	public static PackedScene Load(string path)
	{
		if (!Scenes.TryGetValue(path, out PackedScene scene))
			Scenes[path] = scene = GD.Load<PackedScene>(path);

		return scene;
	}

	private static readonly Dictionary<string, Shader> Shaders = new();

	public static Shader LoadShader(string path)
	{
		if (!Shaders.TryGetValue(path, out Shader shader))
			Shaders[path] = shader = GD.Load<Shader>(path);

		return shader;
	}
}
