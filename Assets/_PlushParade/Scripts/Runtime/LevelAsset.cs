using System;
using System.Collections.Generic;
using System.Linq;
using PlushParade.Core;
using UnityEngine;

namespace PlushParade
{
    [Serializable]
    public struct Row
    {
        public Species species;
        public int count;
        public bool link;
    }

    [Serializable]
    public class Contents
    {
        public string id;
        public List<Row> groups = new();
    }

    [CreateAssetMenu(menuName = "Plush Parade/Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [Tooltip("Route with a dock for every box ID in this level.")]
        public BoardLayout layout;
        [Tooltip("Milliseconds per belt step, independent of rendering frame rate.")]
        public int milliseconds = 180;
        [Tooltip("Initial toy groups, ordered from the release end of each box.")]
        public List<Contents> boxes = new();

        public LevelDefinition Convert()
        {
            var definitions = boxes.Select(box =>
            {
                var dock = layout ? Array.Find(layout.docks, d => d?.id == box.id) : null;
                int port = dock?.port ? layout.Index(dock) : -1;
                return new BoxDefinition(box.id, port,
                    box.groups.Select(r => new Group(r.species, r.count, r.link)).ToArray());
            });
            return new LevelDefinition(layout ? layout.slots.Length : 0,
                TimeSpan.FromMilliseconds(milliseconds), definitions.ToArray());
        }
    }
}
