using UnityEngine;

namespace Lab40
{
    public enum LampKind
    {
        Heater, GeneratorOn, MeterOn, CurrentMode, VoltageMode, AmpScale, VoltScale,
        Microamps, Milliamps, Millivolts, Volts
    }

    [RequireComponent(typeof(MeshRenderer))]
    public sealed class BenchLamp : MonoBehaviour
    {
        public LampKind kind;
        public int index;
        public Material dark, bright;
        private MeshRenderer lampRenderer;
        private bool? previous;

        public void Show(bool on)
        {
            if (previous == on) return;
            if (lampRenderer == null) lampRenderer = GetComponent<MeshRenderer>();
            lampRenderer.sharedMaterial = on ? bright : dark;
            previous = on;
        }
    }
}
