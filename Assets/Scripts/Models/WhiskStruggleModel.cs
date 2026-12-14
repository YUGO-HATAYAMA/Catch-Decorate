using UnityEngine;

namespace CatchAndDecorate.Models
{
    [System.Serializable]
    public sealed class WhiskStruggleModel
    {
        [SerializeField, Min(.4f)] float directionSeconds = 1.4f;
        [SerializeField, Min(.1f)] float fatiguePerSecond = 22f;
        [SerializeField, Min(.1f)] float wrongPerSecond = 32f;
        [SerializeField, Min(.1f)] float idlePerSecond = 12f;
        [SerializeField, Min(0)] float reliefPerSecond = 17f;

        public float Fatigue { get; private set; }
        public float Tension { get; private set; }
        public bool Tired => Fatigue >= 100;
        public bool Escaped => Tension >= 100;
        public bool Correct { get; private set; }
        public Vector2 Pull { get; private set; }
        public Vector2 Offset { get; private set; }

        [SerializeField, Range(10, 60)] float toleranceDegrees = 30f;
        public Vector2 Stick { get; private set; }

        static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float elapsed;

        public void Begin()
        {
            Fatigue = Tension = elapsed = 0;
            Offset = Vector2.zero;
            Correct = false;
            Stick = Vector2.zero;
            Pull = Direction(Random.Range(0f, 2f * Mathf.PI));
        }

        public void Step(Vector2 input, float dt)
        {
            if (Tired || Escaped || dt <= 0) return;
            float interval = Mathf.Max(.4f, directionSeconds);
            if (elapsed >= interval)
            {
                elapsed %= interval;
                // Keep successive prompts distinct without snapping to fixed directions.
                float angle = Mathf.Atan2(Pull.y, Pull.x);
                Pull = Direction(angle + Random.Range(65f, 295f) * Mathf.Deg2Rad);
            }
            elapsed += dt;
            Stick = Vector2.ClampMagnitude(input, 1f);
            bool neutral = input.sqrMagnitude < .35f * .35f;
            Correct = !neutral && Vector2.Dot(input.normalized, -Pull) >= Mathf.Cos(toleranceDegrees * Mathf.Deg2Rad);
            if (Correct) Fatigue = Mathf.Min(100, Fatigue + fatiguePerSecond * dt);
            float rate = Correct ? -reliefPerSecond : neutral ? idlePerSecond : wrongPerSecond;
            Tension = Mathf.Clamp(Tension + rate * dt, 0, 100);

            float force = (Correct ? .14f : .36f) * (1 + .18f * Mathf.Sin(elapsed * 15));
            Offset = Tired ? Vector2.zero : Vector2.MoveTowards(Offset, Pull * force, 2.8f * dt);
        }
    }
}
