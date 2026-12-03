using System.Collections;
using UnityEngine;

namespace Lab40
{
    public enum ControlKind
    {
        Socket, GeneratorPower, MeterPower, Mode, GeneratorKnob, TemperatureKnob,
        Fan, AmpRange, VoltRange, AmpUnits, VoltUnits, HintOnly
    }

    public sealed class BenchControl : MonoBehaviour
    {
        public ControlKind kind;
        public Node node;
        // Optional moving part of a switch or dial. Positive local Z is into the panel.
        public Transform movingPart;
        private Vector3 home;
        private Quaternion rotation;

        public Vector3 Outward => -transform.forward;
        public bool IsDial => kind == ControlKind.GeneratorKnob || kind == ControlKind.TemperatureKnob;

        private void Awake()
        {
            if (movingPart == null) return;
            home = movingPart.localPosition;
            rotation = movingPart.localRotation;
        }

        public void Turn(float fraction)
        {
            if (movingPart != null)
                movingPart.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(126, -126, fraction));
        }

        public void Tap()
        {
            StopAllCoroutines();
            StartCoroutine(ReleaseKey());
        }

        private IEnumerator ReleaseKey()
        {
            Press(true);
            yield return new WaitForSecondsRealtime(0.12f);
            Press(false);
        }

        public void Press(bool pressed)
        {
            if (movingPart == null) return;
            if (kind == ControlKind.Fan)
                movingPart.localRotation = rotation * Quaternion.Euler(pressed ? 20 : -20, 0, 0);
            else
                movingPart.localPosition = home + Vector3.forward * (pressed ? 0.002f : 0f);
        }
    }
}
