using System;
using System.Collections.Generic;
using UnityEngine;

namespace HunterVsPrey
{
    /// <summary>A range: a fresh value between min and max is picked each time it's used.</summary>
    [Serializable]
    public struct MinMax
    {
        public float min, max;
        public MinMax(float min, float max) { this.min = min; this.max = max; }
        public float Sample() => max > min ? UnityEngine.Random.Range(min, max) : min;
    }

    /// <summary>
    /// How human the bots are: reaction times, aim, mistakes, teamwork, hesitation. One profile drives every bot
    /// (Hunters and Prey, BT and SL brains). Profiles live in Resources/BotProfiles and are picked in the main menu.
    /// Bots read these values live, so editing the asset in the Inspector during Play changes them immediately
    /// (and, being an asset, the edit is kept after Play stops).
    ///
    /// The default field values are the Robot preset = the original bot behaviour.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter vs Prey/Bot Profile", fileName = "BotProfile_New")]
    public class BotProfile : ScriptableObject
    {
        [Header("Vision")]
        [Tooltip("How wide the bot sees, left to right, in degrees. A player's screen is about 112° wide (80° camera, 16:9).")]
        public float fieldOfView = 110f;
        [Tooltip("How far away the bot can spot anything, in metres.")]
        public float visionRange = 40f;

        [Header("Noticing: how long something must stay in view before the bot reacts")]
        [Tooltip("Seconds to notice something close and straight ahead. A fresh value in this range is picked for each sighting. " +
                 "Something seen in the last few seconds is recognised again with just this delay (no extra delays below).")]
        public MinMax reactionTime = new(0.2f, 0.3f);
        [Tooltip("Extra seconds when it's at the edge of view (from 0 at the centre up to this at the edge).")]
        public float edgeOfViewDelay;
        [Tooltip("Extra seconds per 10 m of distance.")]
        public float delayPer10m;
        [Tooltip("Extra seconds if the target (a player) is standing still: people spot movement first.")]
        public float stillTargetDelay;

        [Header("Aim & turning")]
        [Tooltip("Fastest turn, degrees per second.")]
        public float maxTurnSpeed = 320f;
        [Tooltip("Seconds to settle onto a new direction. 0 = robot: turns at full speed and stops dead on target.")]
        public float aimSettleTime;
        [Tooltip("How far a quick turn swings past the target before correcting (0.15 = 15%). Ignored when Aim Settle Time is 0.")]
        [Range(0f, 0.6f)] public float aimOvershoot;
        [Tooltip("Slow hand wobble while aiming at something, in degrees.")]
        public float handWobble;

        [Header("Paintball (Prey bots)")]
        [Tooltip("How far the aim point is off target at point-blank range, in metres.")]
        public float missBase = 0.3f;
        [Tooltip("Extra miss distance per 10 m of range, in metres.")]
        public float missPer10m;
        [Tooltip("How much of the right lead (for a moving Hunter) and arc (for the ball dropping) the bot allows for. 1 = perfect. Picked per shot.")]
        public MinMax leadSkill = new(1f, 1f);
        [Tooltip("Fires once its aim is within this many degrees of where it wants to shoot.")]
        public float fireWithin = 2.5f;

        [Header("Tagging (Hunter bots)")]
        [Tooltip("Seconds from a Prey coming into reach to swinging.")]
        public MinMax swingDelay;
        [Tooltip("Chance, each time it closes in, to swing too early (just out of reach) and waste the 1.2 s cooldown.")]
        [Range(0f, 1f)] public float earlySwingChance;
        [Tooltip("Chance to swing at a Prey that's still flashing (can't be tagged yet), wasting the swing.")]
        [Range(0f, 1f)] public float swingAtFlashingChance;
        [Tooltip("How far ahead of a running Prey the bot heads to cut it off. 1 = full prediction, 0 = straight at it.")]
        [Range(0f, 1f)] public float chaseLead = 1f;

        [Header("X-Ray (Hunter bots)")]
        [Tooltip("Seconds to take in one Prey's X-Ray marker. Markers are read one at a time, nearest the crosshair first, " +
                 "and each read is a snapshot of where that Prey was then. 0 = robot: knows where every Prey is, live, for the whole X-Ray.")]
        public MinMax xrayReadTime;
        [Tooltip("How far off a marker pinned to the screen edge (a Prey behind or beside you) is read, as a fraction of its distance (0.15 = 15%).")]
        [Range(0f, 0.5f)] public float xrayEdgeError;

        [Header("Teamwork: callouts to bot teammates")]
        [Tooltip("Chance a sighting gets called out (if not, it may be called out a little later).")]
        [Range(0f, 1f)] public float calloutChance = 1f;
        [Tooltip("Seconds for a callout to be said and heard.")]
        public MinMax calloutDelay = new(0.8f, 1.4f);
        [Tooltip("How far off the called-out position is, in metres (\"he's by the market\").")]
        public float calloutError;

        [Header("Decisions")]
        [Tooltip("When the bot changes plan (e.g. Explore → Evade) it keeps doing what it was doing for this long first.")]
        public MinMax hesitation;

        [Header("Variation between bots")]
        [Tooltip("Each bot gets its own skill, up to this much better or worse than the values above (0.2 = ±20%). Rolled when the match starts.")]
        [Range(0f, 0.5f)] public float variation;

        public enum Preset { Robot, Human, Easy }

