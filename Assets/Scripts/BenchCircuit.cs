using System;
using System.Collections.Generic;

namespace Lab40
{
    // Numbering is serialized in Lab40.unity. Parallel sockets on the printed
    // panel have distinct physical positions and share an electrical node.
    public enum Node
    {
        SourceMinus, SourcePlus, AmpCommon, AmpInput, VoltCommon, VoltInput,
        R1Left, CommonRail, SenseLeft, SenseRight, Metal, Thermistor,
        DiodeCathode, ZenerCathode, LimitLeft, LimitRight, PatchRail,
        SpareMinus, SparePlus, PulseMinus, PulsePlus, Count
    }

    public struct Lead
    {
        public Node A, B;
        public Lead(Node a, Node b) { A = a; B = b; }
    }

    public struct Reading
    {
        public double Amps, Volts;
        public Reading(double amps, double volts) { Amps = amps; Volts = volts; }
    }

    public sealed class BenchCircuit
    {
        private const int N = (int)Node.Count;
        private const double OutputOhms = 2.0;
        private const double ComplianceVolts = 10.0;
        private const double VoltInputOhms = 1.0e7;

        public static readonly IReadOnlyList<Lead> MeasurementLeads = Array.AsReadOnly(new[]
        {
            new Lead(Node.SourcePlus, Node.AmpInput),
            new Lead(Node.AmpCommon, Node.R1Left),
            new Lead(Node.CommonRail, Node.SourceMinus),
            new Lead(Node.VoltInput, Node.SenseLeft),
            new Lead(Node.VoltCommon, Node.SenseRight)
        });

        // Compare electrical nodes so that using a duplicate jack on the stand is valid.
        public bool MatchesMeasurementCircuit(IList<Lead> leads)
        {
            Connect(leads);
            var partners = new int[N];
            for (int i = 0; i < N; ++i) partners[i] = i;
            foreach (Lead lead in MeasurementLeads)
            {
                partners[(int)lead.A] = (int)lead.B;
                partners[(int)lead.B] = (int)lead.A;
            }
            for (int i = 0; i < N; ++i)
                for (int j = i + 1; j < N; ++j)
                    if ((compact[i] == compact[j]) != (partners[i] == j))
                        return false;
            return true;
        }

        private readonly int[] roots = new int[N];
        private readonly int[] compact = new int[N];
        private readonly double[,] matrix = new double[N, N + 1];
        private readonly double[] potential = new double[N];
        private int count;
        private double sampleOhms, endOhms, ampOhms, temperature;

        private int Root(int n)
        {
            while (roots[n] != n) { roots[n] = roots[roots[n]]; n = roots[n]; }
            return n;
        }

        private void Connect(IList<Lead> leads)
        {
            for (int i = 0; i < N; ++i) { roots[i] = i; compact[i] = -1; }
            foreach (Lead lead in leads)
                roots[Root((int)lead.A)] = Root((int)lead.B);
            count = 0;
            for (int i = 0; i < N; ++i)
            {
                int root = Root(i);
                if (compact[root] < 0) compact[root] = count++;
                compact[i] = compact[root];
            }
        }

        public Reading Measure(IList<Lead> leads, bool sourceOn, bool currentMode,
                               double fraction, double specimenOhms, double endResistance,
                               double t, double ampFullScaleA)
        {
            if (!sourceOn) return new Reading(0, 0);
            Connect(leads);
            fraction = Math.Max(0, Math.Min(1, fraction));
            sampleOhms = Math.Max(0.01, specimenOhms);
            endOhms = Math.Max(0.001, endResistance);
            temperature = t;
            // Nominal 100 mV burden at full scale.
            ampOhms = 0.10 / Math.Max(1.0e-6, ampFullScaleA);
            double voltageCeiling = currentMode ? ComplianceVolts : ComplianceVolts * fraction;
            double limitA = currentMode ? 0.020 * fraction : 0.020;
            if (limitA <= 0 || voltageCeiling <= 0) return new Reading(0, 0);

            SolveDeviceStates(false, voltageCeiling);
            double terminalVoltage = Difference(Node.SourcePlus, Node.SourceMinus);
            double outputCurrent = (voltageCeiling - terminalVoltage) / OutputOhms;
            if (outputCurrent > limitA)
                SolveDeviceStates(true, limitA);

            return new Reading(Difference(Node.AmpInput, Node.AmpCommon) / ampOhms,
                               Difference(Node.VoltInput, Node.VoltCommon));
        }

