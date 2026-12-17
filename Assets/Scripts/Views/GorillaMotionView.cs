using UnityEngine;

namespace CatchAndDecorate.Views
{
    [DisallowMultipleComponent]
    public sealed partial class GorillaMotionView : MonoBehaviour
    {
        [Header("待機")]
        [SerializeField, InspectorName("呼吸の周期（秒）"), Range(1.5f, 6f)]
        [Tooltip("胸が上がって元に戻るまでの秒数です。")]
        float breathSeconds = 3.2f;
        [SerializeField, InspectorName("胸の上下幅（m）"), Range(0, .14f)]
        [Tooltip("待機時の胸の上下幅です。拳は床に残ります。")]
        float breathHeight = .12f;

        [Header("歩行")]
        [SerializeField, InspectorName("一歩の距離（m）"), Range(.65f, 1.25f)]
        [Tooltip("左右の着地間の移動距離です。移動速度は変更しません。")]
        float stepLength = 1.05f;
        [SerializeField, InspectorName("拳を上げる高さ（m）"), Range(.1f, .7f)]
        [Tooltip("踏み出した拳の最大の高さです。")]
        float handLift = .42f;
        [SerializeField, InspectorName("足を上げる高さ（m）"), Range(.05f, .4f)]
        [Tooltip("踏み出した足の最大の高さです。")]
        float footLift = .24f;
        [SerializeField, InspectorName("左右への重心移動（m）"), Range(0, .2f)]
        [Tooltip("一歩ずつ腰を左右に揺らす幅です。")]
        float sway = .12f;

        [Header("通常攻撃")]
        [SerializeField, InspectorName("下薙ぎ払い（秒）"), Range(.7f, 4)]
        [Tooltip("振りかぶりから構えに戻るまでの時間です。")]
        float sweepSeconds = 1.9f;
        [SerializeField, InspectorName("踏み込みパンチ（秒）"), Range(.6f, 4)]
        [Tooltip("拳を引いてから踏み込んだ足を戻すまでの時間です。")]
        float punchSeconds = 1.5f;
        [SerializeField, InspectorName("飛びかかり（秒）"), Range(1, 5)]
        [Tooltip("しゃがみ込みから両拳を叩きつけて復帰するまでの時間です。")]
        float leapSeconds = 2.1f;
        [SerializeField, InspectorName("跳躍の高さ（m）"), Range(.5f, 4)]
        [Tooltip("モデルの腰を持ち上げる高さです。ルート座標には影響しません。")]
        float leapHeight = 1.9f;

        GorillaAttack current;
        float elapsed, duration;
        bool leftHand;
        public float AttackProgress => duration > 0 ? elapsed / duration : 0;
        public bool IsAttacking => elapsed < duration || RampageStage != GorillaRampageStage.None;

        public bool TryPlayAttack(GorillaAttack attack, bool useLeftHand = false)
        {
            if (!isActiveAndEnabled || IsAttacking) return false;
            switch (attack)
            {
                case GorillaAttack.LowSweep: duration = sweepSeconds; break;
                case GorillaAttack.StepPunch: duration = punchSeconds; break;
                case GorillaAttack.LeapSlam: duration = leapSeconds; break;
                default: return false;
            }
            current = attack;
            elapsed = 0;
            leftHand = useLeftHand;
            return true;
        }

#if UNITY_EDITOR
        [ContextMenu("再生中の確認/下薙ぎ払い")]
        void TestSweep() { if (Application.isPlaying) TryPlayAttack(GorillaAttack.LowSweep); }
        [ContextMenu("再生中の確認/右パンチ")]
        void TestRight() { if (Application.isPlaying) TryPlayAttack(GorillaAttack.StepPunch); }
        [ContextMenu("再生中の確認/左パンチ")]
        void TestLeft() { if (Application.isPlaying) TryPlayAttack(GorillaAttack.StepPunch, true); }
        [ContextMenu("再生中の確認/飛びかかり")]
        void TestLeap() { if (Application.isPlaying) TryPlayAttack(GorillaAttack.LeapSlam); }
#endif

