using System;
using System.Globalization;
using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession : MonoBehaviour
    {
        [SerializeField] private LabCalibration calibration;
        [SerializeField] private Camera observer;
        [SerializeField] private BenchWiring wiring;
        [SerializeField] private Font interfaceFont;
        [SerializeField] private Font interfaceBoldFont;

        [SerializeField] private GameObject internalSpecimen;
        [SerializeField] private Collider materialBoard;
        public const int InteractionLayer = 8;
        private int installationNumber;
        private BenchControl[] controls;
        private DigitalDisplay[] displays;
        private BenchLamp[] lamps;
        private readonly BenchCircuit circuit = new BenchCircuit();
        private ThermalModel thermostat;
        private SampleModel sample;
        private bool started, menu = true;
        private bool generatorOn, meterOn, fanOn, currentMode, microamps, millivolts;
        private int ampScale = 2, voltScale = 2;
        private bool circuitReady, boardHovered;
        private string ampsText = "", voltsText = "";
        // Match the ordering of the lamps printed on the instrument, top to bottom.
        private static readonly double[] AmpRanges = { 2000, 200, 20 };
        private static readonly double[] VoltRanges = { 200, 20, 2 };
        private float drive, settingK = 290f;
        private float yaw, pitch;
        private Vector3 initialEye;
        private Quaternion initialLook;
        private BenchControl hover, dragging;
        private double previousTime, nextReading;
        private bool editorExit;

        private void Start()
        {
            Application.runInBackground = true;
            controls = GetComponentsInChildren<BenchControl>(true);
            displays = GetComponentsInChildren<DigitalDisplay>(true);
            lamps = GetComponentsInChildren<BenchLamp>(true);
            thermostat = calibration.MakeThermostat();
            initialEye = observer.transform.position;
            initialLook = observer.transform.rotation;
            Vector3 angles = observer.transform.eulerAngles;
            pitch = Mathf.DeltaAngle(0, angles.x);
            yaw = Mathf.DeltaAngle(0, angles.y);
            LoadCameraSettings();
            previousTime = Time.realtimeSinceStartupAsDouble;
            SetPointer(false);
            Refresh();
        }

        private static void SetPointer(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsedSeconds = Math.Max(0.0, now - previousTime);
            previousTime = now;
            if (SessionActive)
                thermostat.Advance(elapsedSeconds, settingK, fanOn);
            if (now >= nextReading)
            {
                Refresh();
                nextReading = now + 0.06;
            }
            if (methodOpen)
            {
                UpdateMethodReader();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (panel != LabPanel.None) SetPanel(LabPanel.None);
                else if (!menu) OpenMenu();
                else if (menuPage != MenuPage.Main) BackMenuPage();
                else if (SessionActive) ContinueSession();
                return;
            }
            if (menu)
            {
                if (menuPage == MenuPage.Settings && Input.GetKeyDown(KeyCode.O)) BackMenuPage();
                return;
            }
            if (Input.GetKeyDown(KeyCode.O)) { OpenCameraSettings(true); return; }
            if (Input.GetKeyDown(KeyCode.I)) { TogglePanel(LabPanel.Controls); return; }
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.H)) { TogglePanel(LabPanel.Instructions); return; }
            if (Input.GetKeyDown(KeyCode.M)) { TogglePanel(LabPanel.Materials); return; }
            if (panel != LabPanel.None) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Input.GetMouseButtonDown(0)) SetPointer(true);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Backspace)) wiring.Cancel();
            if (Input.GetKeyDown(KeyCode.R)) { wiring.Clear(); UpdateCircuitStatus(); }
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                LookAtBench(new Vector3(-0.29f, 1.18f, -0.63f), new Vector3(-0.29f, 0.97f, -0.12f));
                if (InTutorial) tutorialMeterView = true;
            }
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                LookAtBench(new Vector3(0.31f, 1.34f, -0.61f), new Vector3(0.31f, 0.89f, 0.02f));
                if (InTutorial) tutorialStandView = true;
            }
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                LookAtBench(new Vector3(-0.29f, 1.08f, -0.60f), new Vector3(-0.29f, 0.83f, -0.12f));
            if (InTutorial && UpdateTutorial()) return;
            if (!Input.GetMouseButton(0)) dragging = null;
            if (dragging == null) MoveCamera();

            Ray ray = observer.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            Collider aimed = Physics.Raycast(ray, out RaycastHit hit, 3.5f, 1 << InteractionLayer)
                ? hit.collider : null;
            hover = aimed != null ? aimed.GetComponent<BenchControl>() : null;
            boardHovered = aimed != null && aimed == materialBoard;
            if (InTutorial && hover != null && hover == tutorialSource) tutorialAimedAtSocket = true;
            if (boardHovered && Input.GetMouseButtonDown(0))
            {
                SetPanel(LabPanel.Materials);
                return;
            }
            if (Input.GetMouseButtonDown(0) && hover != null)
            {
                if (hover.IsDial) dragging = hover;
                else Act(hover);
            }
            if (dragging != null && Input.GetMouseButton(0))
            {
                float motion = Input.GetAxisRaw("Mouse X") + 0.55f * Input.GetAxisRaw("Mouse Y");
                if (Mathf.Abs(motion) > 0.0001f) Adjust(dragging.kind, motion * 0.018f);
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Input.GetMouseButton(1) && Mathf.Abs(wheel) > 0.001f)
            {
                zoomMultiplier = Mathf.Clamp(zoomMultiplier + wheel * 0.15f, MinZoom, MaxZoom);
                return;
            }
            if (hover == null || Mathf.Abs(wheel) <= 0.001f) return;
            if (hover.IsDial)
                Adjust(hover.kind, wheel * (hover.kind == ControlKind.TemperatureKnob ? 0.01f : 0.005f));
            else if (hover.kind == ControlKind.AmpRange || hover.kind == ControlKind.VoltRange)
                ChangeRange(hover, wheel > 0 ? 1 : -1);
        }

        private void MoveCamera()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.06f);
            bool zoom = Input.GetMouseButton(1);
            observer.fieldOfView = Mathf.Lerp(observer.fieldOfView, zoom ? MagnifiedAngle : fieldOfView, 1 - Mathf.Exp(-14f * dt));
            float factor = 1.6f * mouseSensitivity * (observer.fieldOfView / DefaultViewAngle);
            float horizontalLook = Input.GetAxisRaw("Mouse X");
            float verticalLook = Input.GetAxisRaw("Mouse Y");
            yaw = Mathf.Repeat(yaw + horizontalLook * factor + 180, 360) - 180;
            pitch = Mathf.Clamp(pitch - verticalLook * factor, -65, 86);
            observer.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            float plus = Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus) ? 1f : 0f;
            float minus = Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus) ? 1f : 0f;
            float change = plus - minus;
            Vector3 position = observer.transform.position;
            if (zoom) zoomMultiplier = Mathf.Clamp(zoomMultiplier + change * dt, MinZoom, MaxZoom);
            else position.y = Mathf.Clamp(position.y + change * dt * 0.38f, 1.02f, 1.95f);
            var step = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            if (InTutorial)
            {
                tutorialLooked |= Mathf.Abs(horizontalLook) + Mathf.Abs(verticalLook) > 0.01f;
                tutorialMoved |= step.sqrMagnitude > 0.01f;
                tutorialRaised |= !zoom && change != 0;
                tutorialZoomed |= zoom;
            }
            position += Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(step, 1) * dt * 0.65f;
            position.x = Mathf.Clamp(position.x, -0.86f, 0.86f);
            position.z = Mathf.Clamp(position.z, -1.65f, -0.46f);
            observer.transform.position = position;
            if (Input.GetKeyDown(KeyCode.Home)) ResetView();
        }

        private void ReadViewAngles()
        {
            Vector3 angles = observer.transform.eulerAngles;
            yaw = Mathf.DeltaAngle(0, angles.y);
            pitch = Mathf.DeltaAngle(0, angles.x);
        }

        private void LookAtBench(Vector3 eye, Vector3 target)
        {
            observer.transform.position = eye;
            observer.transform.LookAt(target);
            ReadViewAngles();
        }

        private void ResetView()
        {
            observer.transform.SetPositionAndRotation(initialEye, initialLook);
            ReadViewAngles();
        }

        private void UpdateCircuitStatus()
        {
            circuitReady = circuit.MatchesMeasurementCircuit(wiring.Electrical);
            Refresh();
        }

        private void ChangeRange(BenchControl control, int direction)
        {
            if (control.kind == ControlKind.AmpRange)
            {
                ampScale = (ampScale + direction + AmpRanges.Length) % AmpRanges.Length;
                if (InTutorial) tutorialChangedAmpRange = true;
            }
            else
            {
                voltScale = (voltScale + direction + VoltRanges.Length) % VoltRanges.Length;
                if (InTutorial) tutorialChangedVoltRange = true;
            }
            control.Tap();
            Refresh();
        }

        private void Adjust(ControlKind kind, float delta)
        {
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) delta *= 0.1f;
            if (kind == ControlKind.GeneratorKnob) drive = Mathf.Clamp01(drive + delta);
            if (kind == ControlKind.TemperatureKnob) settingK = Mathf.Clamp(settingK + 100f * delta, 290f, 390f);
            Refresh();
        }

        private void Act(BenchControl control)
        {
            switch (control.kind)
            {
                case ControlKind.Socket:
                    wiring.Select(control);
                    UpdateCircuitStatus();
                    return;
                case ControlKind.GeneratorPower: generatorOn = !generatorOn; break;
                case ControlKind.MeterPower: meterOn = !meterOn; break;
                case ControlKind.Mode: currentMode = !currentMode; break;
                case ControlKind.Fan:
                    fanOn = !fanOn;
                    if (InTutorial) tutorialUsedFan = true;
                    break;
                case ControlKind.AmpRange:
                case ControlKind.VoltRange:
                    ChangeRange(control, 1);
                    return;
                case ControlKind.AmpUnits:
                    microamps = !microamps;
                    if (InTutorial) tutorialChangedAmpUnits = true;
                    break;
                case ControlKind.VoltUnits:
                    millivolts = !millivolts;
                    if (InTutorial) tutorialChangedVoltUnits = true;
                    break;
            }
            Refresh();
        }

        private void Refresh()
        {
            double t = thermostat.Temperature;
            double ampFactor = microamps ? 1.0e6 : 1.0e3;
            Reading r = sample == null ? new Reading(0, 0) : circuit.Measure(wiring.Electrical, generatorOn, currentMode, drive, sample.Resistance(t),
                                        calibration.endResistance, t, AmpRanges[ampScale] / ampFactor);
            ampsText = meterOn ? DigitalDisplay.FormatValue(r.Amps * ampFactor, AmpRanges[ampScale]) : "";
            voltsText = meterOn ? DigitalDisplay.FormatValue(r.Volts * (millivolts ? 1000.0 : 1.0), VoltRanges[voltScale]) : "";
            foreach (DigitalDisplay display in displays)
            {
                switch (display.kind)
                {
                    case DisplayKind.Temperature: display.Write(DisplayTemperature.ToString(CultureInfo.InvariantCulture)); break;
                    case DisplayKind.Ammeter: display.Write(ampsText); break;
                    case DisplayKind.Voltmeter: display.Write(voltsText); break;
                }
            }

            foreach (BenchControl control in controls)
            {
                switch (control.kind)
                {
                    case ControlKind.GeneratorKnob: control.Turn(drive); break;
                    case ControlKind.TemperatureKnob: control.Turn((settingK - 290f) / 100f); break;
                    case ControlKind.GeneratorPower: control.Press(generatorOn); break;
                    case ControlKind.MeterPower: control.Press(meterOn); break;
                    case ControlKind.Fan: control.Press(fanOn); break;
                    case ControlKind.Mode: control.Press(currentMode); break;
                    case ControlKind.AmpUnits: control.Press(microamps); break;
                    case ControlKind.VoltUnits: control.Press(millivolts); break;
                }
            }
            foreach (BenchLamp lamp in lamps)
            {
                bool on;
                switch (lamp.kind)
                {
                    case LampKind.Heater: on = thermostat.Heating; break;
                    case LampKind.GeneratorOn: on = generatorOn; break;
                    case LampKind.MeterOn: on = meterOn; break;
                    case LampKind.CurrentMode: on = generatorOn && currentMode; break;
                    case LampKind.VoltageMode: on = generatorOn && !currentMode; break;
                    case LampKind.AmpScale: on = meterOn && lamp.index == ampScale; break;
                    case LampKind.VoltScale: on = meterOn && lamp.index == voltScale; break;
                    case LampKind.Microamps: on = meterOn && microamps; break;
                    case LampKind.Milliamps: on = meterOn && !microamps; break;
                    case LampKind.Millivolts: on = meterOn && millivolts; break;
                    default: on = meterOn && !millivolts; break;
                }
                lamp.Show(on);
            }
        }

        private void StartExperiment()
        {
            sample = calibration.MakeSample(UnityEngine.Random.Range(0, calibration.MaterialCount));
            installationNumber = UnityEngine.Random.Range(1, 9);
            started = true;
            internalSpecimen.SetActive(true);
            Refresh();
            ContinueSession();
        }

        private bool SessionActive => started || InTutorial;

        private void ContinueSession()
        {
            menu = false;
            menuPage = MenuPage.Main;
            SetPointer(true);
        }

        private void OpenMenu()
        {
            menu = true; menuPage = MenuPage.Main; dragging = null; hover = null;
            panel = LabPanel.None;
            returnToSession = false;
            wiring.Cancel(); SetPointer(false);
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && SessionActive && !menu && !methodOpen) OpenMenu();
        }
        private void OnDisable() { SetPointer(false); }
        private void OnDestroy() => ReleaseMethodPage();

        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }
        private void MarkSelection()
        {
            BenchControl selected = wiring.Selected;
            if (selected == null) return;
            Vector3 pixel = observer.WorldToScreenPoint(selected.transform.position);
            MarkSocket(pixel, new Color32(255, 206, 79, 255));
        }

        private void MarkSocket(Vector3 pixel, Color tint)
        {
            if (pixel.z <= 0) return;
            float x = Mathf.Round(pixel.x), y = Mathf.Round(Screen.height - pixel.y);
            int r = Ui(9), stroke = Ui(2);
            DrawSocketOutline(x, y, r + 1, stroke + 2, Dark);
            DrawSocketOutline(x, y, r, stroke, tint);
        }

        private static void DrawSocketOutline(float x, float y, int r, int stroke, Color tint)
        {
            Fill(new Rect(x - r, y - r, 2 * r, stroke), tint);
            Fill(new Rect(x - r, y + r - stroke, 2 * r, stroke), tint);
            Fill(new Rect(x - r, y - r + stroke, stroke, 2 * (r - stroke)), tint);
            Fill(new Rect(x + r - stroke, y - r + stroke, stroke, 2 * (r - stroke)), tint);
        }

        private void OnGUI()
        {
            InterfaceStyles();
            if (methodOpen)
            {
                DrawMethodReader();
                return;
            }
            if (!menu)
            {
                DrawWorkspace();
                if (panel != LabPanel.None) DrawPanel(panel);
                return;
            }
            DrawMenu();
        }

        private void Quit()
        {
            if (editorExit) return;
            editorExit = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
