using UnityEngine;
using UnityEngine.UI;

public class TestControllerSex : MonoBehaviour
{
    public OXKeyframeAnimation anim;
    public void AAA_Select()
    {
        var a = GetComponent<Image>();
        anim.Play(gameObject);
        a.color = Color.red;
    }
    public void AAA_Deselect()
    {
        var a = GetComponent<Image>();
        a.color = Color.white;
    }
}
