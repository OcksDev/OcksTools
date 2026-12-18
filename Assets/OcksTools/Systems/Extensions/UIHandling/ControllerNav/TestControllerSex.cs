using UnityEngine;
using UnityEngine.UI;

public class TestControllerSex : MonoBehaviour
{
    public void AAA_Select()
    {
        var a = GetComponent<Image>();
        a.color = Color.red;
    }
    public void AAA_Deselect()
    {
        var a = GetComponent<Image>();
        a.color = Color.white;
    }
}
