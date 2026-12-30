using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class ForkGermView : MonoBehaviour
    {
        internal const float TipOffset = .82f;
        [SerializeField, InspectorName("頭頂の位置")] Transform crown;
        public Transform Crown => crown;
        Transform model, body, fork, left, right, leftArm, rightArm, leftHand, rightHand;
        Vector3 rest;
        static readonly Vector3 Carry = new(.69f,.78f,.29f);
        static readonly Vector3 Raised = new(.38f,1.32f,.63f);
        static readonly Vector3 Strike = new(0,.88f,TipOffset);

        void Awake()
        {
            model = transform.Find("Model");
            body = model.Find("Body");
            fork = model.Find("Fork");
            left = model.Find("LeftFoot");
            right = model.Find("RightFoot");
            leftHand = model.Find("LeftHand");
            rightHand = model.Find("RightHand");
            leftArm = model.Find("LeftArm");
            rightArm = model.Find("RightArm");
            rest = body.localPosition;
            Stand(0);
        }

        static void Arm(Transform arm, Vector3 start, Vector3 end)
        {
            arm.localPosition = (start + end) * .5f;
            arm.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
            arm.localScale = new Vector3(1, (end - start).magnitude + .1f, 1);
        }

        void Pose(float y, float tilt, Vector3 grip, float angle, float both, float step = 0)
        {
            body.localPosition = rest + Vector3.up * y;
            body.localRotation = Quaternion.Euler(tilt,0,-step * 6);
            left.localRotation = Quaternion.Euler(step * 48,0,0);
            right.localRotation = Quaternion.Euler(-step * 48,0,0);
            fork.localPosition = grip;
            fork.localRotation = Quaternion.Euler(angle,0,0);
            Vector3 axis = fork.localRotation * Vector3.up;
            rightHand.localPosition = grip + axis * .09f;
            leftHand.localPosition = Vector3.Lerp(new Vector3(-.65f,.69f+y,.27f+step*.28f),
                grip - axis * .14f, both);
            Arm(leftArm,body.localPosition + Vector3.left*.35f,leftHand.localPosition);
            Arm(rightArm,body.localPosition + Vector3.right*.35f,rightHand.localPosition);
        }

        public void Stand(float t)
        {
            model.localPosition = Vector3.zero;
            Pose(.024f*Mathf.Sin(t*4),0,Carry,14,0);
        }

        public void Run(float stride)
        {
            float step = Mathf.Sin(stride);
            Pose(.07f*Mathf.Abs(step),9,Carry+Vector3.up*step*.095f,18+step*12,0,step);
        }

        public void Prepare(float t) =>
            Pose(-.14f*t,-14*t,Vector3.Lerp(Carry,Raised,t),14-44*t,t);

        public void Jump(float t,float height)
        {
            model.localPosition = Vector3.up * (4*height*t*(1-t));
            float swing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.97f,t));
            Pose(-.14f+.17f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-14,19,swing),
                Vector3.Lerp(Raised,Strike,swing),-30+210*swing,1,Mathf.Sin(t*Mathf.PI));
        }

        public void Pull(float t)
        {
            float tug = Mathf.Pow(Mathf.Sin(t*3*Mathf.PI),2);
            Pose(-.14f+.18f*tug,19-32*tug,Strike+Vector3.up*(.045f*tug),180,1);
        }

        public void Recover(float t)
        {
            float lift = Mathf.SmoothStep(0,1,Mathf.Clamp01(t*2));
            Pose(-.14f*(1-t),19*(1-t)-25*Mathf.Sin(t*Mathf.PI),
                Vector3.Lerp(Strike,Carry,t)+Vector3.up*(.48f*Mathf.Sin(t*Mathf.PI)),
                180-166*lift,1-lift);
        }

        internal void Cake()
        {
            Stand(0);
            fork.gameObject.SetActive(false);
            model.localScale = Vector3.one * .72f;
        }
    }
}
