using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;
using AdventurePlan;

public class AdventurePlanScript : MonoBehaviour
{
    static int _moduleIdCounter = 1;
    int _moduleID = 0;

    public KMBombModule Module;
    public KMBombInfo Bomb;
    public KMAudio Audio;
    public KMSelectable SubmitButton;
    public KMSelectable TransitionButton;
    public Map Map;
    public SpriteRenderer TransitionButtonArrow;
    public PartyMenuManager PartyMenuManager;
    public Sprite NormalTrophy;
    public Sprite SecretTrophy;

    private Vector3 SubmitButtonInitPos;
    private Coroutine SubmitButtonAnimCoroutine;
    private Vector3 TransitionButtonInitPos;
    private Coroutine TransitionButtonAnimCoroutine;

    private bool IsSolved;
    private bool IsRunningMap;
    private bool IsMapOnModule = true;

    void Awake()
    {
        _moduleID = _moduleIdCounter++;

        SubmitButtonInitPos = SubmitButton.transform.localPosition;
        TransitionButtonInitPos = TransitionButton.transform.localPosition;

        SubmitButton.OnInteract += delegate { SubmitButtonPress(); return false; };
        TransitionButton.OnInteract += delegate { TransitionButtonPress(); return false; };

        Map.OnGenerationDone += delegate
        {
            Map.LogGrid(_moduleID);
            PartyMenuManager.LogEverything(_moduleID);
        };
    }

    void Start()
    {
        PartyMenuManager.Deactivate();
    }

    private void SubmitButtonPress()
    {
        Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, SubmitButton.transform);
        SubmitButton.AddInteractionPunch();
        if (SubmitButtonAnimCoroutine != null)
            StopCoroutine(SubmitButtonAnimCoroutine);
        SubmitButtonAnimCoroutine = StartCoroutine(SubmitButtonAnim());

