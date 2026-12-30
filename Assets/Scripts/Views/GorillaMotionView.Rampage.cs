using UnityEngine;
using static UnityEngine.Mathf;

namespace CatchAndDecorate.Views
{
    public enum GorillaRampageStage { None, Threat, Spin, Fall, Exhausted, Rise }

    // Keep the spin on the model so navigation remains independent of facing.
    public sealed partial class GorillaMotionView
    {
        [Header("威嚇・暴走・疲労")]
        [SerializeField, InspectorName("威嚇時間（秒）"), Range(1, 4)]
        [Tooltip("胸を交互に叩いて両腕を開くまでの時間です。")]
        float threatSeconds = 2;
        [SerializeField, InspectorName("最大回転時間（秒）"), Range(1, 15)]
        [Tooltip("壁への衝突を通知すると時間が残っていても転倒します。")]
        float spinSeconds = 8;
        [SerializeField, InspectorName("毎秒の回転数"), Range(.5f, 2.5f)]
        [Tooltip("モデルだけを回転させます。進行方向には影響しません。")]
        float turnsPerSecond = 1.15f;
        [SerializeField, InspectorName("疲労時間（秒）"), Range(.5f, 10)]
        [Tooltip("倒れきってから仰向けで息を整える時間です。")]
        float restSeconds = 5;
        [SerializeField, InspectorName("起き上がり時間（秒）"), Range(.6f, 3)]
        [Tooltip("頭を起こしてから両拳を床に戻すまでの時間です。")]
        float riseSeconds = 1.35f;

        public GorillaRampageStage RampageStage { get; private set; }
        float stageTime, spinAngle, stopAngle;
        float accelerationSeconds = .48f;

        internal void ConfigureSpinner(float drum, float spin, float acceleration, float turns, float rest)
        {
            threatSeconds = drum;
            spinSeconds = spin;
            accelerationSeconds = Mathf.Clamp(acceleration, .01f, spin);
            turnsPerSecond = turns;
            restSeconds = rest;
        }

        internal float SpinFraction => SmoothStep(0, 1, stageTime / accelerationSeconds);
        internal float SpinStepDegrees { get; private set; }

        const float FallSeconds = 1.12f;

        public bool TryStartRampage()
        {
            if (!isActiveAndEnabled || IsAttacking) return false;
            RampageStage = GorillaRampageStage.Threat;
            stageTime = spinAngle = 0;
            return true;
        }

        public bool NotifyWallImpact()
        {
            if (RampageStage != GorillaRampageStage.Spin) return false;
            StartFall();
            return true;
        }

#if UNITY_EDITOR
        [ContextMenu("再生中の確認/威嚇から暴走")]
        void TestRampage() { if (Application.isPlaying) TryStartRampage(); }
        [ContextMenu("再生中の確認/壁への衝突")]
        void TestImpact() { if (Application.isPlaying) NotifyWallImpact(); }
#endif

        void StartFall()
        {
            RampageStage = GorillaRampageStage.Fall;
            stageTime = 0;
            stopAngle = 360 * Ceil((spinAngle - 1e-3f) / 360);
        }

        void AdvanceRampage(float dt)
        {
            SpinStepDegrees = 0;
            stageTime += dt;
            switch (RampageStage)
            {
                case GorillaRampageStage.Threat:
                    if (stageTime < threatSeconds) return;
                    RampageStage = GorillaRampageStage.Spin;
                    break;
                case GorillaRampageStage.Spin:
                    SpinStepDegrees = dt * 360 * turnsPerSecond * SpinFraction;
                    spinAngle = Repeat(spinAngle + SpinStepDegrees, 360);
                    if (stageTime >= spinSeconds) StartFall();
                    return;
                case GorillaRampageStage.Fall:
                    if (stageTime < FallSeconds) return;
                    RampageStage = GorillaRampageStage.Exhausted;
                    break;
                case GorillaRampageStage.Exhausted:
                    if (stageTime < restSeconds) return;
                    RampageStage = GorillaRampageStage.Rise;
                    break;
                case GorillaRampageStage.Rise:
                    if (stageTime < riseSeconds) return;
                    RampageStage = GorillaRampageStage.None;
                    break;
                default: return;
            }
            stageTime = 0;
        }

