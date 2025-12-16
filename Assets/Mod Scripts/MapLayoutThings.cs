using KModkit;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Rnd = UnityEngine.Random;
using UnityEngine;

namespace AdventurePlan
{
    // I'm not scaling this, so programming like this is okay. Maybe use an interface if I want to scale later.

    public enum CellType
    {
        Blank,
        Treasure,
        Tent,
        Hazard
    }

    public enum HazardType
    {
        Hot,
        Difficult,
        Flooded,
        Thunderous
    }

    public class TraversalCost
    {
        public int HPCost { get; private set; }
        public int StaminaCost { get; private set; }

        public TraversalCost(int hpCost, int staminaCost)
        {
            HPCost = hpCost;
            StaminaCost = staminaCost;
        }

        public static TraversalCost operator +(TraversalCost a, TraversalCost b) => new TraversalCost(a.HPCost + b.HPCost, a.StaminaCost + b.StaminaCost);
        public static TraversalCost operator -(TraversalCost a, TraversalCost b) => new TraversalCost(a.HPCost - b.HPCost, a.StaminaCost - b.StaminaCost);
        public static TraversalCost operator +(TraversalCost a, int b) => new TraversalCost(a.HPCost + b, a.StaminaCost + b);
        public static TraversalCost operator -(TraversalCost a, int b) => new TraversalCost(a.HPCost - b, a.StaminaCost - b);
        public static TraversalCost operator *(TraversalCost a, int b) => new TraversalCost(a.HPCost * b, a.StaminaCost * b);
        public static bool operator <=(TraversalCost a, TraversalCost b) => a.HPCost <= b.HPCost && a.StaminaCost <= b.StaminaCost;
        public static bool operator >=(TraversalCost a, TraversalCost b) => a.HPCost >= b.HPCost && a.StaminaCost >= b.StaminaCost;

        public bool IsCheaperThan(TraversalCost otherCost)
        {
            return HPCost < otherCost.HPCost || StaminaCost < otherCost.StaminaCost;
        }

        public bool Equals(TraversalCost otherCost)
        {
            return HPCost == otherCost.HPCost && StaminaCost == otherCost.StaminaCost;
        }

        public override string ToString()
        {
            return "(" + HPCost + ", " + StaminaCost + ")";
        }
    }

    public class MapCell
    {
        public CellType Type { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public TraversalCost Cost { get; protected set; }

        public MapCell(CellType type, int x, int y, KMBombInfo bomb)
        {
            Type = type;
            X = x;
            Y = y;
            Cost = new TraversalCost(1, 1);
        }

        public virtual TraversalCost GetTraversalCost(KMBombInfo bomb) => Cost;

        public virtual string GetGridSymbol()
        {
            switch (Type)
            {
                case CellType.Blank: return " . ";
                case CellType.Hazard: return "haz";
                case CellType.Tent: return "[∆]";
                case CellType.Treasure: return " # ";
                default: return "???";
            }
        }
    }

    public class HazardMapCell : MapCell
    {
        public HazardType TypeOfHazard { get; private set; }

        public HazardMapCell(HazardType typeOfHazard, int x, int y, KMBombInfo bomb) : base(CellType.Hazard, x, y, bomb)
        {
            TypeOfHazard = typeOfHazard;
            Cost = GetTraversalCost(bomb);
        }

        public override TraversalCost GetTraversalCost(KMBombInfo bomb)
        {
            switch (TypeOfHazard)
            {
                case HazardType.Hot:
                    return new TraversalCost(3 + (bomb.GetBatteryCount() > 3 ? 1 : 0), 1);
                case HazardType.Difficult:
                    return new TraversalCost(1, 3 + (bomb.GetPortCount() > 4 ? 1 : 0));
                case HazardType.Flooded:
                    return new TraversalCost(2, 2 + (bomb.GetSerialNumberLetters().Any(x => x == 'W' || x == 'T' || x == 'R') ? 1 : 0));
                case HazardType.Thunderous:
                    return new TraversalCost(1 + (bomb.GetOnIndicators().Count() > 2 ? 4 : 0), 1);
                default:
                    return base.GetTraversalCost(bomb);
            }
        }

        public override string GetGridSymbol()
        {
            switch (TypeOfHazard)
            {
                case HazardType.Hot: return "hot";
                case HazardType.Difficult: return "dif";
                case HazardType.Flooded: return "flo";
                case HazardType.Thunderous: return "thu";
                default: return "???";
            }
        }
    }

    public class GameState
    {
        public int X;
        public int Y;
        public List<int> Path;
        public TraversalCost Cost;

        public GameState(int x, int y, List<int> path, TraversalCost cost)
        {
            X = x;
            Y = y;
            Path = path;
            Cost = cost;
        }

        public override string ToString()
        {
            return "(" + X + ", " + Y + ") " + Path.Join(", ") + " spoons " + Cost.ToString();
        }
    }

    public class MapLayout
    {
        public MapCell[,] AllCells { get; private set; }
        public int Size { get; private set; }

        public MapLayout(int size, KMBombInfo bomb)
        {
            Size = size;
            GenerateGrid(size, bomb);
        }

        public string GetLoggedGrid()
        {
            var log = "";
            for (int i = 0; i < Size; i++)
            {
                for (int j = 0; j < Size; j++)
                {
                    log += AllCells[j, i].GetGridSymbol();
                    if (j < Size - 1)
                        log += " ";
                }
                log += "\n";
            }
            return log;
        }

