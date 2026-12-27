using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    public sealed class LevelChecks
    {
        public readonly List<string> Errors = new();
        public readonly List<string> Warnings = new();
        string prefix;
        void Error(string message) => Errors.Add(prefix + message);
        void Warn(string message) => Warnings.Add(prefix + message);

        public static LevelChecks Campaign(Campaign catalogue)
        {
            var report = new LevelChecks();
            if (!catalogue)
            {
                report.Error("Missing campaign.");
                return report;
            }
            var levels = new HashSet<LevelAsset>();
            var routes = new HashSet<BoardLayout>();
            int n = 0;
            foreach (var stage in catalogue.Stages)
            {
                report.prefix = $"Level {++n} · ";
                if (stage?.level == null) { report.Error("Missing level reference."); continue; }
                if (!levels.Add(stage.level)) report.Error("Duplicate level reference.");
                if (stage.level.layout) routes.Add(stage.level.layout);
                report.Check(stage.level,n,stage);
            }
            if (routes.Count < 2) report.Errors.Add("Campaign needs two distinct layouts.");
            return report;
        }

        public static LevelChecks Level(LevelAsset level)
        {
            var report = new LevelChecks { prefix = level.name + " · " };
            report.Check(level,0,null);
            return report;
        }

        void Check(LevelAsset level,int number,Stage expectation)
        {
            var layout = level.layout;
            if (!layout) Error("Missing layout.");
            else
            {
                CheckRoute(layout);
                foreach (var dock in layout.docks)
                    if (dock != null && !level.boxes.Any(b=>b?.id==dock.id))
                        Error($"{dock.id} missing contents. Sync Boxes.");
            }
            if (level.boxes.Any(b=>b?.groups == null)) { Error("Missing box or groups."); return; }
            var def = level.Convert();
            var issues = number == 0 ? LevelValidator.Validate(def) : CampaignValidator.Validate(def,number);
            foreach (var issue in issues) Error(issue.ToString());
            foreach (var box in def.Boxes)
            {
                if (box.Port < 0) Error($"{box.Id} has no matching layout port.");
                if (box.Groups.Any(g=>g.Count%2 != 0)) Warn($"{box.Id} contains an incomplete pair.");
            }
            if (issues.Count == 0 && new GameSession(def).State.Result == Status.Won)
                Error("Board is already solved.");
            var totals = def.Boxes.SelectMany(b=>b.Groups).GroupBy(g=>g.Species);
            foreach (var group in totals)
                if (group.Sum(g=>(long)g.Count)!=8) Warn($"Expected eight {group.Key} toys.");
            if (expectation == null) return;
            if (def.Boxes.Count != expectation.boxes) Warn($"Expected {expectation.boxes} boxes.");
            if (def.Capacity != expectation.capacity) Warn($"Expected {expectation.capacity} slots.");
            if (!new HashSet<Species>(totals.Select(g=>g.Key)).SetEquals(expectation.species))
                Warn("Species differ from catalogue.");
            if (expectation.taps.x<1 || expectation.taps.y<expectation.taps.x) Error("Invalid tap range.");
        }

        static Vector2 Flat(Vector3 p) => new(p.x,p.z);
        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
        static bool Intersect(Vector2 a,Vector2 b,Vector2 c,Vector2 d) =>
            Cross(b-a,c-a)*Cross(b-a,d-a)<0 && Cross(d-c,a-c)*Cross(d-c,b-c)<0;

        public static Vector3 Footprint => new(2.648f,1.35f,4.783f);

        static bool Overlap(Transform a,Transform b)
        {
            float Radius(Transform t, Vector3 axis) => .5f*(Footprint.x*Mathf.Abs(Vector3.Dot(t.right,axis))+
                Footprint.z*Mathf.Abs(Vector3.Dot(t.forward,axis)));
            foreach (var axis in new[]{a.right,a.forward,b.right,b.forward})
                if (Mathf.Abs(Vector3.Dot(a.position-b.position,axis)) >= Radius(a,axis)+Radius(b,axis)) return false;
            return true;
        }

        public void CheckRoute(BoardLayout route)
        {
            if (route.size.x <= 0 || route.size.y <= 0) Error("Board dimensions must be positive.");
            int n = route.slots.Length;
            var ids = new HashSet<string>();
            var ports = new HashSet<Transform>();
            var valid = new List<Dock>();
            foreach (var dock in route.docks)
            {
                if (dock == null) { Error("Null dock."); continue; }
                if (string.IsNullOrWhiteSpace(dock.id) || !ids.Add(dock.id)) Error($"Invalid dock ID '{dock.id}'.");
                if (!dock.box || !dock.box.IsChildOf(route.transform)) { Error($"{dock.id} missing box anchor."); continue; }
                if (dock.box.lossyScale != Vector3.one) Error($"{dock.id} box must use unit scale.");
                if (!dock.port || route.Index(dock)<0 || !ports.Add(dock.port))
                    Error($"{dock.id} invalid or shared port.");
                else
                {
                    var gap = dock.box.InverseTransformPoint(dock.port.position);
                    if (gap.z > -3.25f || gap.z < -6 || Mathf.Abs(gap.x)>.25f)
                        Error($"{dock.id} port must face the opening.");
                }
                foreach (var other in valid)
                    if (Overlap(dock.box,other.box)) Error($"{dock.id} overlaps {other.id}.");
                valid.Add(dock);
            }
            if (n<4 || route.slots.Any(s=>!s || !s.IsChildOf(route.transform)))
            {
                Error("Route needs at least four local slot references with no gaps.");
                return;
            }
            Vector2 At(int i) => Flat(route.slots[i%n].position);
            var distances = new float[n];
            float area = 0;
            for (int i=0;i<n;i++)
            {
                if (Mathf.Abs(route.slots[i].localPosition.y)>.01f) Error($"Slot {i} must be at belt base height.");
                var a = At(i);
                var b = At(i+1);
                area += Cross(a,b);
                distances[i] = (b-a).magnitude;
                if (distances[i] > 3.2f) Error($"Gap after slot {i} exceeds one bend.");
                for (int j=i+1;j<n;j++)
                {
                    if (Vector2.Distance(a,At(j)) < 1.05f) Error($"Slots {i} and {j} lack clearance.");
                    if (Intersect(a,b,At(j),At(j+1))) Error($"Route crosses at {i} and {j}.");
                }
                foreach (var dock in valid)
                for (int k=0;k<8;k++)
                {
                    var local = dock.box.InverseTransformPoint(route.Point(i,k/8f));
                    if (Mathf.Abs(local.x)<Footprint.x/2+.79f && Mathf.Abs(local.z)<Footprint.z/2+.79f)
                    {
                        Error($"{dock.id} overlaps belt near slot {i}.");
                        break;
                    }
                }
            }
            if (area>=0) Error("Use clockwise slot order.");
            float mean = distances.Average();
            for (int i=0;i<n;i++)
                if (Mathf.Abs(distances[i]-mean)>.15f*mean)
                    Warn($"Slot {i} spacing {distances[i]:F2} differs from mean {mean:F2} by over 15%.");
        }
    }
}
