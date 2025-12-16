using AdventurePlan;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Rnd = UnityEngine.Random;

public class PartyMenuManager : MonoBehaviour
{
    public static readonly string[] SlimeNames = new[] { "you", "red", "green", "blue", "stoneskin", "speedy", "wee", "golden" };

    public KMAudio Audio;
    public KMBombInfo Bomb;
    public KMColorblindMode Colourblind;
    public CoolBackgroundManager BackgroundManager;
    public Image BackgroundMask;

    public GameObject MostThings;
    public GameObject SolvedThings;
    public Text SolvedText;
    private static readonly string[] AllSolvedQuips =
    {
        "nicely done!",
        "good job!",
        "you did it!",
        "smashed it!",
        "jolly good!",
        "awesome!",
        "congrats!",
        "impressive!",
        "goodgood!",
        "spectacular!",
        "kudos to you!",
        "stylish!",
        "i'll drink to that!",
        "that's that!",
        "bravo!",
        "way to go!",
        "rock on!",
        "splendid!",
        "good for you!",
        "magnificent!",
        "hooray!",
        "tada!",
        "voilà!",
        "there you go!",
        "radical!",
        "fantastic!",
        "right on!",
        "piece of cake!",
        "huzzah!",
        "nailed it!",
        "job well done!",
        "gg!",
        "victory!"
    };

    public KMSelectable[] LeftSelectables;
    private List<Vector3> LeftSelectableScales = new List<Vector3>();
    public Image[] LeftIcons;
    public Image[] RightIcons;
    public KMSelectable[] RightSelectables;
    private List<Vector3> RightSelectableScales = new List<Vector3>();
    public Sprite[] AllSprites;
    public Sprite[] AllSpritesColourblind;
    public Color[] AllColours;
    public Color[] RightIconColours;
    public Text[] AllCounts;

    public Image[] PartyTemplateIcons;

    private List<List<PartyMember>> AllPartyMembers = new List<List<PartyMember>>();
    private List<List<Image>> AllPartyMemberRends = new List<List<Image>>();
    private List<PartyMember> AvailablePartyMembers = new List<PartyMember>();
    private List<int> InitialPartyMemberCounts = new List<int>();
    private List<int> AvailablePartyMemberCounts = new List<int>();
    private List<List<int>> SolutionPartyMemberCounts = new List<List<int>>();
    private List<List<int>> SolutionPaths = new List<List<int>>();
    private int LastSelectedParty = -1;
    private int SelectedParty = -1;

    public int[] GetExistingParties => Enumerable.Range(0, 5).Where(x => AllPartyMembers[x].Count > 0).ToArray();

    private bool IsSolved;

    public int GetPartyIfItHasStuff()
    {
        var ix = -1;
        if (SelectedParty > -1) ix = SelectedParty;
        if (LastSelectedParty > -1) ix = LastSelectedParty;
        if (ix < 0) return -1;

        if (AllPartyMemberRends[ix].Count == 0) return -1;
        return ix;
    }

    public void Solve()
    {
        Deactivate();
        IsSolved = true;
        MostThings.SetActive(false);
        SolvedThings.SetActive(true);
        BackgroundManager.Solve();
        BackgroundMask.color = new Color(0, 0.75f, 0, 1);
    }

    public List<List<int>>[] GetSolution()
    {
        return new[] { SolutionPaths.ToList(), SolutionPartyMemberCounts.ToList() };
    }

    public TraversalCost GetPartyStats(int ix)
    {
        var costs = AllPartyMembers[ix].Select(x => x.GetAsCost);
        var cost = new TraversalCost(0, 0);
        foreach (var memby in costs)
            cost += memby;
        return cost;
    }

    public bool IsTwitchCommandPossible(string[] members)
    {
        return !Enumerable.Range(0, AvailablePartyMembers.Count).Any(membix => members.Count(x => x == AvailablePartyMembers[membix].ID) > AvailablePartyMemberCounts[membix]);
    }

    public int GetIxOfMemberID(string id)
    {
        var results = Enumerable.Range(0, 5).Where(x => AvailablePartyMembers[x].ID == id);
        if (results.Count() == 0) return -1;
        return results.First();
    }

    private Sprite FindPartyMemberSprite(string id)
    {
        if (Colourblind.ColorblindModeActive)
        return AllSpritesColourblind[Array.IndexOf(SlimeNames, id)];
        else
            return AllSprites[Array.IndexOf(SlimeNames, id)];
    }

    private Color FindPartyMemberColour(string id)
    {
        return AllColours[Array.IndexOf(SlimeNames, id)];
    }