        if (!IsSolved && !IsRunningMap)
        {
            if (Map.CheckAnswer(_moduleID))
                Solve();
            else
                Strike();
        }
    }

    private void TransitionButtonPress()
    {
        Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, SubmitButton.transform);
        TransitionButton.AddInteractionPunch();
        if (TransitionButtonAnimCoroutine != null)
            StopCoroutine(TransitionButtonAnimCoroutine);
        TransitionButtonAnimCoroutine = StartCoroutine(TransitionButtonAnim());

        if (!IsSolved && !IsRunningMap)
        {
            IsRunningMap = true;
            IsMapOnModule = !IsMapOnModule;
            if (IsMapOnModule) PartyMenuManager.Deactivate();
            else Map.Deactivate();
            StartCoroutine(RunMap());
            StartCoroutine(TransitionButtonArrowAnim());
        }
    }

    private IEnumerator RunMap()
    {
        if (IsMapOnModule) yield return StartCoroutine(Map.ScrollOut());
        else yield return StartCoroutine(Map.ScrollIn());
        if (IsMapOnModule) Map.Activate();
        IsRunningMap = false;
    }

    private IEnumerator SubmitButtonAnim(float duration = 0.075f, float depression = 0.004f)
    {
        SubmitButton.transform.localPosition = SubmitButtonInitPos;
        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            SubmitButton.transform.localPosition = SubmitButtonInitPos - (Vector3.up * Mathf.Lerp(0, 1, timer / duration) * depression);
        }
        SubmitButton.transform.localPosition = SubmitButtonInitPos - (Vector3.up * depression);
        timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            SubmitButton.transform.localPosition = SubmitButtonInitPos - (Vector3.up * Mathf.Lerp(1, 0, timer / duration) * depression);
        }
        SubmitButton.transform.localPosition = SubmitButtonInitPos;
    }

    private IEnumerator TransitionButtonAnim(float duration = 0.075f, float depression = 0.0014f)
    {
        TransitionButton.transform.localPosition = TransitionButtonInitPos;
        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            TransitionButton.transform.localPosition = TransitionButtonInitPos - (Vector3.up * Mathf.Lerp(0, 1, timer / duration) * depression);
        }
        TransitionButton.transform.localPosition = TransitionButtonInitPos - (Vector3.up * depression);
        timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            TransitionButton.transform.localPosition = TransitionButtonInitPos - (Vector3.up * Mathf.Lerp(1, 0, timer / duration) * depression);
        }
        TransitionButton.transform.localPosition = TransitionButtonInitPos;
    }

    private IEnumerator TransitionButtonArrowAnim(float duration = 0.25f)
    {
        yield return new WaitForSeconds(0.3f);
        TransitionButtonArrow.transform.localEulerAngles = (IsMapOnModule ? new Vector3(1, 0, 1) : Vector3.right) * 180;

        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            TransitionButtonArrow.transform.localEulerAngles = new Vector3(1, 0, Mathf.Lerp(IsMapOnModule ? 1 : 0, IsMapOnModule ? 0 : 1, timer / duration)) * 180;
        }

        TransitionButtonArrow.transform.localEulerAngles = (IsMapOnModule ? Vector3.right : new Vector3(1, 0, 1)) * 180;
        if (!IsMapOnModule) PartyMenuManager.Activate();
    }

    /*private IEnumerator TransitionButtonArrowFadeOut(float duration = 0.4f)
    {
        TransitionButtonArrow.color = Color.white;

        float timer = 0;
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            TransitionButtonArrow.color = Color.Lerp(Color.white, new Color(1, 1, 1, 0), timer / duration);
        }

        TransitionButtonArrow.color = Color.clear;
    }*/

    private void Strike()
    {
        Module.HandleStrike();
    }

    private void Solve()
    {
        Audio.PlaySoundAtTransform("solve", SubmitButton.transform);
        Module.HandlePass();
        IsSolved = true;

        Map.Solve();
        PartyMenuManager.Solve();

        if (IsMapOnModule)
        {
            IsRunningMap = true;
            IsMapOnModule = !IsMapOnModule;
            StartCoroutine(RunMap());
        }
        TransitionButtonArrow.transform.localEulerAngles = Vector3.right * 180;
        if (Rnd.Range(0, 20) == 0)
        {
            TransitionButtonArrow.transform.localScale /= 2;
            TransitionButtonArrow.sprite = SecretTrophy;
        }
        else TransitionButtonArrow.sprite = NormalTrophy;
    }

#pragma warning disable 414
    private string TwitchHelpMessage = "Use '!{0} toggle' to hide/show the map. Use '!{0} e4 f4 f3 g3' to toggle all listed cells. Use '!{0} party c' to select Party C (either on the bottom-right screen or the party assignment screen). Use 'partyclear' instead to double-click the party. Use '!{0} select you stoneskin wee golden' to select the icons on the left, when the map is hidden. Use '!{0} submit' to press the SUBMIT button.";
