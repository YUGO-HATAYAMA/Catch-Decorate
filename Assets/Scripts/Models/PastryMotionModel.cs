using UnityEngine;

namespace CatchAndDecorate.Models
{
    public sealed class PastryMotionModel
    {
        public float Walk { get; private set; }
        public float Phase { get; private set; }
        public float Air { get; private set; }
        public float Crouch { get; private set; }
        public float Kick { get; private set; }
        public float Sway { get; private set; }
        public Vector2 Idle { get; private set; }
        float edge, airTime, compression, swayVelocity;

        public void Fire() => Kick = 1f;

        // Seen from behind: top left -> top right -> bottom right -> bottom left.
        public static Vector2 CornerPath(float phase, float pause)
        {
            float t = Mathf.Repeat(phase, 4f);
            float u = Mathf.SmoothStep(-1, 1, Mathf.Clamp01((t % 1f) / (1f - pause)));
            return (int)t switch
            {
                0 => new Vector2(u, 1),
                1 => new Vector2(1, -u),
                2 => new Vector2(-u, -1),
                _ => new Vector2(-1, u)
            };
        }

        public void Step(float speed, float vertical, bool grounded, float dt,
                         float sideTime, float pause, float cadence, float recovery)
        {
            if (dt <= 0) return;
            edge = Mathf.Repeat(edge + dt / sideTime, 4);
            float target = grounded ? Mathf.Clamp01(speed / 3f) : 0;
            Walk = Mathf.MoveTowards(Walk, target, dt * 9);
            Phase = Mathf.Repeat(Phase + dt * cadence * Mathf.Min(speed / 4f, 1.6f)
                                 * Mathf.PI * 2, 2 * Mathf.PI);
            if (!grounded)
            {
                if (airTime == 0 && vertical > 0) compression = .75f;
                airTime += dt;
            }
            else
            {
                if (airTime > .08f) compression = 1;
                airTime = 0;
            }

            Air = Mathf.MoveTowards(Air, grounded ? 0 : 1, dt * 9);
            compression = Mathf.MoveTowards(compression, 0, dt * 5);
            Crouch = Mathf.MoveTowards(Crouch, compression, dt * 16);
            Kick = Mathf.MoveTowards(Kick, 0, dt / recovery);
            Idle = Vector2.MoveTowards(Idle, CornerPath(edge, pause) *
                (1 - Walk) * (1 - Air) * (1 - Kick), dt * 22);
            float lean = Mathf.Sin(Phase) * Walk + Idle.x * .45f + Kick - Crouch;
            Sway = Mathf.SmoothDamp(Sway, lean, ref swayVelocity, .105f, 30, dt);
        }
    }
}
