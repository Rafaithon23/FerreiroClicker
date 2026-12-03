using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Button))]
public class HammerClickTarget : MonoBehaviour
{
    [Tooltip("Margem extra (em pixels de tela) ao redor do botao, pra nao exigir que a cabeca do martelo acerte pixel perfeito.")]
    public float hitPadding = 12f;

    private RectTransform rectTransform;
    private Button button;
    readonly List<RaycastResult> hits=new List<RaycastResult>();

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        button = GetComponent<Button>();

        Graphic graphic = GetComponent<Graphic>();
        if (graphic != null)
        {
            graphic.raycastTarget = false;
        }
    }

    private void Update()
    {
        if (SceneTransition.Instance != null && SceneTransition.Instance.IsTransitioning) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (button == null || !button.interactable || !button.IsActive()) return;
        if (HammerFollowMouse.Instance == null) return;
        if (HammerFollowMouse.Instance.JustPickedUpThisFrame) return;

        Vector2 screenPos = HammerFollowMouse.Instance.GetHammerHeadScreenPosition();
        if (IsPointOverButton(screenPos) && !BlockedByOverlay(screenPos))
        {
            button.onClick.Invoke();
        }
    }

    private bool BlockedByOverlay(Vector2 screenPos)
    {
        if(EventSystem.current==null)return false;
        var pointer=new PointerEventData(EventSystem.current){position=screenPos};hits.Clear();
        EventSystem.current.RaycastAll(pointer,hits);
        if(hits.Count==0)return false;
        var top=hits[0].gameObject.transform;
        return top!=transform&&!top.IsChildOf(transform)&&!transform.IsChildOf(top);
    }

    private Camera EventCamera
    {
        get{var canvas=GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}
    }

    // Verifica o contato da luva ou do martelo com o botão.
    private bool IsPointOverButton(Vector2 screenPos)
    {
        if (hitPadding <= 0f)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPos, EventCamera);
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPos, EventCamera, out Vector2 localPoint))
        {
            return false;
        }

        Rect rect = rectTransform.rect;
        return localPoint.x >= rect.xMin - hitPadding && localPoint.x <= rect.xMax + hitPadding &&
               localPoint.y >= rect.yMin - hitPadding && localPoint.y <= rect.yMax + hitPadding;
    }
}
