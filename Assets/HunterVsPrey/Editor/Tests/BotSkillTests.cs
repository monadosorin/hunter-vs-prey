using NUnit.Framework;
using UnityEngine;

namespace HunterVsPrey.EditorTests
{
    /// <summary>The bot-profile maths: Robot must equal the original bots, Human must add the agreed delays and mistakes.</summary>
    public class BotSkillTests
    {
        static BotSkill Skill(BotProfile.Preset preset, float variation = 0f)
        {
            var p = BotProfile.Create(preset);
            p.variation = variation;
            return new BotSkill(p);
        }

        [Test]
        public void Robot_MatchesTheOriginalBots()
        {
            var s = Skill(BotProfile.Preset.Robot);
            for (int k = 0; k < 200; k++)
            {
                float r = s.SampleReaction();
                Assert.That(r, Is.InRange(Perception.ReactionMin, Perception.ReactionMax));
                float d = s.SampleCalloutDelay();
                Assert.That(d, Is.InRange(0.8f, 1.4f));
                Assert.IsTrue(s.RollCallout());
                Assert.IsFalse(s.RollEarlySwing());
                Assert.IsFalse(s.RollSwingAtFlashing());
            }
            Assert.AreEqual(0f, s.NoticeDelay(55f, 40f, true));
            Assert.AreEqual(0.3f, s.MissAt(0f), 1e-6f);
            Assert.AreEqual(0.3f, s.MissAt(30f), 1e-6f);
            Assert.AreEqual(1f, s.SampleLead());
            Assert.AreEqual(2.5f, s.FireWithin);
            Assert.AreEqual(0f, s.SampleSwingDelay());
            Assert.AreEqual(1f, s.ChaseLead);
            Assert.AreEqual(Vector3.zero, s.SampleCalloutError());
            Assert.AreEqual(0f, s.SampleHesitation());
            Assert.AreEqual(320f, s.MaxTurnSpeed);
            Assert.AreEqual(0f, s.AimSettleTime);
            Assert.AreEqual(Vision.Fov, s.Fov);
            Assert.AreEqual(Vision.Range, s.Range);
        }

