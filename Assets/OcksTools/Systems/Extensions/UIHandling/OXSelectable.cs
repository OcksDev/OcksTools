using UnityEngine;
using UnityEngine.Events;

public class OXSelectable : MonoBehaviour
{
    public bool IsSelected;
    public UnityEvent OnSelect;
    public UnityEvent OnDeselect;
    public void Select()
    {
        if (IsSelected) return;
        IsSelected = true;
        OnSelect?.Invoke();
    }
    public void Deselect()
    {
        if (!IsSelected) return;
        IsSelected = false;
        OnDeselect?.Invoke();
    }
}