#pragma warning restore 414

    IEnumerator ProcessTwitchCommand(string command)
    {
        command = command.ToLowerInvariant();
        if (command == "toggle")
        {
            yield return null;
            yield return new WaitUntil(() => !IsRunningMap);
            TransitionButton.OnInteract();
            yield break;
        }
        else if (command == "submit")
        {
            yield return null;
            yield return new WaitUntil(() => !IsRunningMap);
            SubmitButton.OnInteract();
            yield break;
        }

        var commandArray = command.Split(' ');
        var parties = "abcde";

        if (commandArray[0] == "party" && commandArray.Length == 2 && commandArray[1].Length == 1 && parties.Contains(commandArray[1]))
        {
            if (IsMapOnModule)
            {
                if (Map.GetCurrentParty() > -1)
                {
                    if (Map.PartyMenuManager.GetExistingParties.Contains(parties.IndexOf(commandArray[1])))
                    {
                        yield return null;
                        yield return new WaitUntil(() => !IsRunningMap);
                        while (Map.GetCurrentParty() != parties.IndexOf(commandArray[1]))
                        {
                            Map.PartyScreen.Selectable.OnInteract();
                            yield return new WaitForSeconds(0.15f);
                        }
                        yield break;
                    }
                    else
                    {
                        yield return "sendtochaterror I can't cycle to that party — it doesn't have any members yet!";
                        yield break;
                    }
                }
                else
                {
                    yield return "sendtochaterror I can't cycle to that party — no parties have been assigned yet!";
                    yield break;
                }
            }
            else
            {
                yield return null;
                yield return new WaitUntil(() => !IsRunningMap);
                PartyMenuManager.RightSelectables[parties.IndexOf(commandArray[1])].OnInteract();
                yield break;
            }
        }
        else if (commandArray[0] == "partyclear" && commandArray.Length == 2 && commandArray[1].Length == 1 && parties.Contains(commandArray[1]))
        {
            if (!IsMapOnModule)
            {
                yield return null;
                yield return new WaitUntil(() => !IsRunningMap);
                PartyMenuManager.RightSelectables[parties.IndexOf(commandArray[1])].OnInteract();
                yield return new WaitForSeconds(0.1f);
                PartyMenuManager.RightSelectables[parties.IndexOf(commandArray[1])].OnInteract();
                yield break;
            }
            else
            {
                yield return "sendtochaterror Invalid command.";
                yield break;
            }
        }
        else if (commandArray[0] == "select" && commandArray.Length > 1)
        {
            if (!IsMapOnModule)
            {
                for (int i = 1; i < commandArray.Length; i++)
                    if (!PartyMenuManager.SlimeNames.Contains(commandArray[i]))
                    {
                        yield return "sendtochaterror Invalid command.";
                        yield break;
                    }

                if (!PartyMenuManager.IsTwitchCommandPossible(commandArray.Skip(1).ToArray()))
                {
                    yield return "sendtochaterror You don't have enough resources to do that!";
                    yield break;
                }

                yield return null;
                for (int i = 1; i < commandArray.Length; i++)
                {
                    PartyMenuManager.LeftSelectables[PartyMenuManager.GetIxOfMemberID(commandArray[i])].OnInteract();
                    yield return new WaitForSeconds(0.15f);
                }
                yield break;
            }
            else
            {
                yield return "sendtochaterror I can't do that in this state — send '!{0} toggle' first!";
                yield break;
            }
        }
        else if (commandArray.Length > 0)
        {
            if (IsMapOnModule)
            {
                var cols = "abcdefg";
                var rows = "1234567";

                for (int i = 0; i < commandArray.Length; i++)
                    if (commandArray[i].Length != 2 || !cols.Contains(commandArray[i][0]) || !rows.Contains(commandArray[i][1]))
                    {
                        yield return "sendtochaterror Invalid command.";
                        yield break;
                    }

                if (Map.GetCurrentParty() <= -1)
                {
                    yield return "sendtochaterror I can't create a route — no parties have been assigned yet!";
                    yield break;
                }

                for (int i = 0; i < commandArray.Length; i++)
                    if (commandArray[i] == "d4")
                    {
                        yield return "sendtochaterror You can't select cell D4!";
                        yield break;
                    }

                yield return null;
                for (int i = 0; i < commandArray.Length; i++)
                {
                    Map.GridLocationSelectables[(rows.IndexOf(commandArray[i][1]) * 7) + cols.IndexOf(commandArray[i][0])].OnInteract();
                    yield return new WaitForSeconds(0.15f);
                }
            }
            else
            {
                yield return "sendtochaterror I can't do that in this state — send '!{0} toggle' first!";
                yield break;
            }
        }
        else
        {
            yield return "sendtochaterror Invalid command.";
            yield break;
        }
    }

    IEnumerator TwitchHandleForcedSolve()
    {
        yield return null;

        var solution = PartyMenuManager.GetSolution();

        if (IsMapOnModule)
        {
            while (IsRunningMap) yield return null;
            TransitionButton.OnInteract();
        }

        while (IsRunningMap) yield return null;
        yield return PartyMenuManager.Autosolve();

        TransitionButton.OnInteract();
        while (IsRunningMap) yield return null;

        yield return Map.Autosolve(solution[0]);

        SubmitButton.OnInteract();
    }
}
