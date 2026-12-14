using UnityEngine;

namespace CatchAndDecorate.Models
{
    public sealed class WhiskFlightModel
    {
        public enum Phase { Ready, Extending, Holding, Returning }

        public Phase State { get; private set; }
        public Vector3 Position { get; private set; }
        public float Travel { get; private set; }
        private Vector3 target;

        public void Launch(Vector3 origin, Vector3 destination)
        {
            if (State != Phase.Ready) return;
            Position = origin;
            target = destination;
            Travel = 0f;
            State = Phase.Extending;
        }

        public void Step(Vector3 socket, float launchSpeed, float returnSpeed, float dt)
        {
            if (State == Phase.Ready || State == Phase.Holding || dt <= 0f) return;
            if (State == Phase.Extending)
            {
                Vector3 next = Vector3.MoveTowards(Position, target, launchSpeed * dt);
                Travel += Vector3.Distance(Position, next);
                Position = next;
                if (Position == target) State = Phase.Returning;
                return;
            }

            Position = Vector3.MoveTowards(Position, socket, returnSpeed * dt);
            if (Position == socket) Reset();
        }

        public void Hold(Vector3 contact)
        {
            // The last outbound step may already have switched to Returning.
            if (State != Phase.Extending && State != Phase.Returning) return;
            Position = contact;
            State = Phase.Holding;
        }

        public void Release()
        {
            if (State == Phase.Holding) State = Phase.Returning;
        }

        public void Reset()
        {
            State = Phase.Ready;
            Travel = 0f;
        }
    }
}
