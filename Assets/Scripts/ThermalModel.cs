using System;

namespace Lab40
{
    // Temperatures in kelvin, time in seconds, power in watts.
    public sealed class ThermalModel
    {
        private readonly double ambient, capacity, loss, power, fanMultiplier, halfBand;

        public double Temperature { get; private set; }
        public bool Heating { get; private set; }

        public ThermalModel(double ambient, double capacity, double loss, double power,
                            double fanMultiplier, double halfBand)
        {
            this.ambient = ambient;
            this.capacity = Math.Max(0.1, capacity);
            this.loss = Math.Max(0.001, loss);
            this.power = Math.Max(0.0, power);
            this.fanMultiplier = Math.Max(1.0, fanMultiplier);
            this.halfBand = Math.Max(0.05, halfBand);
            Temperature = ambient;
        }

        // Exact exponential on each interval of constant heater power.
        // Split a long frame at the actual switching instant.
        public void Advance(double seconds, double setpoint, bool fan)
        {
            double h = loss * (fan ? fanMultiplier : 1.0);
            double tau = capacity / h;
            bool enabled = setpoint > 290.01;
            if (!enabled || Temperature >= setpoint + halfBand) Heating = false;
            else if (Temperature <= setpoint - halfBand) Heating = true;

            while (seconds > 0.0)
            {
                double equilibrium = ambient + (Heating ? power / h : 0.0);
                double threshold = setpoint + (Heating ? halfBand : -halfBand);
                bool crossing = enabled && (Heating
                    ? equilibrium > threshold && Temperature < threshold
                    : equilibrium < threshold && Temperature > threshold);

                if (crossing)
                {
                    double untilSwitch = -tau * Math.Log((threshold - equilibrium) /
                                                           (Temperature - equilibrium));
                    if (untilSwitch <= seconds)
                    {
                        Temperature = threshold;
                        seconds -= Math.Max(0.0, untilSwitch);
                        Heating = !Heating;
                        continue;
                    }
                }

                Temperature = equilibrium + (Temperature - equilibrium) * Math.Exp(-seconds / tau);
                break;
            }
        }
    }

    public sealed class SampleModel
    {
        public const double BoltzmannEV = 8.617333262145e-5;
        private readonly double gap, crossover, mobilityRatio, resistance290;
        public double BandGapEV => gap;

        public SampleModel(double gapEV, double crossoverK, double holeToElectronMobility,
                           double ohmsAt290)
        {
            gap = Math.Max(0.01, gapEV);
            crossover = Math.Max(1.0, crossoverK);
            mobilityRatio = Math.Max(0.01, holeToElectronMobility);
            resistance290 = Math.Max(0.01, ohmsAt290);
        }

        private double RelativeConductance(double t)
        {
            double u = Math.Pow(t / crossover, 1.5) *
                Math.Exp(-gap / (2.0 * BoltzmannEV) * (1.0 / t - 1.0 / crossover));
            double asymmetry = (1.0 - mobilityRatio) / (1.0 + mobilityRatio);
            return Math.Pow(crossover / t, 1.5) * (Math.Sqrt(1.0 + u * u) + asymmetry);
        }

        public double Resistance(double t)
        {
            return resistance290 * RelativeConductance(290.0) / RelativeConductance(t);
        }
    }
}
