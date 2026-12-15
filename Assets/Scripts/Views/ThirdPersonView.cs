using UnityEngine;
using CatchAndDecorate.Models;

namespace CatchAndDecorate.Views
{
    public sealed class ThirdPersonView
    {
        readonly CharacterController motor;
        readonly Transform robot, camera;
        readonly Renderer[] renderers;
        readonly RaycastHit[] hits = new RaycastHit[32];
        float arm;
        bool hidden;
        public bool Grounded => motor.isGrounded;

        public ThirdPersonView(CharacterController motor, Transform robot, Camera lens)
        {
            this.motor = motor;
            this.robot = robot;
            camera = lens.transform;
            renderers = robot.GetComponentsInChildren<Renderer>();
        }

        public void Move(FirstPersonModel motion, float turnStep, Vector3 push = default)
        {
            var player = motor.transform;
            var facing = robot.rotation;
            player.Rotate(0, motion.YawDelta, 0);
            Vector3 step = player.TransformDirection(motion.LocalDisplacement);
            var flags = motor.Move(step + push);
            if ((flags & CollisionFlags.Above) != 0) motion.HitCeiling();
            step.y = 0;
            // Orbiting while idle should not spin the robot.
            robot.rotation = step.sqrMagnitude > .0000001f
                ? Quaternion.RotateTowards(facing, Quaternion.LookRotation(step), turnStep)
                : facing;
        }

        public void Follow(float pitch, float height, float distance, float shoulderOffset, float dt)
        {
            var player = motor.transform;
            Vector3 pivot = player.position + Vector3.up * height;
            Quaternion rotation = player.rotation * Quaternion.Euler(pitch, 0, 0);
            // Sweep the full diagonal to keep the shoulder camera out of walls.
            Vector3 offset = rotation * new Vector3(shoulderOffset, 0, -distance);
            Vector3 back = offset.normalized;
            float limit = offset.magnitude;
            int count = Physics.SphereCastNonAlloc(pivot, .17f, back, hits, limit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(player)) continue;
                limit = Mathf.Min(limit, Mathf.Max(.05f, hits[i].distance - .04f));
            }
            // Retract immediately, ease back out after passing a wall.
            arm = arm <= 0 ? limit : Mathf.Min(limit, Mathf.MoveTowards(arm, limit, 6f * dt));
            camera.SetPositionAndRotation(pivot + back * arm, rotation);
            SetHidden(arm < (hidden ? .77f : .62f));
        }

        void SetHidden(bool value)
        {
            if (value == hidden) return;
            hidden = value;
            foreach (var r in renderers) if (r) r.forceRenderingOff = value;
        }

        public void RestoreVisibility() => SetHidden(false);
    }
}