        /// <summary>Overwrite every value with a preset's starting values.</summary>
        public void Apply(Preset preset)
        {
            // Robot: the original bots
            fieldOfView = 110f; visionRange = 40f;
            reactionTime = new(0.2f, 0.3f); edgeOfViewDelay = 0f; delayPer10m = 0f; stillTargetDelay = 0f;
            maxTurnSpeed = 320f; aimSettleTime = 0f; aimOvershoot = 0f; handWobble = 0f;
            missBase = 0.3f; missPer10m = 0f; leadSkill = new(1f, 1f); fireWithin = 2.5f;
            swingDelay = new(0f, 0f); earlySwingChance = 0f; swingAtFlashingChance = 0f; chaseLead = 1f;
            xrayReadTime = new(0f, 0f); xrayEdgeError = 0f;
            calloutChance = 1f; calloutDelay = new(0.8f, 1.4f); calloutError = 0f;
            hesitation = new(0f, 0f); variation = 0f;

            if (preset == Preset.Human)
            {
                // sees like a player: as wide as the screen, far down a street; quick to spot things, a bit slower off to the side
                fieldOfView = 112f; visionRange = 70f;
                reactionTime = new(0.25f, 0.4f); edgeOfViewDelay = 0.3f; delayPer10m = 0.1f; stillTargetDelay = 0.3f;
                maxTurnSpeed = 400f; aimSettleTime = 0.2f; aimOvershoot = 0.15f; handWobble = 0.6f;
                missBase = 0.2f; missPer10m = 0.35f; leadSkill = new(0.4f, 0.9f); fireWithin = 4f;
                swingDelay = new(0.1f, 0.25f); earlySwingChance = 0.2f; swingAtFlashingChance = 0.3f; chaseLead = 0.5f;
                xrayReadTime = new(0.8f, 1.2f); xrayEdgeError = 0.15f; // a 3 s X-Ray: 2–3 Prey read, not all 4 live
                calloutChance = 0.8f; calloutDelay = new(1f, 2f); calloutError = 3f;
                hesitation = new(0.15f, 0.3f); variation = 0.2f;
            }
            else if (preset == Preset.Easy)
            {
                fieldOfView = 112f; visionRange = 60f;
                reactionTime = new(0.4f, 0.6f); edgeOfViewDelay = 0.6f; delayPer10m = 0.2f; stillTargetDelay = 0.5f;
                maxTurnSpeed = 300f; aimSettleTime = 0.35f; aimOvershoot = 0.25f; handWobble = 1.2f;
                missBase = 0.3f; missPer10m = 0.6f; leadSkill = new(0.2f, 0.7f); fireWithin = 6f;
                swingDelay = new(0.2f, 0.4f); earlySwingChance = 0.35f; swingAtFlashingChance = 0.5f; chaseLead = 0.2f;
                xrayReadTime = new(1.2f, 1.6f); xrayEdgeError = 0.25f;
                calloutChance = 0.6f; calloutDelay = new(1.5f, 3f); calloutError = 5f;
                hesitation = new(0.3f, 0.5f); variation = 0.2f;
            }
        }

        /// <summary>A profile built in code (not saved as an asset).</summary>
        public static BotProfile Create(Preset preset)
        {
            var p = CreateInstance<BotProfile>();
            p.name = BotProfiles.Prefix + preset;
            p.hideFlags = HideFlags.DontSave;
            p.Apply(preset);
            return p;
        }
    }

    /// <summary>The profile assets in Resources/BotProfiles and which one the menu picked (remembered in PlayerPrefs).</summary>
    public static class BotProfiles
    {
        public const string Prefix = "BotProfile_";
        const string Folder = "BotProfiles", PrefKey = "HvP.BotProfile", DefaultName = "Human";
        static BotProfile[] all;
        static BotProfile robot;

        /// <summary>Every profile asset: Robot, Human, Easy first, then any copies you made, by name.</summary>
        public static BotProfile[] All
        {
            get
            {
                if (all == null) Refresh();
                return all;
            }
        }

        /// <summary>Re-scan the folder (picks up profiles duplicated since the last scan).</summary>
        public static void Refresh()
        {
            var list = new List<BotProfile>(Resources.LoadAll<BotProfile>(Folder));
            list.Sort((a, b) =>
            {
                int c = Rank(a).CompareTo(Rank(b));
                return c != 0 ? c : string.CompareOrdinal(a.name, b.name);
            });
            all = list.ToArray();
        }

        static int Rank(BotProfile p) => DisplayName(p) switch { "Robot" => 0, "Human" => 1, "Easy" => 2, _ => 3 };

        /// <summary>"BotProfile_Human_Sorin" → "Human_Sorin".</summary>
        public static string DisplayName(BotProfile p) =>
            p.name.StartsWith(Prefix, StringComparison.Ordinal) ? p.name.Substring(Prefix.Length) : p.name;

        /// <summary>The profile picked in the menu (Human by default; the original Robot bots if no profile assets exist).</summary>
        public static BotProfile Active
        {
            get
            {
                string want = PlayerPrefs.GetString(PrefKey, DefaultName);
                foreach (var p in All) if (p && DisplayName(p) == want) return p;
                foreach (var p in All) if (p) return p;
                return Robot;
            }
            set { if (value) PlayerPrefs.SetString(PrefKey, DisplayName(value)); }
        }

        /// <summary>
        /// The original bot behaviour, built in code. The SL recorder always uses it, so recorded training data
        /// doesn't change with whichever profile is being tuned.
        /// </summary>
        public static BotProfile Robot
        {
            get
            {
                if (!robot) robot = BotProfile.Create(BotProfile.Preset.Robot);
                return robot;
            }
        }
    }
}
