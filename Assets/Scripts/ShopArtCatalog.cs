using UnityEngine;

public class ShopArtCatalog : ScriptableObject
{
    public Sprite windowSprite, cardSprite, categoryPlaque, iconFrame, lockSprite, closeSprite;
    public Font titleFont;
    public Sprite[] icons;
    public string[] upgradeIds;

    // Busca o ícone da melhoria pelo identificador.
    public Sprite FindIcon(string upgradeId)
    {
        if (upgradeIds == null || icons == null) return null;
        for (int i = 0; i < upgradeIds.Length && i < icons.Length; i++)
            if (upgradeIds[i] == upgradeId) return icons[i];
        return null;
    }
}
