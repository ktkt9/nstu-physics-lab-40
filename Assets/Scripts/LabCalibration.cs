using UnityEngine;

namespace Lab40
{
    [CreateAssetMenu(menuName = "Лаборатория № 40/Параметры установки")]
    public sealed class LabCalibration : ScriptableObject
    {
        [Header("Образец R1")]
        [Tooltip("Ширина запрещённой зоны модельного образца, эВ")] [Min(0.01f)]
        public float gapEV = 0.72f;
        [Tooltip("Температура, при которой 2 nᵢ = Nᴅ, К")] [Min(1f)]
        public float crossoverK = 300f;
        [Tooltip("Отношение подвижностей дырок и электронов")] [Min(0.01f)]
        public float holeToElectronMobility = 1900f / 3900f;
        [Tooltip("Сопротивление между потенциальными контактами при 290 К, Ом")] [Min(0.1f)]
        public float resistance290 = 420f;
        [Tooltip("Сопротивление каждого крайнего участка, Ом")] [Min(0.001f)]
        public float endResistance = 6f;

        [Header("Термостат С3-ТТ01")]
        [Tooltip("Температура комнаты, К")] [Range(280f, 310f)]
        public float ambientK = 290f;
        [Tooltip("Эффективная теплоёмкость, Дж/К")] [Min(0.1f)]
        public float heatCapacity = 120f;
        [Tooltip("Коэффициент теплоотдачи, Вт/К")] [Min(0.001f)]
        public float heatLoss = 0.05f;
        [Tooltip("Мощность нагревателя, Вт")] [Min(0.1f)]
        public float heaterWatts = 7.25f;
        [Tooltip("Множитель теплоотдачи при работающем вентиляторе")] [Min(1f)]
        public float fanMultiplier = 2.2f;
        [Tooltip("Половина полосы переключения термостата, К")] [Range(0.05f, 2f)]
        public float hysteresisK = 0.30f;

        private static readonly (double GapEV, double CrossoverK, double MobilityRatio)[] AdditionalMaterials =
        {
            (1.42, 320, 400.0 / 8500.0), // GaAs
            (0.41, 230, 700.0 / 600.0),  // PbS
            (2.42, 325, 50.0 / 340.0),   // CdS
            (0.17, 170, 1250.0 / 80000.0), // InSb
            (1.70, 320, 1.0),            // CdSe
            (1.12, 300, 450.0 / 1500.0),  // Si
            (2.26, 325, 75.0 / 110.0)     // GaP
        };

        public int MaterialCount => 1 + AdditionalMaterials.Length;

        public SampleModel MakeSample(int materialIndex = 0)
        {
            if (materialIndex == 0) // Ge uses the parameters saved in the calibration asset.
                return new SampleModel(gapEV, crossoverK, holeToElectronMobility, resistance290);

            var material = AdditionalMaterials[materialIndex - 1];
            return new SampleModel(material.GapEV, material.CrossoverK, material.MobilityRatio, resistance290);
        }

        public ThermalModel MakeThermostat()
        {
            return new ThermalModel(ambientK, heatCapacity, heatLoss, heaterWatts,
                                    fanMultiplier, hysteresisK);
        }
    }
}
