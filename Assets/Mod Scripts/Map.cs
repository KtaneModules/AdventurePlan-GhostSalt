using AdventurePlan;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Rnd = UnityEngine.Random;

public class Map : MonoBehaviour
{
    public KMAudio Audio;
    public KMBombInfo Bomb;
    public GameObject RowTemplate;
    public GameObject ColumnTemplate;
    public Image IconTemplate;
    public Sprite[] AllIcons;
    public GameObject MaskA;
    public GameObject MaskB;
    public MeshRenderer Scroll;

    public int GridDims = 7;
    public float GridMaxLocation;
    public float IconMaxLocation;
    public float MaskMaxLocation;
    public float EndScrollScale;

    public GameObject[] GridCircles;
    private List<bool[]> SelectedSpots = new List<bool[]>();
    private int LastPlayedCircleSound = -1;

    public KMSelectable[] GridLocationSelectables;
    private List<Vector3> GridLocationSelectableScales = new List<Vector3>();
    public KMSelectable PartySelectable;
    public Sprite[] AllPartyLetterSprites;
    private int OrdinalOfExistingParties;
    public PartyScreenManager PartyScreen;
    public PartyMenuManager PartyMenuManager;

    private List<GameObject> AllRows = new List<GameObject>();
    private List<GameObject> AllColumns = new List<GameObject>();
    private List<Image> AllIconRends = new List<Image>();

    private MapLayout MapLayout;

    private Vector3 ScrollInitPosition;
    private Vector3 ScrollInitScale;
    private Color ScrollInitColour;

    private bool IsSolved;

    public void Solve()
    {
        Deactivate();
        IsSolved = true;
    }

    public int GetCurrentParty()
    {
        if (PartyMenuManager.GetExistingParties.Length == 0) return -1;
        else return PartyMenuManager.GetExistingParties[OrdinalOfExistingParties];
    }

    public List<int> GetIsPathValid(bool[] pathAsBoolsOriginal)
    {
        var pathAsBools = pathAsBoolsOriginal.ToArray();
        var path = new List<int>() { (GridDims * GridDims) / 2 };

        while (pathAsBools.Any(x => x))
        {
            bool up = path.Last() / GridDims > 0 && pathAsBools[path.Last() - GridDims];
            bool down = path.Last() / GridDims < GridDims - 1 && pathAsBools[path.Last() + GridDims];
            bool left = path.Last() % GridDims > 0 && pathAsBools[path.Last() - 1];
            bool right = path.Last() % GridDims < GridDims - 1 && pathAsBools[path.Last() + 1];

            if (new[] { up, down, left, right }.Count(x => x) != 1) return null;

            if (up) path.Add(path.Last() - GridDims);
            else if (down) path.Add(path.Last() + GridDims);
            else if (left) path.Add(path.Last() - 1);
            else path.Add(path.Last() + 1);

            pathAsBools[path.Last()] = false;
        }

        return path;
    }

