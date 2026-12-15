using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    [System.Serializable]
    public sealed class PastryMotionView
    {
        [Header("待機（時計回り）")]
        [SerializeField, Range(0, .075f)] float idleRadius = .036f;
        [SerializeField, Range(.1f, .8f)] float secondsPerSide = .29f;
        [SerializeField, Range(0, .8f)] float cornerPause = .42f;
        [Header("歩行とジャンプ")]
        [SerializeField, Range(1, 5)] float cyclesPerSecond = 2.55f;
        [SerializeField, Range(0, 48)] float strideDegrees = 34;
        [SerializeField, Range(0, .16f)] float compression = .105f;
        [Header("クリーム砲とタンク")]
        [SerializeField, Range(0, .12f)] float recoil = .076f;
        [SerializeField, Range(.05f, .4f)] float recovery = .14f;
        [SerializeField, Range(0, 12)] float creamTilt = 7;

        readonly PastryMotionModel pose = new();
        Transform body, head, left, right, cream, legL, legR;
        Vector3 bodyBase, rightBase, legLBase, legRBase;
        MeshFilter hose;
        Mesh original, flexible;
        Vector3[] rest, bent;
        float[] weights;
        float swing;

        public void Bind(Transform robot)
        {
            body = robot.Find("Body");
            head = body.Find("Head");
            left = body.Find("LeftArm");
            right = body.Find("RightArm");
            cream = body.Find("Reservoir/Cream");
            legL = robot.Find("LeftLeg");
            legR = robot.Find("RightLeg");
            bodyBase = body.localPosition;
            rightBase = right.localPosition;
            legLBase = legL.localPosition;
            legRBase = legR.localPosition;

            // Bend the nozzle end only. Never modify the shared prefab mesh.
            hose = body.Find("CreamHose").GetComponent<MeshFilter>();
            original = hose.sharedMesh;
            flexible = Object.Instantiate(original);
            flexible.MarkDynamic();
            hose.sharedMesh = flexible;
            rest = original.vertices;
            bent = new Vector3[rest.Length];
            weights = new float[rest.Length];
            for (int i = 0; i < rest.Length; i++)
                weights[i] = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.39f, -.18f, rest[i].z))
                             * Mathf.InverseLerp(.21f, .39f, rest[i].x);
        }

        public void Fired() => pose.Fire();

        public void Animate(Vector3 velocity, bool grounded, float dt)
        {
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            pose.Step(speed, velocity.y, grounded, dt, secondsPerSide, cornerPause,
                      cyclesPerSecond, recovery);
            float wave = Mathf.Sin(pose.Phase);
            float lift = Mathf.Cos(pose.Phase);
            float down = compression * pose.Crouch;
            swing = wave * pose.Walk;
            float bounce = .035f * lift * lift * pose.Walk;
            body.localPosition = bodyBase + new Vector3(pose.Idle.x * idleRadius,
                pose.Idle.y * idleRadius + bounce - down, 0);
            body.localRotation = Quaternion.Euler(5 * pose.Walk + 9 * pose.Crouch, 0, -4 * swing);
            head.localRotation = Quaternion.Euler(-4 * pose.Crouch, 0, 3 * swing - pose.Idle.x * 1.8f);
            left.localRotation = Quaternion.Euler(strideDegrees * swing, 0, -24 * pose.Air);
            cream.localRotation = Quaternion.Euler(creamTilt * (pose.Kick - pose.Crouch),
                0, Mathf.Clamp(pose.Sway, -1, 1) * creamTilt);
            Leg(legL, legLBase, swing, lift, -1);
            Leg(legR, legRBase, -swing, -lift, 1);
            right.localPosition = rightBase;
        }

        void Leg(Transform leg, Vector3 origin, float step, float lift, int side)
        {
            float angle = -strideDegrees * step + side * 29 * pose.Air;
            leg.localRotation = Quaternion.Euler(angle, 0, 0);
            leg.localPosition = origin + Vector3.up * (.095f * Mathf.Max(0, lift) * pose.Walk
                + pose.Air * .07f + .045f * Mathf.Abs(step));
        }

        // Called after the cannon has finished aiming and spawning the shot.
        public void FinishPose(bool aiming)
        {
            if (!aiming) right.localRotation = Quaternion.Euler(-strideDegrees * .55f * swing, 0, 8 * pose.Air);
            right.localPosition = rightBase - right.localRotation * Vector3.forward * (pose.Kick * recoil);
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 end = right.localPosition + right.localRotation * (rest[i] - rightBase);
                bent[i] = Vector3.Lerp(rest[i], end, weights[i]);
            }
            flexible.vertices = bent;
            flexible.RecalculateBounds();
        }

        public void ResetPose()
        {
            if (!body) return;
            body.localPosition = bodyBase;
            right.localPosition = rightBase;
            legL.localPosition = legLBase;
            legR.localPosition = legRBase;
            body.localRotation = head.localRotation = left.localRotation = right.localRotation =
                legL.localRotation = legR.localRotation = cream.localRotation = Quaternion.identity;
            flexible.vertices = rest;
        }

        public void Dispose()
        {
            if (hose) hose.sharedMesh = original;
            if (!flexible) return;
            if (Application.isPlaying) Object.Destroy(flexible);
            else Object.DestroyImmediate(flexible);
        }
    }
}
