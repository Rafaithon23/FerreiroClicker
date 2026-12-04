using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Keep keyboard/controller navigation inside the active dialog, even after a background click.
public sealed class ModalNavigationScope : MonoBehaviour
{
    readonly Dictionary<Button, bool> background = new Dictionary<Button, bool>();

    void OnEnable()
    {
        background.Clear();
        foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if (button.transform.IsChildOf(transform)) continue;
            background[button] = button.interactable;
            button.interactable = false;
        }
        KeepSelectionInside();
    }

    void LateUpdate()
    {
        foreach (var entry in background)
            if (entry.Key != null) entry.Key.interactable = false;
        KeepSelectionInside();
    }

    void KeepSelectionInside()
    {
        if (EventSystem.current == null) return;
        var selected = EventSystem.current.currentSelectedGameObject;
        var current = selected != null ? selected.GetComponent<Button>() : null;
        if (current != null && current.transform.IsChildOf(transform) && current.IsActive() && current.IsInteractable()) return;
        foreach (var button in GetComponentsInChildren<Button>())
        {
            if (!button.IsActive() || !button.IsInteractable()) continue;
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            return;
        }
    }

    void OnDisable()
    {
        foreach (var entry in background)
            if (entry.Key != null) entry.Key.interactable = entry.Value;
        background.Clear();
    }
}