        [Test]
        public void Human_SeesLikeAPlayer()
        {
            var s = Skill(BotProfile.Preset.Human);
            // a player's screen: 80° vertical camera at 16:9 → about 112° wide
            float screenWidth = 2f * Mathf.Atan(Mathf.Tan(40f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
            Assert.AreEqual(screenWidth, s.Fov, 1f);
            Assert.That(s.Range, Is.GreaterThan(Vision.Range));
        }

        [Test]
        public void Human_StillPreyFarAtTheEdgeOfView_TakesAboutASecondToNotice()
        {
            var s = Skill(BotProfile.Preset.Human);
            // edge of view (+0.3) + 30 m (+0.3) + standing still (+0.3)
            Assert.AreEqual(0.9f, s.NoticeDelay(s.Fov * 0.5f, 30f, true), 1e-4f);
            Assert.AreEqual(0f, s.NoticeDelay(0f, 0f, false), 1e-6f);
            for (int k = 0; k < 100; k++) Assert.That(s.SampleReaction(), Is.InRange(0.25f, 0.4f));
        }

        [Test]
        public void Human_MissesMoreAtRange()
        {
            var s = Skill(BotProfile.Preset.Human);
            Assert.AreEqual(0.2f, s.MissAt(0f), 1e-5f);
            Assert.AreEqual(0.9f, s.MissAt(20f), 1e-5f);
            for (int k = 0; k < 100; k++) Assert.That(s.SampleLead(), Is.InRange(0.4f, 0.9f));
        }

        [Test]
        public void Xray_RobotKnowsEveryoneLive_HumanReadsOneMarkerAtATime()
        {
            Assert.IsTrue(Skill(BotProfile.Preset.Robot).XrayInstant);
            var s = Skill(BotProfile.Preset.Human);
            Assert.IsFalse(s.XrayInstant);
            for (int k = 0; k < 100; k++)
            {
                Assert.That(s.SampleXrayRead(), Is.InRange(0.8f, 1.2f));
                Assert.That(s.SampleXrayEdgeError(20f).magnitude, Is.LessThanOrEqualTo(0.15f * 20f + 1e-4f));
            }
            // a 3 s X-Ray with ~0.3 s to react: at most 3 of the 4 Prey get read
            Assert.That((HunterActor.XrayDuration - 0.25f) / 0.8f, Is.LessThan(4f));
        }

        [Test]
        public void Variation_StaysWithinTheSpread()
        {
            for (int k = 0; k < 50; k++)
            {
                var s = Skill(BotProfile.Preset.Human, 0.2f);
                float notice = s.NoticeDelay(s.Fov * 0.5f, 30f, true);
                Assert.That(notice, Is.InRange(0.9f * 0.8f - 1e-4f, 0.9f * 1.2f + 1e-4f));
            }
        }

        [Test]
        public void RobotAim_TurnsAtFixedSpeedAndStopsOnTarget()
        {
            var s = Skill(BotProfile.Preset.Robot);
            var aim = new HumanAim();
            Vector2 big = aim.Step(s, 0f, 0f, 90f, 0f, true, 0.1f);
            Assert.AreEqual(32f, big.x, 1e-4f); // 320 deg/s × 0.1 s
            Vector2 small = aim.Step(s, 0f, 0f, 5f, -3f, true, 0.1f);
            Assert.AreEqual(5f, small.x, 1e-4f);
            Assert.AreEqual(-3f, small.y, 1e-4f);
        }

        [Test]
        public void HumanAim_OvershootsALittleThenSettles([Values(1f / 60f, 1f / 20f)] float dt)
        {
            var p = BotProfile.Create(BotProfile.Preset.Human);
            p.handWobble = 0f; // keep the test deterministic
            var s = new BotSkill(p);
            var aim = new HumanAim();
            float yaw = 0f, peak = 0f;
            for (float t = 0f; t < 1.5f; t += dt)
            {
                yaw += aim.Step(s, yaw, 0f, 10f, 0f, true, dt).x;
                peak = Mathf.Max(peak, yaw);
            }
            Assert.That(peak, Is.GreaterThan(10.3f), "should swing a little past the target");
            Assert.That(peak, Is.LessThan(12f), "but not by much");
            Assert.AreEqual(10f, yaw, 0.05f, "and settle on it");
        }
    }

    /// <summary>The Prey's fuzzy "is that Hunter still chasing me?" and the district names used in callouts.</summary>
    public class ChaseMemoryTests
    {
        static float Belief(float secondsSinceSeen, float gap, float routeTurned) =>
            PreyBot.ChaseFis.Evaluate(secondsSinceSeen, gap, routeTurned);

        [Test]
        public void JustLostSight_StillSure() => Assert.That(Belief(1f, 10f, 0f), Is.GreaterThan(0.6f));

        [Test]
        public void CloseBehindAndRanStraight_StillSureAfterAFewSeconds() => Assert.That(Belief(4f, 4f, 10f), Is.GreaterThan(0.6f));

        [Test]
        public void LostItRoundACorner_NotSureAnyMore() => Assert.That(Belief(5f, 15f, 90f), Is.LessThan(0.35f));

        [Test]
        public void LongAgo_NotSure() => Assert.That(Belief(13f, 15f, 0f), Is.LessThan(0.35f));

        [Test]
        public void TurningACornerLowersTheBelief() => Assert.That(Belief(5f, 6f, 90f), Is.LessThan(Belief(5f, 6f, 0f)));

        [Test]
        public void DistrictNames_MatchTheMap()
        {
            Assert.AreEqual("Plaza", Arena.DistrictName(Vector3.zero));
            Assert.AreEqual("Market", Arena.DistrictName(new Vector3(32f, 0f, 0f)));
            Assert.AreEqual("Warehouse", Arena.DistrictName(new Vector3(-32f, 0f, 32f)));
            Assert.AreEqual("Train yard", Arena.DistrictName(new Vector3(0f, 0f, -45f)));
            Assert.AreEqual("Construction site", Arena.DistrictName(new Vector3(40f, 0f, -40f)));
        }
    }
}