    public bool CheckAnswer(int _moduleID)
    {
        if (PartyMenuManager.GetExistingParties.Length < 5)
        {
            Debug.LogFormat("[Adventure Plan #{0}] You submitted your answer when fewer than 5 parties were assigned. Strike!", _moduleID);
            return false;
        }
        for (int i = 0; i < 5; i++)
            if (GetIsPathValid(SelectedSpots[i]) == null)
            {
                Debug.LogFormat("[Adventure Plan #{0}] Party {1} was assigned an invalid route. Strike!", _moduleID, "ABCDE"[i]);
                return false;
            }

        var collectedTreasures = new List<int>();

        for (int i = 0; i < 5; i++)
        {
            var path = GetIsPathValid(SelectedSpots[i]);
            var treasures = path.Where(x => MapLayout.AllCells[x % 7, x / 7].Type == CellType.Treasure);

            if (treasures.Count() != 1)
            {
                Debug.LogFormat("[Adventure Plan #{0}] Party {1} was assigned a route with {2} treasures on it. Strike!", _moduleID, "ABCDE"[i], treasures.Count());
                return false;
            }

            if (collectedTreasures.Contains(treasures.First()))
            {
                Debug.LogFormat("[Adventure Plan #{0}] Party {1} was assigned a route to collect a treasure that Party {2} already collected. Strike!", _moduleID, "ABCDE"[i],
                    "ABCDE"[collectedTreasures.IndexOf(treasures.First())]);
                return false;
            }
            collectedTreasures.Add(treasures.First());

            var cost = new TraversalCost(0, 0);
            foreach (var cell in path)
                cost += MapLayout.AllCells[cell % 7, cell / 7].Cost;
            cost *= 2;

            // Compensate for the start and end!! This was the cause of bug, not knapsack
            cost -= MapLayout.AllCells[path.First() % 7, path.First() / 7].Cost;
            cost -= MapLayout.AllCells[path.Last() % 7, path.Last() / 7].Cost;

            if (cost >= PartyMenuManager.GetPartyStats(i))
            {
                Debug.LogFormat("[Adventure Plan #{0}] Party {1} was assigned a route that would cost {2} HP and {3} stamina, however they have {4} HP and {5} stamina in total, which isn't enough. Strike!",
                    _moduleID, "ABCDE"[i], cost.HPCost, cost.StaminaCost, PartyMenuManager.GetPartyStats(i).HPCost, PartyMenuManager.GetPartyStats(i).StaminaCost);
                return false;
            }
        }

        Debug.LogFormat("[Adventure Plan #{0}] Parties and routes were assigned, so that each party collects 1 treasure, all treasures are collected and all parties have enough HP and stamina for their routes. Module solved!", _moduleID);
        return true;
    }

    private Sprite FindIconOfCell(MapCell cell)
    {
        var name = GetNameOfCellType(cell);
        if (name == "") return null;
        var results = AllIcons.Where(x => x.name == name);
        if (results.Count() > 0) return results.First();
        return null;
    }

    private string GetNameOfCellType(MapCell cell)
    {
        switch (cell.Type)
        {
            case CellType.Tent: return "tent";
            case CellType.Treasure: return "treasure " + Rnd.Range(1, 4);
            case CellType.Hazard:
                switch (((HazardMapCell)cell).TypeOfHazard)
                {
                    case HazardType.Hot: return "hot";
                    case HazardType.Difficult: return "difficult";
                    case HazardType.Flooded: return "flooded";
                    case HazardType.Thunderous: return "thunderous";
                    default: return "";
                }
            default: return "blank";
        }
    }

    void Start()
    {
        foreach (var selectable in GridLocationSelectables)
            GridLocationSelectableScales.Add(selectable.transform.localScale);

        for (int i = 0; i < 5; i++) SelectedSpots.Add(new bool[GridCircles.Length]);
        for (int i = 0; i < GridCircles.Length; i++) SetCircleActive(i, false);

        for (int i = 0; i < GridLocationSelectables.Length; i++)
        {
            int x = i;
            GridLocationSelectables[x].OnInteract += delegate { LocationSelect(x); return false; };
        }

        RowTemplate.SetActive(false);
        ColumnTemplate.SetActive(false);
        IconTemplate.gameObject.SetActive(false);

        PartySelectable.OnInteract += delegate { PartySelect(); return false; };

        for (int i = 0; i < GridDims + 1; i++)
        {
            AllRows.Add(CreateRow(i));
            AllColumns.Add(CreateColumn(i));
        }

        ScrollInitPosition = Scroll.transform.localPosition;
        ScrollInitScale = Scroll.transform.localScale;
        ScrollInitColour = Scroll.material.color;

        MapLayout = new MapLayout(GridDims, Bomb);
        var treasureCosts = new List<List<GameState>>();
        for (int i = 0; i < 5; i++)
            treasureCosts.Add(MapLayout.GetShortestPaths(i));
        PartyMenuManager.AddMembersByCosts(treasureCosts);

        SpawnAllIcons();

        OnGenerationDone?.Invoke();
    }

