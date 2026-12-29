using System;
using System.Linq;
using System.Collections.Generic;

namespace PlushParade.Core
{
    /// <summary>Power-up tools supported by the deterministic simulation (Button Garland).</summary>
    public enum Tool { Hint, Thimble, Scissors, Spyglass, Stopper }

    /// <summary>
    /// Outcome returned by <see cref="GameSession.Use"/>, including UI copy, suggested target, and preview frames.
    /// </summary>
    public sealed class ToolResult
    {
        /// <summary>True when the tool succeeded and consumed a charge/category lock.</summary>
        public bool Accepted { get; internal set; }

        /// <summary>Short explanation suitable for displaying to the player or in the editor.</summary>
        public string Message { get; internal set; }

        /// <summary>Target box ID chosen by the player or recommended by Hint.</summary>
        public string Target { get; internal set; }

        /// <summary>Snapshotted future states generated when using <see cref="Tool.Spyglass"/>.</summary>
        public readonly List<GameState> Frames = new List<GameState>();
    }

    // Power-up stock, category locks, forecasting, and Hint search for GameSession.
    public sealed partial class GameSession
    {
        /// <summary>True after a stitched release was rejected for lack of belt space during this attempt.</summary>
        public bool StitchBlocked { get; private set; }

        /// <summary>ID of the box whose next matching catch will be skipped by Stopper, or null if inactive.</summary>
        public string StoppedBox { get; private set; }

        /// <summary>Tick at which an unused Stopper automatically expires.</summary>
        long stopUntil;

        /// <summary>Remaining charges per <see cref="Tool"/> enum index.</summary>
        readonly int[] stock = new int[5];

        /// <summary>Tracks whether the per-attempt Information (Hint/Spyglass) or Change tool slot has been spent.</summary>
        bool informationUsed, changeUsed;

        /// <summary>Maximum number of search branches inspected by <see cref="Suggest"/>.</summary>
        int budget = 24;

        /// <summary>Recorded history of accepted taps and tool uses for debugging or replays.</summary>
        readonly List<(long tick, Tool? tool, string box)> actions = new List<(long, Tool?, string)>();

        /// <summary>Read-only log of player actions recorded on the live session.</summary>
        public IReadOnlyList<(long tick, Tool? tool, string box)> Actions => actions;

        /// <summary>True on forked lookahead copies so predictions do not record actions.</summary>
        readonly bool forecasting;

        /// <summary>Appends a tap or tool usage to <see cref="actions"/> unless running inside a lookahead fork.</summary>
        void Record(Tool? tool, string box)
        {
            if (!forecasting) actions.Add((State.Tick,tool,box));
        }

        // Only the fork advances during prediction. It owns an empty event stream.
        /// <summary>Creates an isolated forecasting clone of a live session for lookahead simulations.</summary>
        GameSession(GameSession live)
        {
            State = live.State.Snapshot();
            lastId = live.lastId;
            StoppedBox = live.StoppedBox;
            stopUntil = live.stopUntil;
            forecasting = true;
        }

        /// <summary>Returns an isolated forecasting copy suitable for <see cref="SolvabilitySolver"/>.</summary>
        internal GameSession CloneForSearch() => new GameSession(this);

        /// <summary>Resets tool charges and category locks for a fresh attempt and clamps the Hint search budget.</summary>
        public void Refill(int searchBudget = 24)
        {
            budget = Math.Max(1, Math.Min(64,searchBudget));
            informationUsed = changeUsed = false;
            for (int i=0;i<stock.Length;i++) stock[i]=1;
        }

        /// <summary>Sets the remaining charge count for a specific tool (clamped to zero or higher).</summary>
        public void SetCharges(Tool tool,int count) => stock[(int)tool] = Math.Max(0,count);

        /// <summary>Returns the remaining charge count for a specific tool.</summary>
        public int Charges(Tool tool) => stock[(int)tool];

        /// <summary>Returns true for read-only tools (Hint, Spyglass) that share the information lock.</summary>
        public static bool Information(Tool tool) => tool == Tool.Hint || tool == Tool.Spyglass;

        /// <summary>Returns true if the tool's shared category (information or board-change) has already been used.</summary>
        public bool Locked(Tool tool) => Information(tool) ? informationUsed : changeUsed;

        /// <summary>Checks whether a targeted board-change tool can legally be applied to <paramref name="box"/>.</summary>
        public bool Eligible(Tool tool, BoxState box)
        {
            if (State.Result != Status.Playing || box == null || !State.Boxes.Contains(box)) return false;
            switch (tool)
            {
                case Tool.Thimble: return box.StitchCost == 0 && State.Evaluate(box).Count >= 2;
                case Tool.Scissors: return box.StitchCost > 0 && box.Departures.Count == 0;
                case Tool.Stopper: return StoppedBox == null && PredictedCatches().Contains(box.Id);
                default: return false;
            }
        }

        /// <summary>Simulates one full belt lap on a fork and returns box IDs that will catch at least one toy.</summary>
        public HashSet<string> PredictedCatches()
        {
            var copy = new GameSession(this);
            copy.Run(State.Capacity);
            return new HashSet<string>(copy.events.Where(e=>e.Kind==EventKind.ToyCollected).Select(e=>e.BoxId));
        }

        /// <summary>Advances the simulation by an exact number of discrete belt ticks.</summary>
        void Run(int ticks) => Advance(TimeSpan.FromTicks(State.Interval.Ticks*ticks));

