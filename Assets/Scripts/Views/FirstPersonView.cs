using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class FirstPersonView
    {
        private readonly Transform body;
        private readonly Transform camera;
        private readonly CharacterController motor;

        public bool IsGrounded => motor.isGrounded;
        public float Pitch => Mathf.DeltaAngle(0, camera.localEulerAngles.x);

        public FirstPersonView(Transform body, Transform camera)
        {
            this.body = body;
            this.camera = camera;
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

        public void Apply(FirstPersonModel model)
        {
            body.Rotate(0, model.YawDelta, 0);
            camera.localRotation = Quaternion.Euler(model.Pitch, 0, 0);
            motor.Move(body.TransformDirection(model.LocalDisplacement));
        }
    }
}