    private void Awake()
    {
        MostThings.SetActive(true);
        SolvedThings.SetActive(false);
        SolvedText.text = "SOLVED\n<size=100>(" + AllSolvedQuips.PickRandom() + ")</size>";

        foreach (var selectable in LeftSelectables)
            LeftSelectableScales.Add(selectable.transform.localScale);
        foreach (var selectable in RightSelectables)
            RightSelectableScales.Add(selectable.transform.localScale);

        foreach (var icon in PartyTemplateIcons)
            icon.gameObject.SetActive(false);

        for (int i = 0; i < 5; i++) { AllPartyMembers.Add(new List<PartyMember>()); AllPartyMemberRends.Add(new List<Image>()); }

        for (int i = 0; i < LeftSelectables.Length; i++)
        {
            int x = i;
            LeftSelectables[x].OnInteract += delegate { PressLeftButton(x); return false; };
        }
        for (int i = 0; i < RightSelectables.Length; i++)
        {
            int x = i;
            RightSelectables[x].OnInteract += delegate { PressRightButton(x); return false; };
        }

        for (int i = 0; i < RightIcons.Length; i++)
            RightIcons[i].color = Color.black;
    }

    public IEnumerator Autosolve()
    {
        for (int i = 0; i < 5; i++)
        {
            if (AllPartyMembers[i].Count > 0)
            {
                while (SelectedParty != i)
                {
                    RightSelectables[i].OnInteract();
                    yield return new WaitForSeconds(0.1f);
                    // I'm doing a while loop here juuuuuuuuust in case an input is missed, for some reason. This came up in testing.
                }
                RightSelectables[i].OnInteract();
                yield return new WaitForSeconds(0.1f);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            while (SelectedParty != i)
            {
                RightSelectables[i].OnInteract();
                yield return new WaitForSeconds(0.1f);
                // Same here.
            }
            for (int j = 0; j < SolutionPartyMemberCounts[i].Count; j++)
                for (int k = 0; k < SolutionPartyMemberCounts[i][j]; k++)
                {
                    LeftSelectables[j].OnInteract();
                    yield return new WaitForSeconds(0.1f);
                }
            yield return new WaitForSeconds(0.1f);
        }
    }

    private void PressLeftButton(int pos)
    {
        if (!IsSolved)
        {
            Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, RightSelectables[pos].transform);
            LeftSelectables[pos].AddInteractionPunch();

            if (SelectedParty == -1 || AvailablePartyMemberCounts[pos] <= 0 || AllPartyMembers[pos].Count >= 10)
            {
                Audio.PlaySoundAtTransform("buzzer", LeftSelectables[pos].transform);
                return;
            }

            Audio.PlaySoundAtTransform("select member", LeftSelectables[pos].transform);

            AvailablePartyMemberCounts[pos]--;
            UpdateCounts();
            AddNewPartyMember(SelectedParty, pos);
        }
    }

