using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class HammerFollowMouse : MonoBehaviour
{
    public static HammerFollowMouse Instance { get; private set; }

    [Header("Sprites da luva")]
    public Sprite emptyGloveSprite;
    public Sprite heldHammerSprite;

    [Header("Sprites da luva - tiers de martelo (opcional)")]
    [Tooltip("Luva segurando o Martelo Reforcado. Se nao arrastar nada, continua usando a sprite do tier 1.")]
    public Sprite heldHammerSpriteTier2;
    [Tooltip("Luva segurando o Martelo Lendario. Se nao arrastar nada, cai pro tier 2 ou pro tier 1.")]
    public Sprite heldHammerSpriteTier3;

    [Tooltip("Sprite mostrada quando o cursor passa em cima de um botao/UI clicavel (com a mao vazia), tipo o ponteiro do Windows. Opcional - se nao arrastar nada, so continua com a luva vazia.")]
    public Sprite pointerSprite;

    [Header("Colisao da martelada")]
    [Tooltip("Filho vazio (RectTransform) posicionado em cima da cabeca do martelo na sprite. Arraste ele na Scene View se a colisao parecer deslocada - ele gira e se move junto com a luva.")]
    public RectTransform hammerHeadPoint;

    [Tooltip("Ajuste fino de onde o 'dedo/cabeca do martelo' fica em relacao ao cursor real. O pivot do RectTransform fica no punho/braçadeira (pra girar certo quando bate); esse offset empurra o desenho de volta pra ficar em cima do cursor de verdade.")]
    public Vector2 offset = new Vector2(85f, -70f);

    [Tooltip("Se marcado, esconde o cursor do mouse do Windows enquanto o jogo roda.")]
    public bool hideSystemCursor = true;

    [Header("Animacao de batida (so roda quando esta segurando o martelo)")]
    public float swingAngle = 45f;
    public float swingDuration = 0.09f;
    public Vector2 swingPunch = new Vector2(10f, -12f);

    [Header("Impacto (efeito separado, nao troca a sprite da luva)")]
    public Image impactBurst;
    public Vector2 impactBurstOffset = new Vector2(0f, 20f);
    public float impactBurstDuration = 0.18f;
    public float impactBurstStartScale = 0.6f;
    public float impactBurstEndScale = 1.15f;
    public float impactHoldTime = 0.05f;

    public bool IsHolding { get; private set; }

    private int pickupFrame = -1;

    public bool JustPickedUpThisFrame => pickupFrame == Time.frameCount;

    private RectTransform rectTransform;
    private Image image;
    private Quaternion restRotation;
    private Vector2 punchOffsetCurrent;
    private Coroutine swingRoutine;
    private Coroutine impactBurstRoutine;

    private PointerEventData pointerEventData;
    private readonly List<RaycastResult> raycastResultsBuffer = new List<RaycastResult>();

    private void Awake()
    {
        Instance = this;
        rectTransform = GetComponent<RectTransform>();
        image = GetComponent<Image>();
        restRotation = rectTransform.localRotation;

        // Runtime dialogs can be created after this object. Draw the cursor in its
        // own non-interactive canvas so sibling order cannot hide it behind buttons.
        var cursorCanvas = GetComponent<Canvas>();
        if (cursorCanvas == null) cursorCanvas = gameObject.AddComponent<Canvas>();
        cursorCanvas.overrideSorting = true;
        cursorCanvas.sortingOrder = 32000;
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;


        if (impactBurst != null)
        {
            impactBurst.gameObject.SetActive(false);
        }

        ApplySprite();
    }

    private void OnDisable()
    {
        Cursor.visible = true;
    }

    // Atualiza a aparência do martelo após uma melhoria.
    private void HandleHammerTierChanged(int tier)
    {
        ApplySprite();
    }

    private void Start()
    {
        if (hideSystemCursor)
        {
            Cursor.visible = false;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnHammerTierChanged += HandleHammerTierChanged;
        }
    }

    private void Update()
    {
        if (Mouse.current == null || rectTransform == null) return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        Vector2 finalPos = mouseScreenPos + offset + punchOffsetCurrent;
        rectTransform.position = new Vector3(finalPos.x, finalPos.y, rectTransform.position.z);

        UpdateHoverSprite();

        if (IsHolding && Mouse.current.leftButton.wasPressedThisFrame && !JustPickedUpThisFrame)
        {
            PlaySwing();
        }
    }

    // Coloca o martelo na mão do jogador.
    public void PickUp()
    {
        if (IsHolding) return;
        IsHolding = true;
        pickupFrame = Time.frameCount;
        ApplySprite();
    }

    // Devolve o cursor ao estado de mão vazia.
    public void PutDown()
    {
        if (!IsHolding) return;
        IsHolding = false;
        ApplySprite();
    }

    private void ApplySprite()
    {
        if (image == null) return;
        Sprite target = IsHolding ? GetHeldSpriteForCurrentTier() : emptyGloveSprite;
        if (target != null)
        {
            image.sprite = target;
        }
    }

    // Escolhe o sprite do martelo equipado.
    private Sprite GetHeldSpriteForCurrentTier()
    {
        int tier = GameManager.Instance != null ? GameManager.Instance.HammerTier : 1;
        if (tier >= 3 && heldHammerSpriteTier3 != null) return heldHammerSpriteTier3;
        if (tier >= 2 && heldHammerSpriteTier2 != null) return heldHammerSpriteTier2;
        return heldHammerSprite;
    }

    // Muda a luva ao passar sobre um botão.
    private void UpdateHoverSprite()
    {
        if (image == null || IsHolding) return;

        bool hovering = pointerSprite != null && IsPointerOverClickable();
        Sprite target = hovering ? pointerSprite : emptyGloveSprite;
        if (target != null && image.sprite != target)
        {
            image.sprite = target;
        }
    }

    private bool IsPointerOverClickable()
    {
        if (EventSystem.current == null || Mouse.current == null) return false;

        if (pointerEventData == null)
        {
            pointerEventData = new PointerEventData(EventSystem.current);
        }
        pointerEventData.position = Mouse.current.position.ReadValue();

        raycastResultsBuffer.Clear();
        EventSystem.current.RaycastAll(pointerEventData, raycastResultsBuffer);

        for (int i = 0; i < raycastResultsBuffer.Count; i++)
        {
            Selectable selectable = raycastResultsBuffer[i].gameObject.GetComponentInParent<Selectable>();
            if (selectable != null && selectable.interactable)
            {
                return true;
            }
        }
        return false;
    }

    // Retorna a posição da cabeça do martelo na tela.
    public Vector2 GetHammerHeadScreenPosition()
    {
        return hammerHeadPoint != null ? (Vector2)hammerHeadPoint.position : (Vector2)rectTransform.position;
    }

    // Converte a posição da cabeça do martelo para o mundo.
    public Vector3 GetHammerHeadWorldPosition()
    {
        if (Camera.main == null) return Vector3.zero;

        Vector2 screenPos = GetHammerHeadScreenPosition();
        float distanceFromCamera = -Camera.main.transform.position.z;
        return Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distanceFromCamera));
    }

    public void PlaySwing()
    {
        if (!IsHolding) return;

        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
            punchOffsetCurrent = Vector2.zero;
        }
        swingRoutine = StartCoroutine(SwingRoutine());
    }

    // Anima o movimento da martelada.
    private IEnumerator SwingRoutine()
    {

        // Aguarda o teste de contato antes de mover o martelo.
        yield return null;

        Quaternion down = restRotation * Quaternion.Euler(0f, 0f, swingAngle);
        float t = 0f;

        while (t < swingDuration)
        {
            t += Time.deltaTime;
            float progress = t / swingDuration;
            rectTransform.localRotation = Quaternion.Lerp(restRotation, down, progress);
            punchOffsetCurrent = Vector2.Lerp(Vector2.zero, swingPunch, progress);
            yield return null;
        }
        rectTransform.localRotation = down;
        punchOffsetCurrent = swingPunch;

        if (impactHoldTime > 0f)
        {
            yield return new WaitForSeconds(impactHoldTime);
        }

        t = 0f;
        while (t < swingDuration)
        {
            t += Time.deltaTime;
            float progress = t / swingDuration;
            rectTransform.localRotation = Quaternion.Lerp(down, restRotation, progress);
            punchOffsetCurrent = Vector2.Lerp(swingPunch, Vector2.zero, progress);
            yield return null;
        }

        rectTransform.localRotation = restRotation;
        punchOffsetCurrent = Vector2.zero;
    }

    private IEnumerator ImpactBurstRoutine()
    {
        Vector3 headPos = hammerHeadPoint != null ? (Vector3)hammerHeadPoint.position : rectTransform.position;
        impactBurst.rectTransform.position = headPos + (Vector3)impactBurstOffset;
        impactBurst.gameObject.SetActive(true);

        Color c = impactBurst.color;
        c.a = 1f;
        impactBurst.color = c;
        impactBurst.rectTransform.localScale = Vector3.one * impactBurstStartScale;

        float t = 0f;
        while (t < impactBurstDuration)
        {
            t += Time.deltaTime;
            float p = t / impactBurstDuration;
            impactBurst.rectTransform.localScale = Vector3.Lerp(Vector3.one * impactBurstStartScale, Vector3.one * impactBurstEndScale, p);
            c.a = Mathf.Lerp(1f, 0f, p);
            impactBurst.color = c;
            yield return null;
        }

        impactBurst.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnHammerTierChanged -= HandleHammerTierChanged;
        }
        Cursor.visible = true;
    }
}