        Transform hips, chest, head;
        Vector3 hipsRest, chestRest, previous;
        Limb leftArm, rightArm, leftLeg, rightLeg;
        float phase, breathing, walking;

        void OnEnable()
        {
            hips = transform.Find("Hips");
            chest = hips.Find("Chest");
            head = chest.Find("Head");
            hipsRest = hips.localPosition;
            chestRest = chest.localPosition;
            leftArm = new Limb(transform, chest, "LeftShoulder/LeftElbow/LeftWrist");
            rightArm = new Limb(transform, chest, "RightShoulder/RightElbow/RightWrist");
            leftLeg = new Limb(transform, hips, "LeftHip/LeftKnee/LeftFoot");
            rightLeg = new Limb(transform, hips, "RightHip/RightKnee/RightFoot");
            previous = transform.position;
            phase = breathing = walking = 0;
        }

        void OnDisable() => CancelActions();

        internal void CancelActions()
        {
            RampageStage = GorillaRampageStage.None;
            duration = elapsed = 0;
            stageTime = spinAngle = stopAngle = 0;
            phase = breathing = walking = 0;
            previous = transform.position;
            if (!hips) return;
            hips.localRotation = Quaternion.identity;
            hips.localPosition = hipsRest;
            chest.localPosition = chestRest;
            chest.localRotation = head.localRotation = Quaternion.identity;
            leftArm.Reset();
            rightArm.Reset();
            leftLeg.Reset();
            rightLeg.Reset();
        }

        internal CreamTarget Coating { get; set; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || (Coating && Coating.Frozen)) return;
            Vector3 delta = transform.InverseTransformVector(transform.position - previous);
            previous = transform.position;
            delta.y = 0;
            Advance(delta, dt);
        }

        void Advance(Vector3 delta, float dt)
        {
            float distance = delta.magnitude;
            if (distance > stepLength) distance = 0; // Ignore teleports.
            walking = Mathf.MoveTowards(walking, distance > dt * .02f ? 1 : 0, dt * 5);
            phase = Mathf.Repeat(phase + (delta.z < 0 ? -distance : distance) / (2 * stepLength), 1);
            breathing = Mathf.Repeat(breathing + dt / breathSeconds, 1);
            if (RampageStage != GorillaRampageStage.None)
            {
                hips.localRotation = Quaternion.identity;
                AdvanceRampage(dt);
                if (RampageStage != GorillaRampageStage.None)
                {
                    PoseRampage();
                    return;
                }
            }
            if (IsAttacking) elapsed = Mathf.Min(duration, elapsed + dt);
            Pose();
        }

        void Pose()
        {
            float angle = phase * 2 * Mathf.PI;
            float shift = Mathf.Sin(angle) * walking;
            float load = Mathf.Cos(2 * angle) * walking;
            float inhale = Mathf.Sin(breathing * 2 * Mathf.PI) * (1 - walking);
            hips.localPosition = hipsRest + new Vector3(shift * sway, -.105f * walking - .052f * load, 0);
            chest.localPosition = chestRest + Vector3.up * (.5f * inhale * breathHeight - .04f * walking);
            chest.localRotation = Quaternion.Euler(-.9f * inhale + 2 * walking, -5 * Mathf.Cos(angle) * walking, 2 * shift);
            head.localRotation = Quaternion.Euler(1.8f * inhale + 2.5f * load, 3 * Mathf.Cos(angle) * walking, -2 * shift);
            GorillaAttackPose attack = IsAttacking
                ? GorillaAttackPose.Sample(current, elapsed / duration, leapHeight) : default;
            float w = attack.weight;
            float side = leftHand ? -1 : 1;
            float opposite = Mathf.Repeat(phase + .5f, 1);
            if (w > 0)
            {
                attack.body.x *= side;
                hips.localPosition = Vector3.Lerp(hips.localPosition, hipsRest + attack.body, w);
                chest.localPosition = Vector3.Lerp(chest.localPosition, chestRest, w);
                chest.localRotation = Quaternion.Slerp(chest.localRotation,
                    Quaternion.Euler(attack.pitch, side * attack.yaw, side * attack.roll), w);
                head.localRotation = Quaternion.Slerp(head.localRotation,
                    Quaternion.Euler(-.65f * attack.pitch, -side * attack.yaw * .7f, 0), w);
            }
            AnimateSide(-1, leftArm, leftLeg, phase, opposite, attack, side);
            AnimateSide(1, rightArm, rightLeg, opposite, phase, attack, side);
        }