    private void PressRightButton(int pos)
    {
        if (!IsSolved)
        {
            RightSelectables[pos].AddInteractionPunch();
            Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonRelease, RightSelectables[pos].transform);

            if (SelectedParty == pos)
            {
                if (AllPartyMemberRends[pos].Count == 0)
                    Audio.PlaySoundAtTransform("buzzer", RightSelectables[pos].transform);
                else
                    Audio.PlaySoundAtTransform("reset", RightSelectables[pos].transform);

                for (int i = 0; i < AvailablePartyMemberCounts.Count; i++)
                    AvailablePartyMemberCounts[i] += AllPartyMembers[pos].Count(x => x.ID == AvailablePartyMembers[i].ID);
                AllPartyMembers[pos] = new List<PartyMember>();
                foreach (var rend in AllPartyMemberRends[pos])
                    Destroy(rend.gameObject);
                AllPartyMemberRends[pos] = new List<Image>();
                UpdateCounts();
            }
            else
                Audio.PlaySoundAtTransform("select party", RightSelectables[pos].transform);

            ChangeCurrentPartySelected(pos);
        }
    }

    public void Activate()
    {
        ChangeCurrentPartySelected(-1);
        for (int i = 0; i < LeftSelectables.Length; i++)
            LeftSelectables[i].transform.localScale = LeftSelectableScales[i];
        for (int i = 0; i < RightSelectables.Length; i++)
            RightSelectables[i].transform.localScale = RightSelectableScales[i];
    }

    public void Deactivate()
    {
        ChangeCurrentPartySelected(-1);
        foreach (var selectable in LeftSelectables)
            selectable.transform.localScale = Vector3.zero;
        foreach (var selectable in RightSelectables)
            selectable.transform.localScale = Vector3.zero;
    }

    private void UpdateLeftIcons()
    {
        for (int i = 0; i < LeftIcons.Length; i++)
        {
            LeftIcons[i].sprite = FindPartyMemberSprite(AvailablePartyMembers[i].ID);
            LeftIcons[i].color = FindPartyMemberColour(AvailablePartyMembers[i].ID);
        }
    }

    private void UpdateCounts()
    {
        for (int i = 0; i < AllCounts.Length; i++)
            AllCounts[i].text = "×" + AvailablePartyMemberCounts[i];
    }

    private void ChangeCurrentPartySelected(int selection)
    {
        LastSelectedParty = SelectedParty;
        SelectedParty = selection;

        for (int i = 0; i < RightIcons.Length; i++)
            RightIcons[i].color = Color.black;
        if (SelectedParty > -1 && SelectedParty < RightIcons.Length) RightIcons[SelectedParty].color = RightIconColours[SelectedParty];
    }

    private PartyMember CreatePartyMember(string id)
    {
        return new PartyMember(id, Bomb);
    }

    private Image AddNewPartyMember(int partyIx, int memberIx)
    {
        PartyTemplateIcons[partyIx].gameObject.SetActive(true);
        var icon = Instantiate(PartyTemplateIcons[partyIx], PartyTemplateIcons[partyIx].transform.parent);
        PartyTemplateIcons[partyIx].gameObject.SetActive(false);

        icon.transform.localPosition = new Vector3(3 * AllPartyMembers[partyIx].Count, (((((AllPartyMembers[partyIx].Count + 1) % 2) * 2) - 1) * 3), 0);    // lololol
        icon.sprite = FindPartyMemberSprite(AvailablePartyMembers[memberIx].ID);
        icon.color = FindPartyMemberColour(AvailablePartyMembers[memberIx].ID);
        AllPartyMembers[partyIx].Add(new PartyMember(AvailablePartyMembers[memberIx]));
        AllPartyMemberRends[partyIx].Add(icon);

        return icon;
    }

    private void ResetSlimeAssignments()
    {
        AvailablePartyMembers = new List<PartyMember>();
        AvailablePartyMembers.Add(CreatePartyMember("you"));
        var allSlimePossibilities = SlimeNames.Skip(1).ToList();
        allSlimePossibilities.Shuffle();
        for (int i = 0; i < 4; i++)
            AvailablePartyMembers.Add(CreatePartyMember(allSlimePossibilities[i]));

        UpdateLeftIcons();
    }

    public void AddMembersByCosts(List<List<GameState>> treasureCosts)
    {
        int h = 0;
        int h2ElectricBoogaloo = 0;
        reset:

        ResetSlimeAssignments();
        h++;
        if (h > 100)
        {
            h = 0;
            h2ElectricBoogaloo++;
            if (h2ElectricBoogaloo > 1000)
                throw new Exception("stinky");
            goto reset;
        }

        var counts = new int[AvailablePartyMembers.Count()];
        SolutionPartyMemberCounts = new List<List<int>>();
        SolutionPaths = new List<List<int>>();
        int playerIx = Rnd.Range(0, 5);

        for (int i = 0; i < 5; i++)
        {
            var combo = FindClosestSum(treasureCosts[i], playerIx == i);
            SolutionPartyMemberCounts.Add(new List<int>());
            for (int j = 0; j < AvailablePartyMembers.Count; j++)
            {
                var count = combo.MemberIDs.Count(x => x == AvailablePartyMembers[j].ID);
                counts[j] += count;
                SolutionPartyMemberCounts[i].Add(count);
            }
            SolutionPaths.Add(combo.Path);
        }

        if (counts.Any(x => x < 1)) goto reset;

        InitialPartyMemberCounts = counts.ToList();
        AvailablePartyMemberCounts = InitialPartyMemberCounts.ToList();
        UpdateCounts();

        BackgroundManager.Run(AvailablePartyMembers.Skip(1).Select(x => FindPartyMemberColour(x.ID)).ToList());
    }

    private class MemberCombination
    {
        public List<string> MemberIDs;
        public List<int> Path;
        public int OffByHP;
        public int OffByStamina;

        public MemberCombination(List<string> memberIDs, List<int> path, int offByHP, int offByStamina)
        {
            MemberIDs = memberIDs;
            Path = path;
            OffByHP = offByHP;
            OffByStamina = offByStamina;
        }

        public void Add(PartyMember member)
        {
            MemberIDs.Add(member.ID);
        }

        public bool IsBetterThan(MemberCombination otherCombo)
        {
            return OffByHP + OffByStamina < otherCombo.OffByHP + otherCombo.OffByStamina;
        }

        public bool IsAsGoodAs(MemberCombination otherCombo)
        {
            return OffByHP + OffByStamina == otherCombo.OffByHP + otherCombo.OffByStamina;
        }
    }

    private MemberCombination FindClosestSum(List<GameState> possibleCosts, bool includePlayer)
    {
        var possibilities = new List<MemberCombination>();
        var newCosts = possibleCosts.Select(x => (x.Cost * 2) + 1).ToArray();

        for (int i = 0; i < newCosts.Length; i++)
        {
            var currentSelected = new Stack<int>();
            int nextPotentialSelection = 1;

            while (true)
            {
                var cost = includePlayer ? new PartyMember("you", Bomb).GetAsCost : new TraversalCost(0, 0);
                foreach (var memby in currentSelected)
                    cost += AvailablePartyMembers[memby].GetAsCost;

                if (currentSelected.Count < 10)
                {
                    if (cost.IsCheaperThan(newCosts[i]))
                    {
                        currentSelected.Push(nextPotentialSelection);
                        continue;
                    }

                    possibilities.Add(new MemberCombination(currentSelected.Select(x => AvailablePartyMembers[x].ID).ToList(), possibleCosts[i].Path,
                        cost.HPCost - newCosts[i].HPCost, cost.StaminaCost - newCosts[i].StaminaCost));
                }

                bool isGoodA = true;
                do
                {
                    if (currentSelected.Count == 0) { isGoodA = false; break; }
                    nextPotentialSelection = currentSelected.Pop() + 1;
                }
                while (nextPotentialSelection >= AvailablePartyMembers.Count);
                if (!isGoodA) break;
            }
        }

        var finalPossibilities = new List<MemberCombination>();

        foreach (var combo in possibilities)
        {
            var newCombos = new List<MemberCombination>();

            var isGoodB = true;
            for (int i = 0; i < finalPossibilities.Count; i++)
            {
                if (combo.IsAsGoodAs(finalPossibilities[i]))
                {
                    newCombos.Add(finalPossibilities[i]);
                    continue;
                }

                else if (!combo.IsBetterThan(finalPossibilities[i]))
                {
                    isGoodB = false;
                    break;
                }
            }
            if (isGoodB)
            {
                newCombos.Add(combo);
                finalPossibilities = newCombos.ToList();
            }
        }

        var final = finalPossibilities.PickRandom();
        if (includePlayer)
            final.Add(new PartyMember("you", Bomb));

        return final;
    }

    public void LogEverything(int _moduleID)
    {
        Debug.LogFormat("[Adventure Plan #{0}] The four slimes you have available are {1}.", _moduleID, AvailablePartyMembers.Skip(1).Select(x => x.ID).Join(", "));

        Debug.LogFormat("[Adventure Plan #{0}] You have {1} HP and {2} stamina.", _moduleID, AvailablePartyMembers[0].HP, AvailablePartyMembers[0].Stamina);

        for (int i = 1; i < 5; i++)
            Debug.LogFormat("[Adventure Plan #{0}] All {1} slimes have {2} HP and {3} stamina.", _moduleID, AvailablePartyMembers[i].ID, AvailablePartyMembers[i].HP, AvailablePartyMembers[i].Stamina);

        Debug.LogFormat("[Adventure Plan #{0}] Here is one possible solution.", _moduleID);

        for (int i = 0; i < 5; i++)
        {
            var slimeCountLinq = Enumerable.Range(1, 4).Where(x => SolutionPartyMemberCounts[i][x] > 0)
                    .Select(x => SolutionPartyMemberCounts[i][x] + " " + AvailablePartyMembers[x].ID + " slime" + (SolutionPartyMemberCounts[i][x] == 1 ? "" : "s")).ToList();
            if (SolutionPartyMemberCounts[i][0] > 0) slimeCountLinq.Insert(0, "you");

            string partyList = "";
            if (slimeCountLinq.Count == 1)
                partyList = slimeCountLinq.First();
            else
            {
                partyList += slimeCountLinq.Take(slimeCountLinq.Count - 1).Join(", ");
                partyList += " and " + slimeCountLinq.Last();
            }

            Debug.LogFormat("[Adventure Plan #{0}] Party {1} consists of {2}.", _moduleID, "ABCDE"[i], partyList);
            Debug.LogFormat("[Adventure Plan #{0}] Party {1} can collect a treasure by moving {2}.", _moduleID, "ABCDE"[i],
                SolutionPaths[i].Select(x => new[] { "up", "left", "down", "right" }[x]).Join(", "));
        }
    }
}
