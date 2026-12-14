using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    [DefaultExecutionOrder(100)]
    public sealed class WhiskLaunchController : MonoBehaviour
    {
        [Header("Flight")]
        [SerializeField, Min(1f), Tooltip("照準方向の到達距離（m）")] private float maxDistance = 18f;
        [SerializeField, Min(1f), Tooltip("発射速度（m/s）")] private float launchSpeed = 24f;
        [SerializeField, Min(1f), Tooltip("回収速度（m/s）")] private float returnSpeed = 30f;
        [Header("Opening")]
        [SerializeField, Range(0, 85)] private float openAngle = 48f;
        [SerializeField, Min(0.01f), Tooltip("全開までの移動距離（m）")] private float openingDistance = 2.4f;
        [SerializeField, Range(1, 6)] private float extendedScale = 3f;

        [Header("References")]
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform wireOrigin;
        [SerializeField] private Transform head;
        [SerializeField] private Transform[] wires;
        [SerializeField] private LineRenderer cable;

        private readonly WhiskFlightModel flight = new WhiskFlightModel();
        private WhiskFlightView view;
        private InputAction launch;
        private Quaternion aim;
        private Vector3 launchOrigin;
        private PlazaSpawnController plaza;
        [SerializeField] private WhiskStruggleModel struggle = new();
        private readonly WhiskStruggleView struggleView = new();
        private InputAction move;
        private float escapedTime;
        private Vector3 offset;
        public bool IsHolding => flight.State == WhiskFlightModel.Phase.Holding;

        public bool TryGetFocus(out Vector3 point)
        {
            point = default;
            if (!IsHolding || !plaza || !plaza.HasCatch) return false;
            // Retain most of the struggle motion on screen rather than shaking the camera.
            point = plaza.CatchCenter - offset * .8f;
            return true;
        }

        public float MaxDistance
        {
            get => maxDistance;
            set => maxDistance = Mathf.Max(1f, value);
        }

        private void Awake()
        {
            plaza = FindAnyObjectByType<PlazaSpawnController>();
            launch = InputSystem.actions?.FindAction("Player/LaunchWhisk");
            move = InputSystem.actions?.FindAction("Player/Move");
            if (move == null || launch == null || !aimCamera || !head || !wireOrigin || !cable ||
                wires == null || wires.Length != 4 || System.Array.Exists(wires, w => !w))
            {
                Debug.LogError("Check the whisk references and Player/LaunchWhisk.", this);
                enabled = false;
                return;
            }
            view = new WhiskFlightView(head, wireOrigin, wires, cable);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            escapedTime = Mathf.Max(0, escapedTime - Time.deltaTime);
            if (flight.State == WhiskFlightModel.Phase.Ready)
            {
                if (!Application.isFocused || !launch.WasPressedThisFrame()) return;
                Transform cameraTransform = aimCamera.transform;
                aim = cameraTransform.rotation;
                Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
                float range = MaxDistance;
                if (Physics.Raycast(ray, out RaycastHit hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    range = Mathf.Max(0f, hit.distance - 0.1f);
                if (range < 0.5f) return;
                launchOrigin = view.Socket;
                flight.Launch(launchOrigin, ray.GetPoint(range));
            }

            if (IsHolding)
            {
                if (!plaza || !plaza.HasCatch) ReleaseCatch();
                else if (Application.isFocused)
                {
                    if (launch.WasPressedThisFrame()) ReleaseCatch();
                    else UpdateStruggle(move.ReadValue<Vector2>(), Time.deltaTime);
                }
            }
            AdvanceFlight(Time.deltaTime);
        }

        private void UpdateStruggle(Vector2 input, float dt)
        {
            struggle.Step(input, dt);
            if (struggle.Escaped)
            {
                escapedTime = 1f;
                ReleaseCatch();
                return;
            }
            offset = aimCamera.transform.rotation * (Vector3)struggle.Offset;
            plaza.SetCatchOffset(offset);
        }

        private void OnGUI()
        {
            if (IsHolding || escapedTime > 0) struggleView.Draw(struggle, escapedTime > 0);
        }

        private void AdvanceFlight(float dt)
        {
            Vector3 socket = view.Socket;
            bool outbound = flight.State == WhiskFlightModel.Phase.Extending;
            Vector3 previous = flight.Position;
            flight.Step(socket, launchSpeed, returnSpeed, dt);
            if (outbound && plaza && plaza.TryCatch(previous, flight.Position, out var contact))
            {
                escapedTime = 0;
                struggle.Begin();
                // Position the loop tips around the surface instead of burying the socket.
                flight.Hold(Vector3.MoveTowards(contact, launchOrigin, .1f * extendedScale));
            }
            if (flight.State == WhiskFlightModel.Phase.Ready)
            {
                view.Restore();
                return;
            }

            float distance = Mathf.Min(flight.Travel, Vector3.Distance(socket, flight.Position));
            float open = Mathf.SmoothStep(0f, 1f, distance / openingDistance);
            bool holding = flight.State == WhiskFlightModel.Phase.Holding;
            view.Show(flight.Position + offset, aim, holding ? 1f : open, holding ? 16f : openAngle, extendedScale);
        }

        private void ReleaseCatch()
        {
            if (flight.State != WhiskFlightModel.Phase.Holding) return;
            if (plaza) plaza.ReleaseCatch();
            offset = Vector3.zero;
            flight.Release();
        }

        private void OnDisable()
        {
            ReleaseCatch();
            escapedTime = 0;
            flight.Reset();
            view?.Restore();
        }
    }
}