    public event Action OnGenerationDone;

    public IEnumerator Autosolve(List<List<int>> solution)
    {
        for (int i = 0; i < 5; i++)
        {
            for (int j = 0; j < SelectedSpots[OrdinalOfExistingParties].Length; j++)
                if (SelectedSpots[OrdinalOfExistingParties][j])
                {
                    GridLocationSelectables[j].OnInteract();
                    yield return new WaitForSeconds(0.05f);
                }

            var prevCircle = ((GridDims / 2) * GridDims) + (GridDims / 2);
            for (int j = 0; j < solution[OrdinalOfExistingParties].Count; j++)
            {
                switch (solution[OrdinalOfExistingParties][j])
                {
                    case 0:
                        prevCircle -= GridDims;
                        break;
                    case 1:
                        prevCircle--;
                        break;
                    case 2:
                        prevCircle += GridDims;
                        break;
                    default:
                        prevCircle++;
                        break;
                }
                GridLocationSelectables[prevCircle].OnInteract();
                yield return new WaitForSeconds(0.15f);
            }

            if (i < 4) PartySelectable.OnInteract();
            yield return new WaitForSeconds(0.2f);
        }
    }

    private void LocationSelect(int pos)
    {
        if (!IsSolved)
        {
            GridLocationSelectables[pos].AddInteractionPunch(0.5f);
            if (PartyMenuManager.GetExistingParties.Length > 0)
            {
                int ix = PartyMenuManager.GetExistingParties[OrdinalOfExistingParties];
                if (!SelectedSpots[ix][pos])
                {
                    LastPlayedCircleSound = Enumerable.Range(1, 4).Where(x => x != LastPlayedCircleSound).PickRandom();
                    Audio.PlaySoundAtTransform("circle " + LastPlayedCircleSound, GridLocationSelectables[pos].transform);
                }
                else
                    Audio.PlaySoundAtTransform("erase", GridLocationSelectables[pos].transform);
                SetCircleActive(pos, !SelectedSpots[ix][pos]);
            }
            else
                Audio.PlaySoundAtTransform("buzzer", GridLocationSelectables[pos].transform);
        }
    }

    private void PartySelect()
    {
        if (!IsSolved)
        {
            PartySelectable.AddInteractionPunch();
            Audio.PlaySoundAtTransform("party window", PartySelectable.transform);
            if (PartyMenuManager.GetExistingParties.Length > 1)
            {
                OrdinalOfExistingParties = (OrdinalOfExistingParties + 1) % PartyMenuManager.GetExistingParties.Length;
                var ix = PartyMenuManager.GetExistingParties[OrdinalOfExistingParties];
                PartyScreen.ChangeIconTo(AllPartyLetterSprites[ix]);

                for (int i = 0; i < SelectedSpots[ix].Length; i++)
                    DisplayCircle(i, SelectedSpots[ix][i]);
            }
        }
    }

    private void SetCircleActive(int pos, bool isActive)
    {
        int ix = 0;
        if (PartyMenuManager.GetExistingParties.Length > 0)
            ix = PartyMenuManager.GetExistingParties[OrdinalOfExistingParties];
        SelectedSpots[ix][pos] = isActive;
        DisplayCircle(pos, isActive);
    }

    private void DisplayCircle(int pos, bool isActive)
    {
        GridCircles[pos].SetActive(isActive);
        GridCircles[pos].transform.localEulerAngles = Vector3.forward * Rnd.Range(0, 360);
    }

    private GameObject CreateRow(int pos)
    {
        RowTemplate.SetActive(true);
        GameObject row = Instantiate(RowTemplate, RowTemplate.transform.parent);
        RowTemplate.SetActive(false);
        row.transform.localPosition = Vector3.up * Mathf.Lerp(1, -1, pos / (float)GridDims) * GridMaxLocation;
        return row;
    }

