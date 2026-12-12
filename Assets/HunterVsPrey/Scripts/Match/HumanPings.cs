using System.Collections.Generic;
using UnityEngine;

namespace HunterVsPrey
{
    /// <summary>
    /// Bot teammates' callouts for the human player. Bots hear each other's callouts ("blue ball in the market!"),
    /// so the human hears the ones that matter to them too: a line in the feed naming the district, and a marker
    /// on the HUD for a few seconds. Like voice chat, it arrives after the speaker's callout delay and is only as
    /// accurate as the callout (bot profile: callout error).
    ///
    /// Passed on: the human Prey's own balls (any bucket they carry that isn't full) and the Gate (both teams).
    /// </summary>
    public class HumanPings
    {
        public const float ShowFor = 8f;
        /// <summary>The same thing isn't repeated more often than this (bots call out every few seconds while they see it).</summary>
        const float RepeatAfter = 15f;

        public class Ping
        {
            public Object key;
            public Vector3 pos;
            public Color color;
            public string label, message;
            public float from, until;
            public bool announced;
        }

        readonly List<Ping> pings = new();
        readonly Dictionary<Object, float> lastHeard = new();
        /// <summary>Where the human was last told the Gate is (it stands all match: only re-told if it moved).</summary>
        Vector3? gateToldAt;

        /// <summary>A bot on <paramref name="listener"/>'s team called something out.</summary>
        public void Hear(Actor listener, Actor speaker, Object key, Vector3 pos, float delay)
        {
            string what;
            Color color;
            if (key is Ball ball && listener is PreyActor p && p.Carried.Exists(b => b.Color == ball.Color && !b.Full))
            {
                what = ball.Color == p.Color ? "your ball" : $"{ball.Color}'s ball";
                color = Palette.Of(ball.Color);
            }
            else if (key is Gate)
            {
                if (gateToldAt is { } told && (told - pos).sqrMagnitude < 12f * 12f) return; // already told (and it hasn't moved)
                gateToldAt = pos;
                what = "the Gate";
                color = Palette.GateGold;
            }
            else return;
            if (lastHeard.TryGetValue(key, out var t) && Time.time - t < RepeatAfter) return;
            lastHeard[key] = Time.time;
            pings.Add(new Ping
            {
                key = key, pos = pos, color = color, label = what,
                message = $"{speaker.DisplayName}: {what} is in the {Arena.DistrictName(pos)}!",
                from = Time.time + delay, until = Time.time + delay + ShowFor,
            });
        }

        /// <summary>Post each callout to the feed when it "arrives"; drop old ones and ones about collected balls.</summary>
        public void Tick(MatchManager m)
        {
            for (int k = pings.Count - 1; k >= 0; k--)
            {
                var p = pings[k];
                if (Time.time >= p.until || !p.key) { pings.RemoveAt(k); continue; }
                if (!p.announced && Time.time >= p.from)
                {
                    p.announced = true;
                    m.Log(p.message);
                }
            }
        }

        /// <summary>The fresh callout about this thing, if the human has heard one.</summary>
        public bool TryGet(Object key, out Ping ping)
        {
            foreach (var p in pings)
                if (p.announced && p.key == key) { ping = p; return true; }
            ping = null;
            return false;
        }

        /// <summary>Callouts the human has heard and that are still fresh (for the HUD).</summary>
        public IEnumerable<Ping> Active
        {
            get
            {
                foreach (var p in pings)
                    if (p.announced && p.key) yield return p;
            }
        }
    }
}
