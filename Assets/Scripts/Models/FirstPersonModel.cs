using UnityEngine;

namespace CatchAndDecorate.Models
{
    // Player state and motion rules, independent of input devices and scene objects.
    public sealed class FirstPersonModel
    {
        public float Pitch { get; private set; }
        public float YawDelta { get; private set; }
        public Vector3 LocalDisplacement { get; private set; }
        private float verticalSpeed;

        public FirstPersonModel(float initialPitch)
        {
            Pitch = initialPitch;
        }

        public void Step(Vector2 move, Vector2 lookDegrees, float speed, float pitchLimit,
                         bool grounded, float gravity, float deltaTime)
        {
            YawDelta = lookDegrees.x;
            Pitch = Mathf.Clamp(Pitch - lookDegrees.y, -pitchLimit, pitchLimit);

            Vector2 planar = Vector2.ClampMagnitude(move, 1f) * speed;
            verticalSpeed = grounded ? -2f : verticalSpeed + gravity * deltaTime;
            LocalDisplacement = new Vector3(planar.x, verticalSpeed, planar.y) * deltaTime;
        }
    }
}