    private GameObject CreateColumn(int pos)
    {
        ColumnTemplate.SetActive(true);
        GameObject column = Instantiate(ColumnTemplate, ColumnTemplate.transform.parent);
        ColumnTemplate.SetActive(false);
        column.transform.localPosition = Vector3.right * Mathf.Lerp(-1, 1, pos / (float)GridDims) * GridMaxLocation;
        return column;
    }

    private Image CreateIcon(MapCell cell, int x, int y)
    {
        IconTemplate.gameObject.SetActive(true);
        var icon = Instantiate(IconTemplate, IconTemplate.transform.parent);
        IconTemplate.gameObject.SetActive(false);
        icon.transform.localPosition = new Vector3(Mathf.Lerp(-1, 1, x / (float)(GridDims - 1)), Mathf.Lerp(1, -1, y / (float)(GridDims - 1)), 0) * IconMaxLocation;
        icon.sprite = FindIconOfCell(cell);
        AllIconRends.Add(icon);
        return icon;
    }

    private void SpawnAllIcons()
    {
        for (int i = 0; i < MapLayout.Size; i++)
            for (int j = 0; j < MapLayout.Size; j++)
                CreateIcon(MapLayout.AllCells[i, j], i, j);
    }

    public void Activate()
    {
        for (int i = 0; i < GridLocationSelectables.Count(); i++)
            GridLocationSelectables[i].transform.localScale = GridLocationSelectableScales[i];
    }

    public void Deactivate()
    {
        foreach (var selectable in GridLocationSelectables)
            selectable.transform.localScale = Vector3.zero;
    }

    public IEnumerator ScrollIn(float duration = 0.5f)
    {
        Audio.PlaySoundAtTransform("scroll roll up", Scroll.transform);
        float distance = 0.13f;
        float timer = 0;
        PartyScreen.Fade(false);
        PartyScreen.Deactivate();

        // Perhaps one day I'll make the scroll rotate too, but the maths of that are too complex for the timeframe I have, so I'll just make the texture plain. Nobody will really care, anyway.
        // For future me: The formula for the angle a circle radius r makes when rolling d units is 180/(pi * r). I think.
        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            Scroll.transform.localPosition = Vector3.Lerp(ScrollInitPosition, ScrollInitPosition + (Vector3.right * distance), Easing.InSine(timer, 0, 1, duration));
            var scale = Easing.InSine(timer, 1, EndScrollScale, duration);
            Scroll.transform.localScale = new Vector3(ScrollInitScale.x * scale, ScrollInitScale.y, ScrollInitScale.z * scale);
            Scroll.transform.localPosition += Vector3.up * (Scroll.transform.localScale.x * (scale - 1) / 2);
            MaskA.transform.localPosition = Vector3.right * Mathf.Lerp(0, MaskMaxLocation, Easing.InSine(timer, 0, 1, duration));
            MaskB.transform.localPosition = Vector3.left * Mathf.Lerp(0, MaskMaxLocation, Easing.InSine(timer, 0, 1, duration));
        }
        Scroll.transform.localPosition = ScrollInitPosition + (Vector3.right * distance) + (Vector3.up * (Scroll.transform.localScale.x * (EndScrollScale - 1) / 2));
        MaskA.transform.localPosition = Vector3.right * MaskMaxLocation;
        MaskB.transform.localPosition = Vector3.left * MaskMaxLocation;

        timer = 0;
        float velocity = (Mathf.PI / (duration * 2f)) * distance;
        Vector3 start = Scroll.transform.localPosition;

