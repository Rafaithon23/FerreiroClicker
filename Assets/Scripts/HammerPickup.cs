using UnityEngine;

public class HammerPickup : MonoBehaviour
{
    [Tooltip("SpriteRenderer do suporte onde o martelo fica (o mesmo GameObject, geralmente).")]
    public SpriteRenderer visual;

    [Tooltip("Sprite do suporte COM o martelo em cima (estado inicial / depois de devolver).")]
    public Sprite fullSprite;

    [Tooltip("Sprite do suporte VAZIO (depois que o jogador pega o martelo).")]
    public Sprite emptySprite;

    [Header("Tier 2 - Martelo Reforcado (opcional)")]
    [Tooltip("Suporte com o Martelo Reforcado em cima. Se nao arrastar nada, continua usando o sprite do tier 1.")]
    public Sprite fullSpriteTier2;
    [Tooltip("Suporte vazio (visual do tier 2, se for diferente do suporte base).")]
    public Sprite emptySpriteTier2;

    [Header("Tier 3 - Martelo Lendario (opcional)")]
    [Tooltip("Suporte com o Martelo Lendario em cima. Se nao arrastar nada, cai pro tier 2 ou pro tier 1.")]
    public Sprite fullSpriteTier3;
    [Tooltip("Suporte vazio (visual do tier 3, se for diferente do suporte base).")]
    public Sprite emptySpriteTier3;

    private bool hammerPresent = true;

    private void Start()
    {

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnHammerTierChanged += HandleHammerTierChanged;
        }

        bool startsHolding = HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding;
        SetVisualState(!startsHolding);
    }

    // The stand belongs to the workshop, never to the modal shop surface.
    private void LateUpdate()
    {
        if (visual != null)
            visual.enabled = (ShopManager.Instance == null || !ShopManager.Instance.IsShopOpen)&&(GameManager.Instance==null||!GameManager.Instance.CampaignCompleted);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnHammerTierChanged -= HandleHammerTierChanged;
        }
    }

    private void HandleHammerTierChanged(int tier)
    {
        SetVisualState(hammerPresent);
    }

    // Pega ou devolve o martelo ao suporte.
    private void OnMouseDown()
    {
        if (HammerFollowMouse.Instance == null) return;
        if(GameManager.Instance!=null&&GameManager.Instance.CampaignCompleted)return;
        if(SceneTransition.Instance!=null&&SceneTransition.Instance.IsTransitioning)return;
        if(HordeManager.Instance!=null&&HordeManager.Instance.IsHordeInProgress)return;

        if (ShopManager.Instance != null && ShopManager.Instance.IsShopOpen)
        {
            return;
        }

        if (HammerFollowMouse.Instance.IsHolding)
        {

            if (HordeManager.Instance != null && HordeManager.Instance.IsHordeInProgress)
            {
                AnvilClicker.Instance?.SpawnFloatingText("Precisa do martelo na horda!");
                return;
            }

            HammerFollowMouse.Instance.PutDown();
            SetVisualState(true);
        }
        else
        {
            HammerFollowMouse.Instance.PickUp();
            SetVisualState(false);
        }
    }

    // Atualiza o suporte com ou sem o martelo.
    private void SetVisualState(bool present)
    {
        hammerPresent = present;

        if (visual != null)
        {
            Sprite target = present ? GetFullSpriteForCurrentTier() : GetEmptySpriteForCurrentTier();
            if (target != null)
            {
                visual.sprite = target;
            }
            visual.enabled = (ShopManager.Instance == null || !ShopManager.Instance.IsShopOpen)&&(GameManager.Instance==null||!GameManager.Instance.CampaignCompleted);
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {

            col.enabled = true;
        }
    }

    private Sprite GetFullSpriteForCurrentTier()
    {
        int tier = GameManager.Instance != null ? GameManager.Instance.HammerTier : 1;
        if (tier >= 3 && fullSpriteTier3 != null) return fullSpriteTier3;
        if (tier >= 2 && fullSpriteTier2 != null) return fullSpriteTier2;
        return fullSprite;
    }

    private Sprite GetEmptySpriteForCurrentTier()
    {
        int tier = GameManager.Instance != null ? GameManager.Instance.HammerTier : 1;
        if (tier >= 3 && emptySpriteTier3 != null) return emptySpriteTier3;
        if (tier >= 2 && emptySpriteTier2 != null) return emptySpriteTier2;
        return emptySprite;
    }
}
