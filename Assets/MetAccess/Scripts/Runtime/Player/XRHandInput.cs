using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProcessI.MetAccess
{
    public enum HandSide { Left, Right }

    /// <summary>
    /// Lecture des boutons d'une manette Meta Quest via l'Input System et le profil OpenXR
    /// « Oculus Touch Controller Profile ». Aucun asset d'actions n'est nécessaire : les actions
    /// sont créées par code avec des liaisons génériques &lt;XRController&gt;.
    /// </summary>
    public class XRHandInput
    {
        public readonly HandSide Side;

#if ENABLE_INPUT_SYSTEM
        readonly InputAction m_Trigger;
        readonly InputAction m_Grip;
        readonly InputAction m_Primary;
        readonly InputAction m_Secondary;
        readonly InputAction m_Menu;
        readonly InputAction m_Stick;
        readonly InputAction m_StickClick;
#endif

        public XRHandInput(HandSide side)
        {
            Side = side;
#if ENABLE_INPUT_SYSTEM
            string h = side == HandSide.Left ? "{LeftHand}" : "{RightHand}";
            m_Trigger = Button("Trigger", "<XRController>" + h + "/triggerPressed", "<XRController>" + h + "/{TriggerButton}");
            m_Grip = Button("Grip", "<XRController>" + h + "/gripPressed", "<XRController>" + h + "/{GripButton}");
            m_Primary = Button("Primary", "<XRController>" + h + "/primaryButton", "<XRController>" + h + "/{PrimaryButton}");
            m_Secondary = Button("Secondary", "<XRController>" + h + "/secondaryButton", "<XRController>" + h + "/{SecondaryButton}");
            m_Menu = Button("Menu", "<XRController>" + h + "/menu", "<XRController>" + h + "/{MenuButton}");
            m_StickClick = Button("StickClick", "<XRController>" + h + "/thumbstickClicked", "<XRController>" + h + "/{Primary2DAxisClick}");
            m_Stick = new InputAction(side + "Stick", InputActionType.Value, expectedControlType: "Vector2");
            m_Stick.AddBinding("<XRController>" + h + "/thumbstick");
            m_Stick.AddBinding("<XRController>" + h + "/{Primary2DAxis}");
            m_Stick.Enable();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        InputAction Button(string name, string binding1, string binding2)
        {
            var a = new InputAction(Side + name, InputActionType.Button);
            a.AddBinding(binding1);
            a.AddBinding(binding2);
            a.Enable();
            return a;
        }

        public bool TriggerDown => m_Trigger.WasPressedThisFrame();
        public bool TriggerHeld => m_Trigger.IsPressed();
        public bool GripDown => m_Grip.WasPressedThisFrame();
        public bool GripHeld => m_Grip.IsPressed();
        public bool PrimaryDown => m_Primary.WasPressedThisFrame();
        public bool SecondaryDown => m_Secondary.WasPressedThisFrame();
        public bool MenuDown => m_Menu.WasPressedThisFrame();
        public bool StickClickDown => m_StickClick.WasPressedThisFrame();
        public Vector2 Stick => m_Stick.ReadValue<Vector2>();

        public void Dispose()
        {
            foreach (var a in new[] { m_Trigger, m_Grip, m_Primary, m_Secondary, m_Menu, m_StickClick, m_Stick })
            {
                if (a == null) continue;
                a.Disable();
                a.Dispose();
            }
        }
#else
        public bool TriggerDown => false;
        public bool TriggerHeld => false;
        public bool GripDown => false;
        public bool GripHeld => false;
        public bool PrimaryDown => false;
        public bool SecondaryDown => false;
        public bool MenuDown => false;
        public bool StickClickDown => false;
        public Vector2 Stick => Vector2.zero;
        public void Dispose() { }
#endif
    }
}