        /// <summary>Validates and executes a power-up tool, consuming its charge and category lock on success.</summary>
        public ToolResult Use(Tool tool, string target = null)
        {
            var result = new ToolResult { Message="Choose a highlighted box.", Target=Information(tool) ? null : target };
            // Reject unknown tools, finished games, locked categories, or empty charges.
            if (!Enum.IsDefined(typeof(Tool),tool) || State.Result!=Status.Playing ||
                Locked(tool) || Charges(tool)==0)
            {
                result.Message="Tool unavailable.";
                return result;
            }
            var box=State.Boxes.FirstOrDefault(b=>b.Id==target);
            if (!Information(tool) && !Eligible(tool,box)) return result;

            switch (tool)
            {
                case Tool.Thimble:
                    // Release exactly one toy from the front of the chosen box.
                    Reserve(box,1);
                    result.Message="One toy released.";
                    break;
                case Tool.Scissors:
                    // Cut the stitch thread so the two groups can leave separately later.
                    box.Unlink();
                    result.Message="Stitch cut. Tap to release separately.";
                    break;
                case Tool.Stopper:
                    // Arm a one-catch skip valid for up to one full lap.
                    StoppedBox=target;
                    stopUntil=State.Tick+State.Capacity;
                    result.Message="Skipping the next catch at "+target;
                    break;
                case Tool.Hint:
                    // Advice to wait returns false so the player does not lose their Hint charge.
                    if (!Suggest(result)) return result;
                    break;
                case Tool.Spyglass:
                    if (State.Occupancy==0)
                    {
                        result.Message="Send a toy before previewing a lap.";
                        return result;
                    }
                    // Capture tick-by-tick snapshots across the next lap without touching live state.
                    var copy=new GameSession(this);
                    result.Frames.Add(copy.State.Snapshot());
                    for(int i=0;i<State.Capacity && copy.State.Result==Status.Playing;i++)
                    {
                        copy.Run(1);
                        result.Frames.Add(copy.State.Snapshot());
                    }
                    int catches=copy.events.Count(e=>e.Kind==EventKind.ToyCollected);
                    result.Message=$"Preview · {catches} catches" +
                        (copy.State.Result==Status.Lost ? " · blocked lap" : copy.State.Blocked ? " · blocked" : "");
                    break;
            }

            // Deduct charge and lock the tool's shared category after the effect succeeds.
            result.Accepted=true;
            stock[(int)tool]--;
            if (Information(tool)) informationUsed=true;
            else changeUsed=true;
            Record(tool,result.Target);
            return result;
        }

        // Budget counts branches, never elapsed wall time. Stable port order breaks ties.
        /// <summary>
        /// Searches up to two moves ahead within <see cref="budget"/> branches to recommend a safe release box.
        /// </summary>
        bool Suggest(ToolResult result)
        {
            result.Message="No safe suggestion yet.";
            int left=budget, best=int.MinValue;

            // Baseline: evaluate simply waiting one lap for toys currently on the belt to be collected.
            var waiting=new GameSession(this);
            waiting.Run(State.Capacity);
            int waitScore=waiting.State.Result!=Status.Lost && !waiting.State.Blocked &&
                waiting.State.Occupancy<State.Occupancy ? waiting.Score() : int.MinValue;

            foreach(var box in State.Boxes)
            {
                if (!State.Evaluate(box).Accepted) continue;
                if (left--<=0) break;
                var first=new GameSession(this);
                first.TryRelease(box.Id);
                // Two laps bound the time spent checking new departures and possible jams.
                first.Run(State.Capacity*2);
                if (first.State.Result==Status.Lost || first.State.Blocked) continue;
                int score=first.Score();
                bool follow=first.State.Result==Status.Won;
                int next=int.MinValue;

                // Look one extra move ahead so suggestions prefer releases that leave good follow-ups.
                foreach(var b in first.State.Boxes)
                {
                    if (!first.State.Evaluate(b).Accepted || left<=0) continue;
                    left--;
                    var second=new GameSession(first);
                    second.TryRelease(b.Id);
                    second.Run(State.Capacity*2);
                    if (second.State.Result==Status.Lost || second.State.Blocked) continue;
                    follow=true;
                    next=Math.Max(next,second.Score());
                }
                if (!follow) continue;
                if (next!=int.MinValue) score=(3*score+next)/4;
                if (score<=best) continue;
                best=score;
                result.Target=box.Id;
                result.Message=first.State.Boxes.Count(b=>b.Sealed)>State.Boxes.Count(b=>b.Sealed)
                    ? "This can complete a box." : first.State.Occupancy<State.Occupancy
                    ? "This can free belt space." : "This keeps a follow-up move open.";
            }

            // If waiting scores at least as well as any tap, advise waiting without spending the charge.
            if (waitScore!=int.MinValue && waitScore>=best)
            {
                result.Target=null;
                result.Message="Wait for the next collection.";
                return false;
            }
            return result.Target!=null;
        }

        /// <summary>Heuristic board score favoring wins, sealed boxes, free belt space, and open moves.</summary>
        int Score() => State.Result==Status.Won ? 10000 :
            State.Boxes.Count(b=>b.Sealed)*100 + State.Free*3 +
            State.Boxes.Count(b=>State.Evaluate(b).Accepted);
    }
}
