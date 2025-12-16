using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Rnd = UnityEngine.Random;

public class CoolBackgroundManager : MonoBehaviour
{
    public Image GlowTemplate;
    public Image RingTemplate;

    private List<Image> AllInstances = new List<Image>();
    private bool IsSolved;

    private void Awake()
    {
        GlowTemplate.gameObject.SetActive(false);
        RingTemplate.gameObject.SetActive(false);
    }

    public void Run(List<Color> colours)
    {
        StartCoroutine(RunBackground(colours));
    }

    private IEnumerator RunBackground(List<Color> colours, float interval = 0.25f)
    {
        bool isRing = false;
        while (true)
        {
            yield return new WaitForSeconds(interval);
            StartCoroutine(RunInstance(colours.PickRandom(), isRing));
            isRing = !isRing;
        }
    }

    private IEnumerator RunInstance(Color colour, bool isRing, float lifetime = 3f, float startScale = 0.5f, float endScale = 1.5f)
    {
        GlowTemplate.gameObject.SetActive(true);
        RingTemplate.gameObject.SetActive(true);
        var instance = Instantiate(isRing ? RingTemplate : GlowTemplate, isRing ? RingTemplate.transform.parent : GlowTemplate.transform.parent);
        GlowTemplate.gameObject.SetActive(false);
        RingTemplate.gameObject.SetActive(false);
        AllInstances.Add(instance);
        instance.transform.localPosition = new Vector3(Rnd.Range(-35, 35), Rnd.Range(-35, 35), 0);
        if (IsSolved) instance.color = new Color(1, 1, 1, 0);
        else instance.color = new Color(colour.r, colour.g, colour.b, 0);

        float timer = 0;
        while (timer < lifetime)
        {
            yield return null;
            timer += Time.deltaTime;
            instance.color = new Color(instance.color.r, instance.color.g, instance.color.b, Mathf.PingPong(Mathf.Lerp(0, 2, timer / lifetime), 1) / 6f);
            instance.transform.localScale = Vector3.one * Easing.OutSine(timer, startScale, endScale, lifetime);
        }
        AllInstances.Remove(instance);
        Destroy(instance.gameObject);
    }

    public void Solve()
    {
        IsSolved = true;
        foreach (var rend in AllInstances)
            rend.color = new Color(1, 1, 1, rend.color.a);
    }
}
