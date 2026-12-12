using UnityEngine;
using UnityEngine.Rendering;

namespace CatchAndDecorate.Views
{
    public sealed class WhiskFlightView
    {
        private readonly Transform head;
        private readonly Transform origin;
        private readonly Transform[] wires;
        private readonly Quaternion[] closed;
        private readonly Vector3 restPosition;
        private readonly Quaternion restRotation;
        private readonly Vector3 restScale;
        private readonly LineRenderer cable;

        public Vector3 Socket => head.parent.TransformPoint(restPosition);

        public WhiskFlightView(Transform head, Transform origin, Transform[] wires, LineRenderer cable)
        {
            this.head = head;
            this.origin = origin;
            this.wires = wires;
            this.cable = cable;
            restPosition = head.localPosition;
            restRotation = head.localRotation;
            restScale = head.localScale;
            closed = new Quaternion[wires.Length];
            for (int i = 0; i < wires.Length; i++) closed[i] = wires[i].localRotation;
            cable.useWorldSpace = true;
            cable.positionCount = 2;
            cable.shadowCastingMode = ShadowCastingMode.Off;
            cable.enabled = false;
        }

        public void Show(Vector3 position, Quaternion aim, float open, float angle, float scale)
        {
            head.position = position;
            head.rotation = Quaternion.Slerp(head.parent.rotation * restRotation, aim, open);
            head.localScale = restScale * Mathf.Lerp(1f, scale, open);
            for (int i = 0; i < wires.Length; i++)
            {
                // Spread each loop around the socket, keeping its two ends at the base.
                Quaternion radial = Quaternion.AngleAxis(i * 360f / wires.Length, Vector3.forward);
                Quaternion petal = radial * Quaternion.Euler(angle, 0f, 0f);
                wires[i].localRotation = Quaternion.Slerp(closed[i], petal, open);
            }
            cable.SetPosition(0, origin.position);
            cable.SetPosition(1, position);
            cable.enabled = true;
        }

        public void Restore()
        {
            cable.enabled = false;
            head.SetLocalPositionAndRotation(restPosition, restRotation);
            head.localScale = restScale;
            for (int i = 0; i < wires.Length; i++) wires[i].localRotation = closed[i];
        }
    }
}
