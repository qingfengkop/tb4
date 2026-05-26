using UnityEngine;

public static class SpriteLoader
{
    public static Sprite GetSpriteFor(CaptureData data)
    {
        if (data == null) return null;
        string name = data.prefabName;
        if (string.IsNullOrEmpty(name)) return null;
        return Resources.Load<Sprite>($"Icons/{name}");
    }

    public static Sprite GetEmptySprite()
    {
        return Resources.Load<Sprite>("Icons/__empty");
    }



}