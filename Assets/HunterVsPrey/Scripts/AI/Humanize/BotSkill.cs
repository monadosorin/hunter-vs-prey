using UnityEngine;

namespace HunterVsPrey
{
    /// <summary>
    /// One bot's skill for this match: the active <see cref="BotProfile"/> plus this bot's own variation.
    /// Values are read from the profile every time, so edits in the Inspector during Play apply at once;
    /// only the variation is rolled once, when the bot is created.
    /// </summary>
    public class BotSkill
    {
        public BotProfile Profile { get; }

        // Per-area multipliers: above 1 = sloppier than the profile, below 1 = sharper.
        // Rolled separately so a bot can be a good shot but slow to notice things, like a real player.
        readonly float notice = 1f, aim = 1f, shoot = 1f, tag = 1f, team = 1f, decide = 1f;

        public BotSkill(BotProfile profile)
        {
            Profile = profile;
            float v = profile.variation;
            if (v <= 0f) return;
            notice = Roll(v); aim = Roll(v); shoot = Roll(v); tag = Roll(v); team = Roll(v); decide = Roll(v);
        }

        static float Roll(float v) => 1f + Random.Range(-v, v);
        static bool Chance(float p) => p >= 1f || (p > 0f && Random.value < p);

        // ---------------- vision & noticing ----------------

        /// <summary>How wide the bot sees, degrees.</summary>
        public float Fov => Profile.fieldOfView;
        /// <summary>How far the bot can spot anything, metres.</summary>
        public float Range => Profile.visionRange;

        /// <summary>Seconds to notice something close and dead ahead (picked per sighting).</summary>
        public float SampleReaction() => Profile.reactionTime.Sample() * notice;

        /// <summary>Extra seconds to notice something <paramref name="angle"/>° off the centre of view, this far away, standing still or not.</summary>
        public float NoticeDelay(float angle, float distance, bool still)
        {
            var p = Profile;
            float edge = Mathf.Clamp01(angle / (Fov * 0.5f));
            return (p.edgeOfViewDelay * edge + p.delayPer10m * distance / 10f + (still ? p.stillTargetDelay : 0f)) * notice;
        }

        // ---------------- aim & turning ----------------

        public float MaxTurnSpeed => Profile.maxTurnSpeed;
        public float AimSettleTime => Profile.aimSettleTime * aim;
        public float AimOvershoot => Profile.aimOvershoot;
        public float HandWobble => Profile.handWobble * aim;

        // ---------------- paintball ----------------

        /// <summary>How far (m) the aim point is off target at this range.</summary>
        public float MissAt(float distance) => (Profile.missBase + Profile.missPer10m * distance / 10f) * shoot;
        /// <summary>Fraction of the right lead and arc to allow for (picked per shot).</summary>
        public float SampleLead() => Mathf.Clamp01(Profile.leadSkill.Sample() / shoot);
        public float FireWithin => Profile.fireWithin * shoot;

        // ---------------- tagging ----------------

        public float SampleSwingDelay() => Profile.swingDelay.Sample() * tag;
        public bool RollEarlySwing() => Chance(Profile.earlySwingChance * tag);
        public bool RollSwingAtFlashing() => Chance(Profile.swingAtFlashingChance * tag);
        public float ChaseLead => Mathf.Clamp01(Profile.chaseLead / tag);

        // ---------------- X-Ray ----------------

        /// <summary>Robot X-Ray: knows where every Prey is, live, for the whole X-Ray.</summary>
        public bool XrayInstant => Profile.xrayReadTime.max <= 0f;
        /// <summary>Seconds to take in one Prey's marker.</summary>
        public float SampleXrayRead() => Profile.xrayReadTime.Sample() * notice;

        /// <summary>Random flat error for a marker pinned to the screen edge, <paramref name="distance"/> metres away.</summary>
        public Vector3 SampleXrayEdgeError(float distance)
        {
            float r = Profile.xrayEdgeError * distance * notice;
            if (r <= 0f) return Vector3.zero;
            Vector2 c = Random.insideUnitCircle * r;
            return new Vector3(c.x, 0f, c.y);
        }

        // ---------------- teamwork ----------------

        public bool RollCallout() => Chance(Profile.calloutChance / team);
        public float SampleCalloutDelay() => Profile.calloutDelay.Sample() * team;

        /// <summary>Random flat offset for a called-out position.</summary>
        public Vector3 SampleCalloutError()
        {
            float r = Profile.calloutError * team;
            if (r <= 0f) return Vector3.zero;
            Vector2 c = Random.insideUnitCircle * r;
            return new Vector3(c.x, 0f, c.y);
        }

        // ---------------- decisions ----------------

        public float SampleHesitation() => Profile.hesitation.Sample() * decide;
    }

    /// <summary>
    /// Turns a bot's view toward where it wants to look the way a person moves a mouse: it speeds up, eases in and can
    /// swing a little past before settling, with a slow hand wobble while aiming. With Aim Settle Time = 0 it is the
    /// original robot turn (constant speed, stops dead on target).
    /// </summary>
    public class HumanAim
    {
        float yawVel, pitchVel; // deg/s
        readonly float wobbleSeed = Random.Range(0f, 1000f);

        /// <summary>Drop any turning momentum (the bot stopped turning on purpose).</summary>
        public void Stop() => yawVel = pitchVel = 0f;

        /// <summary>This frame's (yaw, pitch) change in degrees.</summary>
        public Vector2 Step(BotSkill s, float yaw, float pitch, float targetYaw, float targetPitch, bool aiming, float dt)
        {
            float max = s.MaxTurnSpeed;
            float settle = s.AimSettleTime;
            if (settle <= 0f)
            {
                yawVel = pitchVel = 0f;
                return new Vector2(Mathf.Clamp(Mathf.DeltaAngle(yaw, targetYaw), -max * dt, max * dt),
                                   Mathf.Clamp(Mathf.DeltaAngle(pitch, targetPitch), -max * dt, max * dt));
            }
            if (aiming && s.HandWobble > 0f)
            {
                float t = Time.time * 0.9f;
                targetYaw += (Mathf.PerlinNoise(wobbleSeed, t) - 0.5f) * 2f * s.HandWobble;
                targetPitch += (Mathf.PerlinNoise(wobbleSeed + 37f, t) - 0.5f) * 2f * s.HandWobble;
            }
            // Damped spring: damping from the overshoot, stiffness so it settles (within 2%) in `settle` seconds.
            float os = Mathf.Clamp(s.AimOvershoot, 0.001f, 0.9f);
            float ln = Mathf.Log(os);
            float zeta = -ln / Mathf.Sqrt(Mathf.PI * Mathf.PI + ln * ln);
            float omega = 4f / (zeta * Mathf.Max(settle, 0.03f));
            // small sub-steps keep it stable at any frame rate
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * omega / 0.2f), 1, 200);
            float h = dt / steps, dy = 0f, dp = 0f;
            for (int k = 0; k < steps; k++)
            {
                float ey = Mathf.DeltaAngle(yaw + dy, targetYaw), ep = Mathf.DeltaAngle(pitch + dp, targetPitch);
                yawVel = Mathf.Clamp(yawVel + (omega * omega * ey - 2f * zeta * omega * yawVel) * h, -max, max);
                pitchVel = Mathf.Clamp(pitchVel + (omega * omega * ep - 2f * zeta * omega * pitchVel) * h, -max, max);
                dy += yawVel * h;
                dp += pitchVel * h;
            }
            return new Vector2(dy, dp);
        }
    }
}
