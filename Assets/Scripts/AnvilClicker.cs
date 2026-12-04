using UnityEngine;
using UnityEngine.InputSystem;

public class AnvilClicker : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Prefab do FloatingText (+1, +2, Cansado!...)")]
    public GameObject floatingTextPrefab;

    [Tooltip("Onde o texto flutuante nasce, caso o mouse nao seja detectado (fallback)")]
    public Transform floatingTextSpawnPoint;

    [Header("Texto flutuante")]
    [Tooltip("Deslocamento a partir da posicao do mouse, em unidades do mundo")]
    public Vector3 floatingTextOffset = new Vector3(0f, 0.3f, 0f);

    [Header("Colisao da martelada")]
    [Tooltip("Raio (em unidades do mundo) de tolerancia ao redor da cabeca do martelo pra considerar que ela encostou na bigorna. 0 = exige que o ponto da cabeca esteja exatamente dentro do collider da bigorna.")]
    public float hammerHeadHitRadius = 0.4f;

    public static AnvilClicker Instance { get; private set; }

    private Collider2D anvilCollider;
    private AnvilFeedback feedback;

    private void Awake()
    {
        Instance = this;
        anvilCollider = GetComponent<Collider2D>();
        feedback = GetComponent<AnvilFeedback>();
        if (feedback == null) feedback = gameObject.AddComponent<AnvilFeedback>();
    }

    private void OnMouseDown()
    {
        if(GameManager.Instance!=null&&GameManager.Instance.CampaignCompleted)return;
        if(SceneTransition.Instance!=null&&SceneTransition.Instance.IsTransitioning)return;
        if (HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding) return;
        if (ShopManager.Instance != null && ShopManager.Instance.IsShopOpen) return;

        SpawnFloatingText("Pegue o martelo!");
    }

    private void Update()
    {
        if (SceneTransition.Instance != null && SceneTransition.Instance.IsTransitioning) return;
        if (GameManager.Instance != null && GameManager.Instance.CampaignCompleted) return;
        if (Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        if (HammerFollowMouse.Instance == null || !HammerFollowMouse.Instance.IsHolding) return;
        if (HammerFollowMouse.Instance.JustPickedUpThisFrame) return;
        if (ShopManager.Instance != null && ShopManager.Instance.IsShopOpen) return;

        if (HordeManager.Instance != null && HordeManager.Instance.IsHordeInProgress) return;

        Vector3 headWorldPos = HammerFollowMouse.Instance.GetHammerHeadWorldPosition();
        if (IsHammerHeadTouchingAnvil(headWorldPos))
        {
            HandleHit();
        }
    }

    // Verifica o contato da cabeça do martelo com a bigorna.
    private bool IsHammerHeadTouchingAnvil(Vector3 headWorldPos)
    {
        if (anvilCollider == null || !anvilCollider.enabled || !anvilCollider.gameObject.activeInHierarchy) return false;

        if (hammerHeadHitRadius <= 0f)
        {
            return anvilCollider.OverlapPoint(headWorldPos);
        }

        Vector2 point=headWorldPos;
        return anvilCollider.OverlapPoint(point) || (anvilCollider.ClosestPoint(point)-point).sqrMagnitude<=hammerHeadHitRadius*hammerHeadHitRadius;
    }

    // Valida a resistência, registra o ouro e dispara os efeitos do golpe.
    private void HandleHit()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager nao encontrado na cena.");
            return;
        }

        if (!GameManager.Instance.HasStamina())
        {
            SpawnFloatingText("Cansado!");
            return;
        }

        GameManager.Instance.ConsumeStaminaForHit();

        int amount = GameManager.Instance.RegisterHit();
        bool isCrit = GameManager.Instance.LastHitWasCrit;

        Vector3 contact = HammerFollowMouse.Instance != null ? HammerFollowMouse.Instance.GetHammerHeadWorldPosition() : transform.position;
        if (anvilCollider != null) contact = anvilCollider.ClosestPoint(contact);
        feedback?.PlayHit(contact, isCrit);
        UIManager.Instance?.NotifyHit(isCrit);
        WorkshopPresentation.Instance?.NotifyAnvilHit();
        SpawnFloatingText(isCrit ? "+" + amount + " CRÍTICO!" : "+" + amount, isCrit);

    }

    // Mostra o valor recebido ou um aviso sobre a bigorna.
    public void SpawnFloatingText(string text, bool critical = false)
    {
        if (floatingTextPrefab == null) return;

        Vector3 spawnPos = GetFloatingTextSpawnPosition() + floatingTextOffset;

        GameObject go = Instantiate(floatingTextPrefab, spawnPos, Quaternion.identity);
        FloatingText ft = go.GetComponent<FloatingText>();
        if (ft != null)
        {
            ft.Setup(text, critical);
        }
    }

    private Vector3 GetFloatingTextSpawnPosition()
    {
        if (HammerFollowMouse.Instance != null && HammerFollowMouse.Instance.IsHolding)
        {
            Vector3 headPos = HammerFollowMouse.Instance.GetHammerHeadWorldPosition();
            headPos.z = transform.position.z;
            return headPos;
        }

        return GetMouseWorldPosition();
    }

    private Vector3 GetMouseWorldPosition()
    {
        if (Camera.main != null && Mouse.current != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            float distanceFromCamera = -Camera.main.transform.position.z;
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceFromCamera));
            worldPos.z = transform.position.z;
            return worldPos;
        }

        return floatingTextSpawnPoint != null
            ? floatingTextSpawnPoint.position
            : transform.position + Vector3.up * 0.5f;
    }
}
