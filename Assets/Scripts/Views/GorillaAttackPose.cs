using UnityEngine;
using static UnityEngine.Mathf;

namespace CatchAndDecorate.Views
{
    public enum GorillaAttack { LowSweep, StepPunch, LeapSlam }

    // Visual poses only. The controller owns horizontal travel, targeting and hit detection.
    internal struct GorillaAttackPose
    {
        public float weight, pitch, yaw, roll, fistPitch;
        public Vector3 body, fist, step, support;
        public bool bothHands;

        static float Ease(float t, float start, float end) =>
            SmoothStep(0, 1, InverseLerp(start, end, t));

        public static GorillaAttackPose Sample(GorillaAttack attack, float t, float height)
        {
            var pose = new GorillaAttackPose();
            switch (attack)
            {
                case GorillaAttack.LowSweep:
                    // Twist away, then bring the low fist around the front in an arc.
                    float sweep = Ease(t, .39f, .69f);
                    float arc = Sin(PI * sweep);
                    pose.weight = Ease(t, 0, .33f) * (1 - Ease(t, .71f, 1));
                    pose.body = new Vector3(.18f, -.35f, .18f);
                    pose.pitch = 22;
                    pose.yaw = Lerp(32, -60, sweep);
                    pose.roll = -10;
                    pose.fist = new Vector3(Lerp(4.72f, -1.48f, sweep), 1.51f, .32f + 3.35f * sweep + 2.03f * arc);
                    pose.support = new Vector3(-3.4f, 2.65f, -.12f);
                    break;

                case GorillaAttack.StepPunch:
                    float strike = Ease(t, .41f, .57f);
                    float step = Ease(t, .32f, .54f);
                    pose.weight = Ease(t, 0, .34f) * (1 - Ease(t, .68f, 1));
                    pose.body = new Vector3(.12f, -.23f, Lerp(-.16f, .65f, step));
                    pose.pitch = 4 + 18 * strike;
                    pose.yaw = Lerp(26, -31, strike);
                    pose.roll = -5;
                    pose.step = new Vector3(0, .3f * Sin(PI * step) + .13f * Sin(PI * Ease(t, .68f, 1)), 1.02f * step);
                    pose.fist = Vector3.Lerp(new Vector3(3.6f, 3.42f, .32f), new Vector3(.54f, 2.25f, 5.42f), strike);
                    pose.fistPitch = -68;
                    pose.support = new Vector3(-2.78f, 2.15f, 1.09f - strike * 1.5f);
                    break;

                case GorillaAttack.LeapSlam:
                    float air = InverseLerp(.26f, .72f, t);
                    float jump = 4 * air * (1 - air);
                    float raise = Ease(t, .21f, .46f) * (1 - Ease(t, .54f, .72f));
                    float squat = 1 - Ease(t, .19f, .3f) + Ease(t, .64f, .76f);
                    pose.weight = Ease(t, 0, .2f) * (1 - Ease(t, .8f, 1));
                    pose.bothHands = true;
                    pose.body = new Vector3(0, height * jump - .42f * squat, .24f * squat);
                    pose.pitch = 24 * squat - 9 * raise;
                    pose.step = new Vector3(0, (height + .35f) * jump, -.31f * jump);
                    pose.fist = new Vector3(2.31f - .86f * air, 1.502f + height * jump + 4.65f * raise, 2.3f + 1.28f * air);
                    pose.fistPitch = -82 * raise;
                    break;
            }
            return pose;
        }
    }
}
