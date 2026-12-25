using System.Collections.Generic;
using UnityEngine;

/// <summary>전투 유리 HUD에서 함께 쓰는 그림. Resources/Hud에 있다.</summary>
public static class Hud
{
    private static readonly Dictionary<string, Sprite> sprites = new();

    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out var sprite) || !sprite)
            sprites[name] = sprite = Resources.Load<Sprite>("Hud/" + name);
        return sprite;
    }
}