        private void GenerateGrid(int size, KMBombInfo bomb)
        {
            AllCells = new MapCell[size, size];
            AllCells[size / 2, size / 2] = new MapCell(CellType.Tent, size / 2, size / 2, bomb);

            var edgeCells = new List<int>();
            edgeCells.AddRange(Enumerable.Range(0, size));
            for (int i = (2 * size) - 1; i < (size * size); i += size)
                edgeCells.Add(i);
            edgeCells.AddRange(Enumerable.Range((size * size) - size + 1, size - 2).Reverse());
            for (int i = (size * size) - size; i > size - 1; i -= size)
                edgeCells.Add(i);

            for (int i = 0; i < 5; i++)
            {
                var candidate = edgeCells.Where(x => x > -1).PickRandom();
                var candidateIx = edgeCells.IndexOf(candidate);
                edgeCells[(candidateIx + edgeCells.Count - 2) % edgeCells.Count] = -1;
                edgeCells[(candidateIx + edgeCells.Count - 1) % edgeCells.Count] = -1;
                edgeCells[candidateIx] = -1;
                edgeCells[(candidateIx + 1) % edgeCells.Count] = -1;
                edgeCells[(candidateIx + 2) % edgeCells.Count] = -1;
                AllCells[candidate % size, candidate / size] = new MapCell(CellType.Treasure, candidate % size, candidate / size, bomb);
            }

            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                    if (AllCells[i, j] == null)
                    {
                        if (Rnd.Range(0, 3) > 0)
                            AllCells[i, j] = new HazardMapCell(GetRandomHazard(), i, j, bomb);
                        else AllCells[i, j] = new MapCell(CellType.Blank, i, j, bomb);
                    }
        }

        public static HazardType GetRandomHazard()
        {
            return new[] {
                HazardType.Hot,
                HazardType.Hot,
                HazardType.Difficult,
                HazardType.Difficult,
                HazardType.Flooded,
                HazardType.Thunderous
            }.PickRandom();
        }

        public List<GameState> GetShortestPaths(int treasureIx)
        {
            int currentX = Size / 2;
            int currentY = Size / 2;
            int endingLocationX = -1;
            int endingLocationY = -1;

            List<TraversalCost>[,] movementCosts = new List<TraversalCost>[Size, Size];

            int noOfTreasuresFound = 0;
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                {
                    movementCosts[i, j] = new List<TraversalCost>();
                    if (AllCells[i, j].Type == CellType.Treasure) noOfTreasuresFound++;
                    if (noOfTreasuresFound - 1 == treasureIx)
                    {
                        endingLocationX = i;
                        endingLocationY = j;
                        noOfTreasuresFound = -999999;
                    }
                }

            movementCosts[currentX, currentY].Add(new TraversalCost(0, 0));

            var allStates = new Queue<GameState>();
            allStates.Enqueue(new GameState(currentX, currentY, new List<int>(), new TraversalCost(0, 0)));
            var endStates = new List<GameState>();

            int timesRun = 0;
            while (allStates.Count > 0 && timesRun < 1000)
            {
                timesRun++;
                if (timesRun >= 1000)
                {
                    throw new System.Exception("djikstra");
                }
                var state = allStates.Dequeue();
                if (state.X == endingLocationX && state.Y == endingLocationY)
                {
                    endStates.Add(state);
                    continue;
                }

                for (int i = 0; i < 4; i++)
                {
                    var newX = state.X;
                    var newY = state.Y;
                    switch (i)
                    {
                        case 0:
                            if (newY == 0) continue;
                            newY--;
                            break;
                        case 1:
                            if (newX == 0) continue;
                            newX--;
                            break;
                        case 2:
                            if (newY == Size - 1) continue;
                            newY++;
                            break;
                        case 3:
                            if (newX == Size - 1) continue;
                            newX++;
                            break;
                        default:
                            throw new System.Exception("sod off this is so broken oml");
                    }

                    if (AllCells[newX, newY].Type == CellType.Treasure && (newX != endingLocationX || newY != endingLocationY)) continue;

                    var newCost = state.Cost + AllCells[newX, newY].Cost;
                    var newMovementCosts = new List<TraversalCost>();

                    var isGoodA = true;
                    for (int j = 0; j < movementCosts[newX, newY].Count; j++)
                    {
                        if (newCost.Equals(movementCosts[newX, newY][j])) continue;

                        if (!newCost.IsCheaperThan(movementCosts[newX, newY][j]))
                        {
                            isGoodA = false;
                            break;
                        }

                        if (movementCosts[newX, newY][j].IsCheaperThan(newCost))
                            newMovementCosts.Add(movementCosts[newX, newY][j]);
                    }
                    if (isGoodA)
                    {
                        newMovementCosts.Add(newCost);
                        movementCosts[newX, newY] = newMovementCosts;
                        allStates.Enqueue(new GameState(newX, newY, state.Path.Concat(new[] { i }).ToList(), newCost));
                    }
                }
            }

            var finalEndStates = new List<GameState>();

            foreach (var state in endStates)
            {
                var newStates = new List<GameState>();

                var isGoodB = true;
                for (int i = 0; i < finalEndStates.Count; i++)
                {
                    if (state.Cost.Equals(finalEndStates[i].Cost)) continue;

                    if (!state.Cost.IsCheaperThan(finalEndStates[i].Cost))
                    {
                        isGoodB = false;
                        break;
                    }

                    if (finalEndStates[i].Cost.IsCheaperThan(state.Cost))
                        newStates.Add(finalEndStates[i]);
                }
                if (isGoodB)
                {
                    newStates.Add(state);
                    finalEndStates = newStates;
                }
            }

            return finalEndStates;
        }
    }
}
