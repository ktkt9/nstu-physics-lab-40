using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab40.EditorTools
{
    public static class Lab40Validation
    {
        [MenuItem("Лаборатория 40/Проверить установку", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Лаборатория 40/Проверить установку")]
        public static void Run()
        {
            ValidateScene();
            ValidatePhysics();
            Debug.Log("№ 40. Сцена, приборы, полярность, обрыв цепи, пределы индикации и тепловая модель прошли проверку.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Лабораторная № 40. " + message);
        }

        private static void Near(double value, double expected, double tolerance, string message)
        {
            Require(Math.Abs(value - expected) <= tolerance, message);
        }

        private static void ValidateScene()
        {
            Scene scene = SceneManager.GetSceneByPath(OpenLab40.ScenePath);
            bool alreadyOpen = scene.IsValid() && scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(OpenLab40.ScenePath, OpenSceneMode.Additive);
            try
            {
                var requiredControls = new HashSet<ControlKind>();
                var requiredDisplays = new HashSet<DisplayKind>();
                var ports = new HashSet<Node>();
                int sessions = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                    {
                        Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) == 0,
                                "Отсутствует скрипт на объекте " + item.name);
                    }
                    foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Mesh mesh = filter.sharedMesh;
                        var renderer = filter.GetComponent<MeshRenderer>();
                        Require(mesh != null && mesh.vertexCount > 0 && renderer != null,
                                "Проверьте модель объекта " + filter.name);
                        Material[] materials = renderer.sharedMaterials;
                        Require(materials.Length == mesh.subMeshCount, "Проверьте материалы " + filter.name);
                        foreach (Material material in materials)
                            Require(material != null && material.shader != null && material.shader.isSupported,
                                    "Проверьте шейдер объекта " + filter.name);
                    }
                    foreach (BenchControl control in root.GetComponentsInChildren<BenchControl>(true))
                    {
                        Require(control.GetComponent<Collider>() != null, "Отсутствует коллайдер у " + control.name);
                        Require(control.gameObject.layer == LabSession.InteractionLayer,
                                "Объект вне слоя управления " + control.name);
                        requiredControls.Add(control.kind);
                        if (control.kind == ControlKind.Socket) ports.Add(control.node);
                        else if (control.kind != ControlKind.HintOnly) Require(control.movingPart != null, "Потеряна ручка или клавиша " + control.name);
                    }
                    foreach (DigitalDisplay display in root.GetComponentsInChildren<DigitalDisplay>(true))
                        requiredDisplays.Add(display.kind);
                    foreach (LabSession session in root.GetComponentsInChildren<LabSession>(true))
                    {
                        ++sessions;
                        var serialized = new SerializedObject(session);
                        foreach (string property in new[] { "calibration", "observer", "wiring", "interfaceFont", "interfaceBoldFont",
                                                            "internalSpecimen", "materialBoard", "menuBench",
                                                            "universityEmblem", "departmentEmblem" })
                            Require(serialized.FindProperty(property).objectReferenceValue != null,
                                    "В контроллере опыта пустое поле " + property);
                        var specimen = (GameObject)serialized.FindProperty("internalSpecimen").objectReferenceValue;
                        Require(specimen.transform.IsChildOf(session.transform) && !specimen.activeSelf &&
                                specimen.GetComponent<Collider>() == null,
                                "Проверьте начальное состояние внутреннего образца R1.");
                        var calibration = (LabCalibration)serialized.FindProperty("calibration").objectReferenceValue;
                        Require(calibration.MaterialCount == 8, "Должно быть восемь материалов.");
                        var bandGaps = new HashSet<double>();
                        for (int i = 0; i < calibration.MaterialCount; ++i)
                        {
                            SampleModel model = calibration.MakeSample(i);
                            Require(bandGaps.Add(model.BandGapEV), "Повторяется материал R1.");
                            ValidateMaterial(model, calibration);
                        }
                    }
                }
                Require(sessions == 1 && requiredDisplays.Count == 3, "Проверьте контроллер и три индикатора.");
                Require(requiredControls.Count == Enum.GetValues(typeof(ControlKind)).Length,
                        "Отсутствует один из органов управления.");
                foreach (Node node in new[] { Node.SourceMinus, Node.SourcePlus, Node.AmpCommon, Node.AmpInput,
                                               Node.VoltCommon, Node.VoltInput, Node.R1Left, Node.CommonRail,
                                               Node.SenseLeft, Node.SenseRight })
                    Require(ports.Contains(node), "Отсутствует гнездо " + node);
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateMaterial(SampleModel model, LabCalibration calibration)
        {
            var circuit = new BenchCircuit();
            var leads = new List<Lead>(BenchCircuit.MeasurementLeads);
            var gaps = new[] { 0.17, 0.41, 0.72, 1.12, 1.42, 1.70, 2.26, 2.42 };
            foreach (double currentMA in new[] { 1.0, 2.0, 3.0 })
            {
                double sumX = 0, sumY = 0, sumXX = 0, sumXY = 0;
                double previous = double.PositiveInfinity;
                for (int t = 290; t <= 390; t += 10)
                {
                    var reading = circuit.Measure(leads, true, true, currentMA / 20, model.Resistance(t),
                                                  calibration.endResistance, t, 0.020);
                    // The intrinsic part decreases. Impurity conduction can give an initial rise.
                    Require(reading.Volts > 0 && (t < 350 || reading.Volts < previous),
                            "Неверное напряжение при ширине зоны " + model.BandGapEV);
                    Near(reading.Amps * 1000, currentMA, 1e-5, "Не удалось установить заданный ток.");
                    previous = reading.Volts;
                    if (t < 350) continue;

                    string shown = DigitalDisplay.FormatValue(reading.Volts, 2);
                    double volts = double.Parse(shown, System.Globalization.CultureInfo.InvariantCulture);
                    foreach (double limit in new[] { 2.0, 20.0, 200.0 })
                    {
                        shown = DigitalDisplay.FormatValue(reading.Volts * 1000, limit);
                        if (shown == "OL") continue;
                        volts = double.Parse(shown, System.Globalization.CultureInfo.InvariantCulture) / 1000;
                        break;
                    }
                    double x = 1.0 / t, y = Math.Log(volts / reading.Amps);
                    sumX += x;
                    sumY += y;
                    sumXX += x * x;
                    sumXY += x * y;
                }
                double gap = 2 * SampleModel.BoltzmannEV * (5 * sumXY - sumX * sumY) / (5 * sumXX - sumX * sumX);
                double error = Math.Abs(gap - model.BandGapEV);
                foreach (double reference in gaps)
                    if (Math.Abs(reference - model.BandGapEV) > 0.001)
                        Require(Math.Abs(gap - reference) > error, "Наклон указывает на другой материал при ширине зоны " + model.BandGapEV);
            }
        }

        private static void ValidatePhysics()
        {
            // Fixed reference fixture. A teacher can change the scene calibration independently.
            var sample = new SampleModel(0.72, 300, 1900.0 / 3900, 420);
            var circuit = new BenchCircuit();
            var leads = new List<Lead>(BenchCircuit.MeasurementLeads);
            Require(circuit.MatchesMeasurementCircuit(leads), "Эталонная схема должна распознаваться.");
            leads.Add(new Lead(Node.SenseLeft, Node.SenseRight));
            Require(!circuit.MatchesMeasurementCircuit(leads), "Перемычка на R1 должна нарушать схему.");
            leads.RemoveAt(leads.Count - 1);
            Reading Measure(double t) => circuit.Measure(leads, true, true, 0.1, sample.Resistance(t), 6, t, 0.020);
            Reading room = Measure(290);
            Near(room.Amps, 0.002, 1e-8, "Ток эталонной цепи должен составлять 2 мА.");
            Near(room.Volts, 0.840, 1e-4, "Проверьте напряжение при 290 К.");
            double previous = room.Volts;
            for (int t = 300; t <= 390; t += 10)
            {
                Reading current = Measure(t);
                Near(current.Amps, 0.002, 1e-8, "Изменился заданный ток через образец.");
                Require(current.Volts > 0 && current.Volts < previous, "Проверьте поведение R1 при нагреве.");
                previous = current.Volts;
            }
            double gap = 2 * SampleModel.BoltzmannEV * Math.Log(Measure(350).Volts / Measure(390).Volts) /
                         (1.0 / 350 - 1.0 / 390);
            Near(gap, 0.70, 0.01, "Неверный наклон высокотемпературного участка.");
            leads[3] = new Lead(Node.VoltInput, Node.SenseRight);
            leads[4] = new Lead(Node.VoltCommon, Node.SenseLeft);
            Near(Measure(290).Volts, -room.Volts, 1e-6, "Переполюсовка вольтметра должна менять знак.");
            leads.RemoveAt(0);
            Require(!circuit.MatchesMeasurementCircuit(leads), "Разомкнутая цепь не должна распознаваться как собранная.");
            Near(Measure(290).Amps, 0, 1e-8, "Ток в разомкнутой цепи.");
            Require(DigitalDisplay.FormatValue(0.839965, 2) == "0.840" &&
                    DigitalDisplay.FormatValue(-0.839965, 2) == "-0.840" &&
                    DigitalDisplay.FormatValue(2.01, 2) == "OL", "Проверьте формат индикации.");

            var heat = new ThermalModel(290, 120, 0.05, 7.25, 2.2, 0.30);
            heat.Advance(300, 290, false);
            Near(heat.Temperature, 290, 1e-8, "Нагреватель включён при минимальной уставке.");
            heat.Advance(-2400 * Math.Log(45.0 / 145), 390, false);
            Near(heat.Temperature, 390, 1e-7, "Неверное время нагрева эталонного образца.");
            heat.Advance(3600, 390, false);
            Require(Math.Abs(heat.Temperature - 390) <= 0.301, "Нарушена стабилизация температуры.");
            heat.Advance(60, 290, true);
            Require(heat.Temperature < 389.7 && heat.Temperature > 290, "Проверьте охлаждение с вентилятором.");
        }
    }
}
