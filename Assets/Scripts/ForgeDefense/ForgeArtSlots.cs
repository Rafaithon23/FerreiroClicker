using UnityEngine;
namespace ForgeDefense
{
    [CreateAssetMenu(menuName = "Defesa da Forja/Art Slots")]
    public sealed class ForgeArtSlots : ScriptableObject
    {
        [Tooltip("Prefabs visuais: raiz com SpriteRenderer. Sem scripts de rede. Vazios usam arte provisória.")]
        public GameObject playerOne, playerTwo, enemy, boss, forge;
        public Sprite[] hammers = new Sprite[3];
        public Shader paletteShader;
    }
}