        static float Ramp(float t, float start, float finish) =>
            SmoothStep(0, 1, InverseLerp(start, finish, t));

        void PoseRampage()
        {
            float weight = 1, spread = 1, down = 0, yaw = spinAngle;
            float beat = 0, bounce = 0, breath = 0, sitUp = 0;
            switch (RampageStage)
            {
                case GorillaRampageStage.Threat:
                    float t = stageTime / threatSeconds;
                    weight = Ramp(t, 0, .24f);
                    spread = Ramp(t, .68f, 1);
                    beat = Sin((t - .2f) * 8 * PI) * (1 - spread);
                    break;
                case GorillaRampageStage.Fall:
                    float brake = Clamp01(stageTime / .58f);
                    yaw = Lerp(spinAngle, stopAngle, brake * (2 - brake));
                    down = Pow(InverseLerp(.34f, .85f, stageTime), 2);
                    bounce = .13f * Sin(PI * InverseLerp(.85f, FallSeconds, stageTime));
                    break;
                case GorillaRampageStage.Exhausted:
                    down = 1;
                    yaw = 0;
                    breath = (1 - Cos(stageTime * 2 * PI / 1.45f)) * .5f *
                        Ramp(stageTime, 0, .24f) * (1 - Ramp(stageTime, restSeconds - .24f, restSeconds));
                    break;
                case GorillaRampageStage.Rise:
                    float rise = stageTime / riseSeconds;
                    down = 1 - Ramp(rise, .1f, .79f);
                    sitUp = Sin(PI * rise);
                    weight = 1 - Ramp(rise, .4f, 1);
                    yaw = 0;
                    break;
            }

            float drum = (1 - spread) * weight;
            float turn = spread * (1 - down) * weight;
            float armDrop = RampageStage == GorillaRampageStage.Rise ? Max(down, sitUp) : down;
            float stride = Sin(yaw * Deg2Rad * 2) * turn;
            chest.localPosition = chestRest + Vector3.forward * (.075f * breath);
            chest.localRotation = Quaternion.Euler(-5 * drum + 16 * sitUp, 6 * beat * drum, 0);
            head.localRotation = Quaternion.Euler(-12 * drum + 3 * breath + 15 * sitUp, 0, 8 * down);
            RampageArm(leftArm, -1, weight, spread, armDrop, beat);
            RampageArm(rightArm, 1, weight, spread, armDrop, beat);
            leftLeg.Place(transform, Vector3.up * (.18f * Max(0, stride)));
            rightLeg.Place(transform, Vector3.up * (.18f * Max(0, -stride)));

            // Tip about the hips. Move the pivot down as the back reaches the floor.
            float angle = 90 * down;
            float y = Max(hipsRest.y * Cos(angle * Deg2Rad) + .4f * Sin(angle * Deg2Rad),
                          1.135f * Sin(angle * Deg2Rad));
            hips.localPosition = new Vector3(0, y + bounce, -1.1f * down);
            hips.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-angle, 0, 0);
        }

        void RampageArm(Limb arm, int sign, float weight, float spread, float down, float beat)
        {
            float strike = .5f + .5f * sign * beat;
            Vector3 drum = new Vector3(sign * Lerp(2.85f, 1.48f, strike), 3.75f, 2.8f - 1.16f * strike);
            Vector3 extended = new Vector3(sign * 5.07f, 3.94f, .34f);
            Vector3 relaxed = new Vector3(sign * 4.18f, 1.99f, -.12f);
            Vector3 target = Vector3.Lerp(Vector3.Lerp(drum, extended, spread), relaxed, down);
            arm.Place(transform, (target - arm.Home) * weight, 0, weight);
            arm.RollWrist(transform, sign * weight * Lerp(Lerp(-48, 90, spread), 38, down));
        }
    }
}
