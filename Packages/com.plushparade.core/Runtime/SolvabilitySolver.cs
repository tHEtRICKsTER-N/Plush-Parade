using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace PlushParade.Core
{
    /// <summary>
    /// Single scheduled tap inside a solver-verified winning replay.
    /// </summary>
    public readonly struct SolveMove
    {
        /// <summary>Zero-based simulation tick when this box should be tapped.</summary>
        public long Tick { get; }

        /// <summary>Target box identifier to release on <see cref="Tick"/>.</summary>
        public string BoxId { get; }

        public SolveMove(long tick, string boxId)
        {
            Tick = tick;
            BoxId = boxId;
        }

        public override string ToString() => $"{Tick}:{BoxId}";
    }

    /// <summary>
    /// Outcome produced by <see cref="SolvabilitySolver.Solve"/>.
    /// </summary>
    public sealed class SolveResult
    {
        /// <summary>True only when a complete winning replay was found and verified on a fresh session.</summary>
        public bool Solvable { get; }

        /// <summary>True when search stopped at the node or time budget without proving unsolvability.</summary>
        public bool BudgetExhausted { get; }

        /// <summary>Total unique search nodes expanded.</summary>
        public int NodesExplored { get; }

        /// <summary>Tick count at victory, or 0 if not solved.</summary>
        public long TicksToWin { get; }

        /// <summary>Wall-clock duration of the search in milliseconds.</summary>
        public double ElapsedMs { get; }

        /// <summary>Ordered winning tap commands (empty when not solved).</summary>
        public IReadOnlyList<SolveMove> Moves { get; }

        /// <summary>Short human-readable summary suitable for Editor UI display.</summary>
        public string Summary { get; }

        internal SolveResult(bool solvable, bool budgetExhausted, int nodes, long ticks, double ms,
            IReadOnlyList<SolveMove> moves, string summary)
        {
            Solvable = solvable;
            BudgetExhausted = budgetExhausted;
            NodesExplored = nodes;
            TicksToWin = ticks;
            ElapsedMs = ms;
            Moves = moves;
            Summary = summary;
        }
    }

    /// <summary>
    /// Pure-C# bounded best-first solvability checker for <see cref="LevelDefinition"/> boards.
    /// Never mutates external state and verifies every reported solution on a fresh <see cref="GameSession"/>.
    /// </summary>
    public static class SolvabilitySolver
    {
        sealed class Node
        {
            public GameSession Session;
            public Node Parent;
            public SolveMove? Move;
            public bool IsWait;
            public int Score;
            public int Depth;
        }

        /// <summary>
        /// Searches for a legal winning tap sequence without power-ups.
        /// Distinguishes verified solvable, proven unsolvable, and budget-exhausted outcomes.
        /// </summary>
        public static SolveResult Solve(LevelDefinition definition, int maxNodes = 25000, int timeBudgetMs = 2000)
        {
            var sw = Stopwatch.StartNew();
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            var errors = LevelValidator.Validate(definition);
            if (errors.Count > 0)
            {
                return new SolveResult(false, false, 0, 0, sw.Elapsed.TotalMilliseconds, Array.Empty<SolveMove>(),
                    $"Fix validation errors first ({errors[0]}).");
            }

            var rootSession = new GameSession(definition);
            if (rootSession.State.Result == Status.Won)
            {
                return new SolveResult(true, false, 1, 0, sw.Elapsed.TotalMilliseconds, Array.Empty<SolveMove>(),
                    "Already solved on tick 0.");
            }

            var root = new Node { Session = rootSession, Score = Score(rootSession.State), Depth = 0 };
            var frontier = new List<Node> { root };
            var visited = new HashSet<string>(StringComparer.Ordinal) { HashState(rootSession.State) };
            int expanded = 0;

            while (frontier.Count > 0)
            {
                if (expanded >= maxNodes || sw.ElapsedMilliseconds >= timeBudgetMs)
                {
                    return new SolveResult(false, true, expanded, 0, sw.Elapsed.TotalMilliseconds,
                        Array.Empty<SolveMove>(),
                        $"Unknown (stopped after {expanded} states in {sw.Elapsed.TotalMilliseconds:F0} ms). Try Test Level.");
                }

                // Pop highest-priority node (simple tail swap keeps code tiny and allocation-free).
                int bestIndex = 0;
                int bestScore = frontier[0].Score;
                for (int i = 1; i < frontier.Count; i++)
                {
                    if (frontier[i].Score > bestScore)
                    {
                        bestScore = frontier[i].Score;
                        bestIndex = i;
                    }
                }
                var current = frontier[bestIndex];
                frontier[bestIndex] = frontier[frontier.Count - 1];
                frontier.RemoveAt(frontier.Count - 1);
                expanded++;

                var state = current.Session.State;
                if (state.Result == Status.Won)
                {
                    var moves = Reconstruct(current);
                    if (Verify(definition, moves, out long endTick))
                    {
                        return new SolveResult(true, false, expanded, endTick, sw.Elapsed.TotalMilliseconds, moves,
                            $"Solvable! {moves.Count} taps · {endTick} ticks ({expanded} states, {sw.Elapsed.TotalMilliseconds:F0} ms)");
                    }
                    continue;
                }
                if (state.Result == Status.Lost) continue;

                // Branch 1: try every legal immediate box release.
                bool anyRelease = false;
                for (int i = 0; i < state.Boxes.Count; i++)
                {
                    var box = state.Boxes[i];
                    if (!state.Preview(box.Id).Accepted) continue;
                    anyRelease = true;
                    var copy = CloneSession(current.Session);
                    var release = copy.TryRelease(box.Id);
                    if (!release.Accepted) continue;
                    copy.DrainEvents();
                    string key = HashState(copy.State);
                    if (!visited.Add(key)) continue;
                    if (copy.State.Result == Status.Won)
                    {
                        var winNode = new Node
                        {
                            Session = copy, Parent = current,
                            Move = new SolveMove(state.Tick, box.Id), Depth = current.Depth + 1
                        };
                        var moves = Reconstruct(winNode);
                        if (Verify(definition, moves, out long endTick))
                        {
                            return new SolveResult(true, false, expanded, endTick, sw.Elapsed.TotalMilliseconds, moves,
                                $"Solvable! {moves.Count} taps · {endTick} ticks ({expanded} states, {sw.Elapsed.TotalMilliseconds:F0} ms)");
                        }
                        continue;
                    }
                    frontier.Add(new Node
                    {
                        Session = copy,
                        Parent = current,
                        Move = new SolveMove(state.Tick, box.Id),
                        Score = Score(copy.State) - (current.Depth + 1) * 2,
                        Depth = current.Depth + 1
                    });
                }

                // Branch 2: advance time until something meaningful happens (entry, collection, seal, or terminal).
                // Always allow waiting when toys are moving or pending, or if no release is legal.
                if (state.Occupancy > 0 || state.Pending > 0 || !anyRelease)
                {
                    var waited = CloneSession(current.Session);
                    int maxSteps = Math.Max(1, state.Capacity + 2);
                    bool progressed = false;
                    for (int step = 0; step < maxSteps && waited.State.Result == Status.Playing; step++)
                    {
                        waited.Advance(waited.State.Interval);
                        var events = waited.DrainEvents();
                        bool meaningful = false;
                        for (int e = 0; e < events.Count; e++)
                        {
                            var kind = events[e].Kind;
                            if (kind == EventKind.ToyCollected || kind == EventKind.BoxCompleted ||
                                kind == EventKind.LevelWon || kind == EventKind.LevelLost ||
                                (kind == EventKind.ToyEnteredBelt && waited.State.Pending == 0))
                            {
                                meaningful = true;
                                break;
                            }
                        }
                        if (meaningful || waited.State.Result != Status.Playing)
                        {
                            progressed = true;
                            break;
                        }
                    }
                    if (progressed && waited.State.Result != Status.Lost)
                    {
                        string key = HashState(waited.State);
                        if (visited.Add(key))
                        {
                            if (waited.State.Result == Status.Won)
                            {
                                var winNode = new Node { Session = waited, Parent = current, IsWait = true, Depth = current.Depth + 1 };
                                var moves = Reconstruct(winNode);
                                if (Verify(definition, moves, out long endTick))
                                {
                                    return new SolveResult(true, false, expanded, endTick, sw.Elapsed.TotalMilliseconds, moves,
                                        $"Solvable! {moves.Count} taps · {endTick} ticks ({expanded} states, {sw.Elapsed.TotalMilliseconds:F0} ms)");
                                }
                            }
                            else
                            {
                                frontier.Add(new Node
                                {
                                    Session = waited,
                                    Parent = current,
                                    IsWait = true,
                                    Score = Score(waited.State) - (current.Depth + 1) * 2 + 1,
                                    Depth = current.Depth + 1
                                });
                            }
                        }
                    }
                }
            }

            return new SolveResult(false, false, expanded, 0, sw.Elapsed.TotalMilliseconds, Array.Empty<SolveMove>(),
                $"No winning sequence exists ({expanded} states checked, {sw.Elapsed.TotalMilliseconds:F0} ms).");
        }

        static GameSession CloneSession(GameSession source) => source.CloneForSearch();

        static int Score(GameState state)
        {
            int sealedBoxes = 0, remainingGroups = 0, matchedToys = 0, freeSpace = state.Free;
            for (int i = 0; i < state.Boxes.Count; i++)
            {
                var box = state.Boxes[i];
                if (box.Sealed) { sealedBoxes++; continue; }
                remainingGroups += box.Groups.Count;
                if (box.Groups.Count == 1) matchedToys += box.Groups[0].Count;
                else if (box.Groups.Count > 1)
                {
                    // Prefer states that keep larger contiguous runs already seated inside boxes.
                    for (int g = 0; g < box.Groups.Count; g++)
                        if (box.Groups[g].Count >= 4) matchedToys += 2;
                }
            }
            return sealedBoxes * 400 + matchedToys * 12 - remainingGroups * 28 + freeSpace * 6
                - (state.Full ? 50 : 0) - state.BlockedTicks * 4;
        }

        static string HashState(GameState state)
        {
            var sb = new StringBuilder(128);
            sb.Append(state.Blocked ? 'B' : 'O').Append(state.BlockedTicks).Append('|');
            for (int i = 0; i < state.Boxes.Count; i++)
            {
                var box = state.Boxes[i];
                sb.Append(box.Sealed ? 'S' : '_');
                for (int g = 0; g < box.Groups.Count; g++)
                {
                    var grp = box.Groups[g];
                    sb.Append((int)grp.Species).Append(':').Append(grp.Count).Append(grp.StitchedToNext ? 'L' : '.');
                }
                sb.Append('/');
                for (int d = 0; d < box.Departures.Count; d++)
                    sb.Append((int)box.Departures[d].Species);
                sb.Append(';');
            }
            sb.Append('|');
            for (int i = 0; i < state.Slots.Count; i++)
            {
                if (state.Slots[i] is Toy t) sb.Append((int)t.Species);
                else sb.Append('_');
            }
            return sb.ToString();
        }

        static List<SolveMove> Reconstruct(Node end)
        {
            var list = new List<SolveMove>();
            for (var cur = end; cur != null; cur = cur.Parent)
                if (cur.Move.HasValue) list.Add(cur.Move.Value);
            list.Reverse();
            return list;
        }

        static bool Verify(LevelDefinition definition, IReadOnlyList<SolveMove> moves, out long endTick)
        {
            var sim = new GameSession(definition);
            int next = 0;
            int safety = 0;
            while (sim.State.Result == Status.Playing && safety++ < 2000)
            {
                while (next < moves.Count && moves[next].Tick == sim.State.Tick)
                {
                    if (!sim.TryRelease(moves[next++].BoxId).Accepted)
                    {
                        endTick = sim.State.Tick;
                        return false;
                    }
                }
                if (sim.State.Result != Status.Playing) break;
                sim.Advance(sim.State.Interval);
                sim.DrainEvents();
            }
            endTick = sim.State.Tick;
            return next == moves.Count && sim.State.Result == Status.Won;
        }
    }
}
