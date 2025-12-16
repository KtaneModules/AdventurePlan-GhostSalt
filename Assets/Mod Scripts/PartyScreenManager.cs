using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PartyScreenManager : MonoBehaviour
{
    public Image MainRend;
    public Image SecondaryRend;
    public KMSelectable Selectable;
    public float OffPos;

    private Coroutine AnimCoroutine;
    private Vector3 InitScale;

    private void Awake()
    {
        InitScale = Selectable.transform.localScale;
        MainRend.transform.localPosition = Vector3.zero;
        SecondaryRend.transform.localPosition = Vector3.up * OffPos;

        MainRend.transform.localScale = SecondaryRend.transform.localScale = Vector3.zero;
    }

    public void Activate()
    {
        Selectable.transform.localScale = InitScale;
    }

    public void Deactivate()
    {
        Selectable.transform.localScale = Vector3.zero;
    }

    public void SetExistence(bool exists)
    {
        MainRend.transform.localScale = SecondaryRend.transform.localScale = Vector3.one * (exists ? 1 : 0);
    }

    public void ChangeIconTo(Sprite newSprite, bool isAnimated = true)
    {
        if (isAnimated)
        {
            if (AnimCoroutine != null)
                StopCoroutine(AnimCoroutine);
            AnimCoroutine = StartCoroutine(ChangeIconToAnim(newSprite));
        }
        else
            MainRend.sprite = SecondaryRend.sprite = newSprite;
    }

    private IEnumerator ChangeIconToAnim(Sprite newSprite, float duration = 0.1f)
    {
        MainRend.transform.localPosition = Vector3.zero;
        SecondaryRend.transform.localPosition = Vector3.up * OffPos;
        MainRend.sprite = SecondaryRend.sprite;
        SecondaryRend.sprite = newSprite;
        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            MainRend.transform.localPosition = Vector3.down * Mathf.Lerp(0, OffPos, timer / duration);
            SecondaryRend.transform.localPosition = Vector3.up * Mathf.Lerp(OffPos, 0, timer / duration);
        }
        MainRend.transform.localPosition = Vector3.zero;
        SecondaryRend.transform.localPosition = Vector3.up * OffPos;
        MainRend.sprite = newSprite;
    }

    public void Fade(bool isIn)
    {
        if (AnimCoroutine != null)
            StopCoroutine(AnimCoroutine);
        AnimCoroutine = StartCoroutine(FadeAnim(isIn));
    }

    private IEnumerator FadeAnim(bool isIn, float duration = 0.4f)
    {
        MainRend.transform.localPosition = Vector3.zero;
        SecondaryRend.transform.localPosition = Vector3.up * OffPos;
        MainRend.sprite = SecondaryRend.sprite;

        MainRend.color = isIn ? Color.clear : Color.white;

        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            MainRend.color = new Color(1, 1, 1, Mathf.Lerp(isIn ? 0 : 1, isIn ? 1 : 0, timer / duration));
        }

        MainRend.color = isIn ? Color.white : Color.clear;
    }
}