        private double Difference(Node a, Node b)
        {
            return potential[compact[(int)a]] - potential[compact[(int)b]];
        }

        // Current from a to b = (Va - Vb - emf) / R.
        private void Branch(Node a, Node b, double resistance, double emf = 0.0)
        {
            int i = compact[(int)a], j = compact[(int)b];
            if (i == j) return;
            double g = 1.0 / resistance;
            matrix[i, i] += g;
            matrix[j, j] += g;
            matrix[i, j] -= g;
            matrix[j, i] -= g;
            matrix[i, count] += g * emf;
            matrix[j, count] -= g * emf;
        }

        private void SolveDeviceStates(bool isCurrentSource, double drive)
        {
            // Only the two auxiliary diodes are nonlinear. Six linear systems
            // suffice to cover all forward, reverse and Zener states.
            for (int diode = 0; diode <= 1; ++diode)
            {
                for (int pass = 0; pass < 3; ++pass)
                {
                    int zener = pass == 2 ? -1 : pass;
                    Array.Clear(matrix, 0, matrix.Length);
                    // Negligible leakage fixes the reference of isolated islands.
                    for (int i = 0; i < count; ++i) matrix[i, i] = 1.0e-11;
                    Branch(Node.R1Left, Node.SenseLeft, endOhms);
                    Branch(Node.SenseLeft, Node.SenseRight, sampleOhms);
                    Branch(Node.SenseRight, Node.CommonRail, endOhms);
                    Branch(Node.AmpInput, Node.AmpCommon, ampOhms);
                    Branch(Node.VoltInput, Node.VoltCommon, VoltInputOhms);
                    Branch(Node.Metal, Node.CommonRail, 100.0 * (1.0 + 0.0039 * (temperature - 290.0)));
                    Branch(Node.Thermistor, Node.CommonRail, 1000.0 * Math.Exp(3200.0 * (1.0 / temperature - 1.0 / 290.0)));
                    Branch(Node.LimitLeft, Node.LimitRight, 680.0);
                    if (diode == 1) Branch(Node.CommonRail, Node.DiodeCathode, 8.0, 0.65);
                    if (zener != 0) Branch(Node.CommonRail, Node.ZenerCathode, 12.0, zener > 0 ? 0.65 : -4.7);
                    if (isCurrentSource)
                    {
                        matrix[compact[(int)Node.SourcePlus], count] += drive;
                        matrix[compact[(int)Node.SourceMinus], count] -= drive;
                    }
                    else Branch(Node.SourcePlus, Node.SourceMinus, OutputOhms, drive);
                    Eliminate();

                    double vd = Difference(Node.CommonRail, Node.DiodeCathode);
                    double vz = Difference(Node.CommonRail, Node.ZenerCathode);
                    const double eps = 1.0e-6;
                    bool diodeOk = diode == 1 ? vd >= 0.65 - eps : vd <= 0.65 + eps;
                    bool zenerOk = zener > 0 ? vz >= 0.65 - eps :
                                   zener < 0 ? vz <= -4.7 + eps :
                                   vz >= -4.7 - eps && vz <= 0.65 + eps;
                    if (diodeOk && zenerOk) return;
                }
            }
        }

        private void Eliminate()
        {
            // Partial pivoting is needed for the very different port impedances.
            for (int col = 0; col < count; ++col)
            {
                int pivot = col;
                for (int row = col + 1; row < count; ++row)
                    if (Math.Abs(matrix[row, col]) > Math.Abs(matrix[pivot, col])) pivot = row;
                if (pivot != col)
                {
                    for (int k = col; k <= count; ++k)
                    {
                        double h = matrix[col, k];
                        matrix[col, k] = matrix[pivot, k];
                        matrix[pivot, k] = h;
                    }
                }
                for (int row = col + 1; row < count; ++row)
                {
                    double scale = matrix[row, col] / matrix[col, col];
                    for (int k = col + 1; k <= count; ++k)
                        matrix[row, k] -= scale * matrix[col, k];
                }
            }

            for (int row = count - 1; row >= 0; --row)
            {
                double value = matrix[row, count];
                for (int k = row + 1; k < count; ++k)
                    value -= matrix[row, k] * potential[k];
                potential[row] = value / matrix[row, row];
            }
        }
    }
}