        while (timer < duration / 5)
        {
            yield return null;
            timer += Time.deltaTime;
            Scroll.transform.localPosition = start + (Vector3.right * velocity * timer);
            Scroll.material.color = ScrollInitColour * new Color(1, 1, 1, Mathf.Lerp(1, 0, timer / (duration / 5)));
        }
        Scroll.transform.localPosition = start + (Vector3.right * velocity * (duration / 5));
        Scroll.material.color = Color.clear;
    }

    public IEnumerator ScrollOut(float duration = 0.5f)
    {
        Audio.PlaySoundAtTransform("scroll roll out", Scroll.transform);
        float distance = 0.13f;
        float timer = 0;

        var partyIx = PartyMenuManager.GetPartyIfItHasStuff();
        if (partyIx > -1)
        {
            OrdinalOfExistingParties = Array.IndexOf(PartyMenuManager.GetExistingParties, partyIx);
            PartyScreen.ChangeIconTo(AllPartyLetterSprites[partyIx], false);
            for (int i = 0; i < SelectedSpots[partyIx].Length; i++)
                DisplayCircle(i, SelectedSpots[partyIx][i]);
        }
        if (PartyMenuManager.GetExistingParties.Length > 0)
        {
            OrdinalOfExistingParties = Mathf.Min(OrdinalOfExistingParties, PartyMenuManager.GetExistingParties.Length - 1);

            var ix = PartyMenuManager.GetExistingParties[OrdinalOfExistingParties];
            PartyScreen.ChangeIconTo(AllPartyLetterSprites[ix], false);

            for (int i = 0; i < SelectedSpots[ix].Length; i++)
                DisplayCircle(i, SelectedSpots[ix][i]);
        }
        else
        {
            OrdinalOfExistingParties = 0;

            for (int i = 0; i < GridCircles.Length; i++)
                DisplayCircle(i, false);
        }

        PartyScreen.SetExistence(PartyMenuManager.GetExistingParties.Length > 0);
        PartyScreen.Fade(true);

        float velocity = (Mathf.PI / (duration * 2f)) * distance;
        Vector3 start = ScrollInitPosition + (Vector3.right * distance) + (Vector3.right * velocity * (duration / 5));

        while (timer < duration / 5)
        {
            yield return null;
            timer += Time.deltaTime;
            Scroll.transform.localPosition = start - (Vector3.right * velocity * timer);
            Scroll.material.color = ScrollInitColour * new Color(1, 1, 1, Mathf.Lerp(0, 1, timer / (duration / 5)));
        }
        Scroll.transform.localPosition = ScrollInitPosition + (Vector3.right * distance);
        Scroll.material.color = ScrollInitColour;

        timer = 0;

        while (timer < duration)
        {
            yield return null;
            timer += Time.deltaTime;
            Scroll.transform.localPosition = Vector3.Lerp(ScrollInitPosition + (Vector3.right * distance), ScrollInitPosition, Easing.OutSine(timer, 0, 1, duration));
            var scale = Easing.OutSine(timer, EndScrollScale, 1, duration);
            Scroll.transform.localScale = new Vector3(ScrollInitScale.x * scale, ScrollInitScale.y, ScrollInitScale.z * scale);
            Scroll.transform.localPosition += Vector3.up * (Scroll.transform.localScale.x * (scale - 1) / 2);
            MaskA.transform.localPosition = Vector3.right * Mathf.Lerp(MaskMaxLocation, 0, Easing.OutSine(timer, 0, 1, duration));
            MaskB.transform.localPosition = Vector3.left * Mathf.Lerp(MaskMaxLocation, 0, Easing.OutSine(timer, 0, 1, duration));
        }
        Scroll.transform.localPosition = ScrollInitPosition;
        MaskA.transform.localPosition = Vector3.zero;
        MaskB.transform.localPosition = Vector3.zero;
        PartyScreen.Activate();
    }

    public void LogGrid(int _moduleID)
    {
        Debug.LogFormat("[Adventure Plan #{0}] The map is as follows:\n{1}", _moduleID, MapLayout.GetLoggedGrid());
    }
}