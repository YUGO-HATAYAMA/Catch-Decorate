using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class FirstPersonView
    {
        private readonly Transform body;
        private readonly Transform camera;
        private readonly CharacterController motor;

        readonly Camera lens;
        float normalFov, focusFov, blend;
        Quaternion normalRotation, focusRotation;

        public bool IsGrounded => motor.isGrounded;
        public float Pitch => Mathf.DeltaAngle(0, camera.localEulerAngles.x);

        public FirstPersonView(Transform body, Transform camera)
        {
            this.body = body;
            this.camera = camera;
            lens = camera.GetComponent<Camera>();
            motor = body.GetComponent<CharacterController>();
            if (motor != null) return;

            // The player pivot is at the feet. Camera pitch never tilts the capsule.
            motor = body.gameObject.AddComponent<CharacterController>();
            motor.radius = 0.35f;
            motor.height = 1.5f;
            motor.center = Vector3.up * 0.75f;
            motor.stepOffset = 0.25f;
            motor.skinWidth = 0.04f;
        }

        // Called after Apply has restored the player's unzoomed pitch each frame.
        public void Focus(bool holding, Vector3 point, float targetFov, float step)
        {
            if (!lens || (!holding && blend <= 0)) return;
            normalRotation = camera.localRotation;
            if (blend == 0) normalFov = lens.fieldOfView;
            if (holding)
            {
                Vector3 dir = point - camera.position;
                if (dir.sqrMagnitude < .001f) return;
                var rotation = Quaternion.LookRotation(dir);
                focusRotation = Quaternion.Inverse(camera.parent.rotation) * rotation;
                // Keep nearby characters in frame.
                float fit = 2f * Mathf.Atan2(2.4f, dir.magnitude) * Mathf.Rad2Deg;
                focusFov = Mathf.Min(normalFov, Mathf.Max(targetFov, fit));
            }
            blend = Mathf.MoveTowards(blend, holding ? 1f : 0f, step);
            float weight = Mathf.SmoothStep(0, 1, blend);
            camera.localRotation = Quaternion.Slerp(normalRotation, focusRotation, weight);
            lens.fieldOfView = Mathf.Lerp(normalFov, focusFov, weight);
        }

        public void ResetFocus()
        {
            if (blend <= 0 || !lens) return;
            camera.localRotation = normalRotation;
            lens.fieldOfView = normalFov;
            blend = 0;
        }

        public void Apply(FirstPersonModel model)
        {
            body.Rotate(0, model.YawDelta, 0);
            camera.localRotation = Quaternion.Euler(model.Pitch, 0, 0);
            motor.Move(body.TransformDirection(model.LocalDisplacement));
        }
    }
}
