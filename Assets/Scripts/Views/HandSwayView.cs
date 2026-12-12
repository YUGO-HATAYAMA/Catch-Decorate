using UnityEngine;

namespace CatchAndDecorate.Views
{
    // Move the hand and the held tool as a single unit, never the camera.
    [DisallowMultipleComponent]
    public sealed class HandSwayView : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float sideTravel = 0.012f;
        [SerializeField, Min(0f)] private float lift = 0.007f;
        [SerializeField, Min(0f)] private float swingDegrees = 2.4f;
        [SerializeField, Min(0.1f)] private float stride = 3.8f;

        private CharacterController motor;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float phase;
        private float weight;

        private void Awake()
        {
            motor = GetComponentInParent<CharacterController>();
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            if (!motor || Time.deltaTime <= 0f) return;

            Vector3 velocity = motor.velocity;
            velocity.y = 0f;
            float speed = motor.isGrounded && Application.isFocused ? velocity.magnitude : 0f;
            if (speed < 0.05f) speed = 0f;
            float dt = Time.deltaTime;
            weight = Mathf.Lerp(weight, Mathf.Clamp01(speed / 5f), 1f - Mathf.Exp(-14f * dt));
            if (weight < 0.001f && speed == 0f)
            {
                ResetPose();
                return;
            }

            phase = Mathf.Repeat(phase + speed * dt / stride, 1f);
            float angle = phase * 2f * Mathf.PI;
            float side = Mathf.Sin(angle) * weight;
            float rise = -Mathf.Cos(2f * angle) * weight;
            Vector3 offset = new Vector3(sideTravel * side, lift * rise, lift * side);
            Quaternion swing = Quaternion.Euler(-rise * swingDegrees * 0.55f,
                                                 side * swingDegrees, -side * swingDegrees);
            transform.SetLocalPositionAndRotation(restPosition + offset, swing * restRotation);
        }

        private void OnDisable() => ResetPose();

        private void ResetPose()
        {
            phase = weight = 0f;
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
        }
    }
}
