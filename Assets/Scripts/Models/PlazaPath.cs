using UnityEngine;

namespace CatchAndDecorate.Models
{
    public enum PlazaMotion { Shortcake = 0, Bird, Balloon, Bee, Rabbit }

    // Coordinates are local to Castle/SpawnField. The central runner is at y = 0.079.
    public sealed class PlazaPath
    {
        public const float Floor = .079f;
        public static readonly Rect Area = Rect.MinMaxRect(-8f, -39f, 8f, -27f);
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float Age { get; private set; }
        readonly PlazaMotion style;
        readonly float speed, period, phase;
        Vector3 start, middle, end;
        float clock, duration, heading;
        int turn;

        public static Vector3 Spawn(PlazaMotion style, bool first)
        {
            float height = style switch
            {
                PlazaMotion.Shortcake or PlazaMotion.Rabbit => Floor,
                PlazaMotion.Bird => Random.Range(9f, 14f),
                PlazaMotion.Balloon => Random.Range(6f, 11f),
                PlazaMotion.Bee => Random.Range(4f, 8f),
                _ => Random.Range(7f, 13f)
            };
            return first && style == PlazaMotion.Shortcake
                ? new Vector3(Random.Range(-2.5f, 2.5f), Floor, Random.Range(-36f, -34f))
                : new Vector3(Random.Range(Area.xMin, Area.xMax), height, Random.Range(Area.yMin, Area.yMax));
        }

        public PlazaPath(PlazaMotion motion, Vector3 origin, float moveSpeed, float hopPeriod)
        {
            style = motion;
            speed = Mathf.Max(.1f, moveSpeed);
            period = Mathf.Max(.1f, hopPeriod);
            phase = Random.value * 2f * Mathf.PI;
            heading = phase;
            turn = Random.value < .5f ? -1 : 1;
            Position = origin;
            Rotation = Quaternion.identity;
            Next();
        }

        static Vector3 Inside(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, Area.xMin, Area.xMax);
            p.z = Mathf.Clamp(p.z, Area.yMin, Area.yMax);
            return p;
        }

        void Next()
        {
            start = Position;
            var goal = Spawn(style, false);
            bool bird = style == PlazaMotion.Bird;
            if (style == PlazaMotion.Shortcake)
            {
                // Short lateral runs leave a predictable opening at each turn.
                turn *= -1;
                float stride = Random.Range(3f, 5f);
                if (Mathf.Abs(start.x + turn * stride) > Area.xMax) turn *= -1;
                goal = start + new Vector3(turn * stride, 0, Random.Range(-2f, 2f));
            }
            else if (style == PlazaMotion.Rabbit || style == PlazaMotion.Bee || style == PlazaMotion.Balloon)
            {
                heading += Random.Range(-1.6f, 1.6f);
                float length = style == PlazaMotion.Rabbit ? speed * period : style == PlazaMotion.Bee ? Random.Range(.9f, 2.4f) : 4f;
                Vector3 step = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * length;
                if (!Area.Contains(new Vector2(start.x + step.x, start.z))) step.x *= -1;
                if (!Area.Contains(new Vector2(start.x, start.z + step.z))) step.z *= -1;
                heading = Mathf.Atan2(step.x, step.z);
                goal = start + step;
                if (style != PlazaMotion.Rabbit)
                    goal.y = Mathf.Clamp(start.y + Random.Range(-1f, 1f), 4f, 11f);
            }
            else if (bird)
            {
                // Cross the court in broad banked arcs.
                goal.x = (start.x > 0 ? -1 : 1) * Random.Range(4f, 8f);
                turn *= -1;
            }
            end = Inside(goal);
            middle = (start + end) * .5f;
            if (bird) middle.z = turn > 0 ? Area.yMin : Area.yMax;
            if (style == PlazaMotion.Shortcake)
                middle = Inside(middle + Vector3.forward * Random.Range(-1f, 1f));
            duration = style == PlazaMotion.Rabbit ? period :
                Mathf.Max(.6f, (Vector3.Distance(start, middle) + Vector3.Distance(middle, end)) / speed);
        }

        public void Advance(float dt)
        {
            Age += dt;
            clock += dt;
            while (clock >= duration)
            {
                clock -= duration;
                Position = end;
                Next();
            }
            float t = clock / duration;
            float bank = 0;
            switch (style)
            {
                case PlazaMotion.Shortcake:
                    t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, 1f, t));
                    break;
                case PlazaMotion.Rabbit:
                    // Match Hop.anim's takeoff and landing, keeping feet planted between jumps.
                    t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, .68f, t));
                    break;
                case PlazaMotion.Bird:
                    bank = turn * 17f * Mathf.Sin(t * Mathf.PI);
                    break;
                case PlazaMotion.Balloon:
                    bank = 5f * Mathf.Sin(Age * 1.6f + phase);
                    t = Mathf.SmoothStep(0, 1, t);
                    break;
                default:
                    t = Mathf.SmoothStep(0, 1, t);
                    break;
            }

            Vector3 a = Vector3.Lerp(start, middle, t), b = Vector3.Lerp(middle, end, t);
            Position = Vector3.Lerp(a, b, t);
            if (style == PlazaMotion.Balloon)
                Position = Inside(Position + new Vector3(.42f * Mathf.Sin(clock / duration * Mathf.PI) * Mathf.Sin(Age * 1.6f + phase), .43f * Mathf.Sin(clock / duration * Mathf.PI) * Mathf.Sin(Age * 1.2f), 0));
            Vector3 forward = a - b; // Art faces local -Z.
            forward.y = 0;
            if (style == PlazaMotion.Shortcake)
                forward = new Vector3(-turn * .4f, 0, 1f);
            if (forward.sqrMagnitude > .0001f)
            {
                var facing = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, bank);
                Rotation = Quaternion.RotateTowards(Rotation, facing, (style == PlazaMotion.Balloon ? 42f : 190f) * dt);
            }
        }
    }
}
