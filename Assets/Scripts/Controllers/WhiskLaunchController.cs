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

        public float MaxDistance
        {
            get => maxDistance;
            set => maxDistance = Mathf.Max(1f, value);
        }

        private void Awake()
        {
            launch = InputSystem.actions?.FindAction("Player/LaunchWhisk");
            if (launch == null || !aimCamera || !head || !wireOrigin || !cable ||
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
                flight.Launch(view.Socket, ray.GetPoint(range));
            }

            Vector3 socket = view.Socket;
            flight.Step(socket, launchSpeed, returnSpeed, Time.deltaTime);
            if (flight.State == WhiskFlightModel.Phase.Ready)
            {
                view.Restore();
                return;
            }

            float distance = Mathf.Min(flight.Travel, Vector3.Distance(socket, flight.Position));
            float open = Mathf.SmoothStep(0f, 1f, distance / openingDistance);
            view.Show(flight.Position, aim, open, openAngle, extendedScale);
        }

        private void OnDisable()
        {
            flight.Reset();
            view?.Restore();
        }
    }
}
