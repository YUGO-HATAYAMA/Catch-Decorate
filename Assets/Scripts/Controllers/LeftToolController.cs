using CatchAndDecorate.Models;
using CatchAndDecorate.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchAndDecorate
{
    [DisallowMultipleComponent]
    public sealed class LeftToolController : MonoBehaviour
    {
        [SerializeField] private GameObject tongs;
        [SerializeField] private GameObject pipingBag;

        private readonly LeftToolModel model = new LeftToolModel();
        private LeftToolView view;
        private InputAction switchTool;

        public LeftTool Current => model.Current;

        private void Awake()
        {
            switchTool = InputSystem.actions?.FindAction("Player/SwitchLeftTool");
            if (!tongs || !pipingBag || switchTool == null)
            {
                Debug.LogError("Assign both left tools and Player/SwitchLeftTool.", this);
                enabled = false;
                return;
            }
            view = new LeftToolView(tongs, pipingBag);
            view.Show(Current);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || !Application.isFocused || !switchTool.WasPressedThisFrame())
                return;

            model.Toggle();
            view.Show(Current);
        }
    }
}
