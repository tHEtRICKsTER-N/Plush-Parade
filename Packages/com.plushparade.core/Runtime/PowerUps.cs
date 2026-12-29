using System;
using System.Linq;
using System.Collections.Generic;

namespace PlushParade.Core
{
    public enum Tool { Hint, Thimble, Scissors, Spyglass, Stopper }

    public sealed class ToolResult
    {
        public bool Accepted { get; internal set; }
        public string Message { get; internal set; }
        public string Target { get; internal set; }
        public readonly List<GameState> Frames = new List<GameState>();
    }

    public sealed partial class GameSession
    {
        public bool StitchBlocked { get; private set; }
        public string StoppedBox { get; private set; }
        long stopUntil;
        readonly int[] stock = new int[5];
        bool informationUsed, changeUsed;
        int budget = 24;
        readonly List<(long tick, Tool? tool, string box)> actions = new List<(long, Tool?, string)>();
        public IReadOnlyList<(long tick, Tool? tool, string box)> Actions => actions;
        readonly bool forecasting;

        void Record(Tool? tool, string box)
        {
            if (!forecasting) actions.Add((State.Tick,tool,box));
        }

        // Only the fork advances during prediction. It owns an empty event stream.
        GameSession(GameSession live)
        {
            State = live.State.Snapshot();
            lastId = live.lastId;
            StoppedBox = live.StoppedBox;
            stopUntil = live.stopUntil;
            forecasting = true;
        }

        public void Refill(int searchBudget = 24)
        {
            budget = Math.Max(1, Math.Min(64,searchBudget));
            informationUsed = changeUsed = false;
            for (int i=0;i<stock.Length;i++) stock[i]=1;
        }

        public void SetCharges(Tool tool,int count) => stock[(int)tool] = Math.Max(0,count);
        public int Charges(Tool tool) => stock[(int)tool];
        public static bool Information(Tool tool) => tool == Tool.Hint || tool == Tool.Spyglass;
        public bool Locked(Tool tool) => Information(tool) ? informationUsed : changeUsed;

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

        public HashSet<string> PredictedCatches()
        {
            var copy = new GameSession(this);
            copy.Run(State.Capacity);
            return new HashSet<string>(copy.events.Where(e=>e.Kind==EventKind.ToyCollected).Select(e=>e.BoxId));
        }

        void Run(int ticks) => Advance(TimeSpan.FromTicks(State.Interval.Ticks*ticks));

        public ToolResult Use(Tool tool, string target = null)
        {
            var result = new ToolResult { Message="Choose a highlighted box.", Target=Information(tool) ? null : target };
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
                    Reserve(box,1);
                    result.Message="One toy released.";
                    break;
                case Tool.Scissors:
                    box.Unlink();
                    result.Message="Stitch cut. Tap to release separately.";
                    break;
                case Tool.Stopper:
                    StoppedBox=target;
                    stopUntil=State.Tick+State.Capacity;
                    result.Message="Skipping the next catch at "+target;
                    break;
                case Tool.Hint:
                    if (!Suggest(result)) return result;
                    break;
                case Tool.Spyglass:
                    if (State.Occupancy==0)
                    {
                        result.Message="Send a toy before previewing a lap.";
                        return result;
                    }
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
            result.Accepted=true;
            stock[(int)tool]--;
            if (Information(tool)) informationUsed=true;
            else changeUsed=true;
            Record(tool,result.Target);
            return result;
        }

        // Budget counts branches, never elapsed wall time. Stable port order breaks ties.
        bool Suggest(ToolResult result)
        {
            result.Message="No safe suggestion yet.";
            int left=budget, best=int.MinValue;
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
            if (waitScore!=int.MinValue && waitScore>=best)
            {
                result.Target=null;
                result.Message="Wait for the next collection.";
                return false;
            }
            return result.Target!=null;
        }

        int Score() => State.Result==Status.Won ? 10000 :
            State.Boxes.Count(b=>b.Sealed)*100 + State.Free*3 +
            State.Boxes.Count(b=>State.Evaluate(b).Accepted);
    }
}