        void AnimateSide(int sign, Limb arm, Limb leg, float armCycle, float legCycle,
            GorillaAttackPose attack, float side)
        {
            bool active = attack.bothHands || sign == side;
            Vector3 target = active ? attack.fist : attack.support;
            target.x *= attack.bothHands ? sign : side;
            float w = attack.weight;
            arm.Place(transform, Vector3.Lerp(Step(armCycle, handLift), target - arm.Home, w),
                active ? w * attack.fistPitch : 0, w);
            leg.Place(transform, Vector3.Lerp(Step(legCycle, footLift), active ? attack.step : Vector3.zero, w));
        }

        Vector3 Step(float cycle, float height)
        {
            // Linear ground travel cancels forward movement. Swing returns the limb over the floor.
            float t = 2 * cycle;
            float forward = .5f - t;
            float lift = 0;
            if (t > 1)
            {
                float u = t - 1;
                forward += 2 * Mathf.SmoothStep(0, 1, u);
                lift = Mathf.Sin(Mathf.PI * u);
            }
            return walking * new Vector3(0, height * lift * lift, stepLength * forward);
        }

        // Solve in prefab space. Preserve the original bend plane and keep the palm/sole level.
        sealed class Limb
        {
            readonly Transform upper, lower, end;
            readonly Vector3 endRest, home, bend, upperAxis, lowerAxis;
            readonly float a, b;

            public Limb(Transform root, Transform parent, string path)
            {
                end = parent.Find(path);
                endRest = end.localPosition;
                lower = end.parent;
                upper = lower.parent;
                home = root.InverseTransformPoint(end.position);
                Vector3 start = root.InverseTransformPoint(upper.position);
                Vector3 joint = root.InverseTransformPoint(lower.position);
                upperAxis = joint - start;
                lowerAxis = home - joint;
                bend = Vector3.ProjectOnPlane(upperAxis, home - start).normalized;
                a = upperAxis.magnitude;
                b = lowerAxis.magnitude;
            }

            public Vector3 Home => home;

            public void Place(Transform root, Vector3 offset, float pitch = 0, float limitStretch = 0)
            {
                Vector3 reach = home + offset - root.InverseTransformPoint(upper.position);
                float length = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
                Vector3 axis = reach.normalized;
                float along = (a * a - b * b + length * length) / (2 * length);
                Vector3 joint = axis * along + Vector3.ProjectOnPlane(bend, axis).normalized *
                    Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
                upper.rotation = root.rotation * Quaternion.FromToRotation(upperAxis, joint);
                lower.rotation = root.rotation * Quaternion.FromToRotation(lowerAxis, axis * length - joint);
                end.rotation = root.rotation * Quaternion.Euler(pitch, 0, 0);
                if (limitStretch > 0 && reach.magnitude > length)
                    offset -= axis * ((reach.magnitude - length) * limitStretch);
                // The short hind legs occasionally reach full extension at the end of a stride.
                end.position = root.TransformPoint(home + offset);
            }

            public void RollWrist(Transform root, float degrees)
            {
                end.rotation = root.rotation * Quaternion.Euler(0, 0, degrees);
            }

            public void Reset()
            {
                upper.localRotation = lower.localRotation = end.localRotation = Quaternion.identity;
                end.localPosition = endRest;
            }
        }
    }
}
