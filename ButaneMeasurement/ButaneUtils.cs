using System;

namespace ButaneMeasurement;



    /// <summary>
    /// Provides unit conversions and density/API/SG utilities.
    /// Based on industry-standard relationships for liquid hydrocarbons.
    /// (Water density at 60°F ≈ 999.016 kg/m³) [2](https://www.standardsservice.com/standards/API-MPMS-Chapter-11-2-4/)
    /// </summary>
    public static class DensityUtils
    {
        private const double RhoWater60KgM3 = 999.016;
        private const double KgM3ToLbFt3 = 0.0624279606;
        private const double Ft3PerGallon = 0.13368055555555555;

        public static double KgM3ToLbGal(double rhoKgM3)
        {
            double lbFt3 = rhoKgM3 * KgM3ToLbFt3;
            return lbFt3 * Ft3PerGallon;
        }

        public static double LbGalToKgM3(double rhoLbGal)
        {
            double lbFt3 = rhoLbGal / Ft3PerGallon;
            return lbFt3 / KgM3ToLbFt3;
        }

        public static double ApiToSG60(double api)
        {
            return 141.5 / (api + 131.5);
        }

        public static double SG60ToApi(double sg60)
        {
            return (141.5 / sg60) - 131.5;
        }

        public static double SG60ToRho60LbGal(double sg60)
        {
            double rhoWaterLbGal = KgM3ToLbGal(RhoWater60KgM3);
            return sg60 * rhoWaterLbGal;
        }

        public static double ApiToRho60LbGal(double api)
        {
            return SG60ToRho60LbGal(ApiToSG60(api));
        }
    }

    /// <summary>
    /// A flexible alpha60 model you can replace with your MPMS 11.2.4 coefficients.
    /// </summary>
    public class Alpha60Model
    {
        private readonly Func<double, double> _func;

        public Alpha60Model(Func<double, double> func)
        {
            _func = func;
        }

        public double GetAlpha60(double rho60LbGal)
        {
            return _func(rho60LbGal);
        }
    }

    /// <summary>
    /// Fully equation-based correction engine for n-butane (no tables).
    /// Uses the exponential CTL/VCF equation found in standard VCF workflows
    /// such as API 2540 temperature-correction procedures. [1](https://www.globalcodestreet.com/standards/API-MPMS-Chapter-11-2-4/)
    /// 
    /// CTL = exp( -a60 * dT * (1 + 0.8 * a60 * dT) )
    /// </summary>
    public class ButaneCorrectionEngine
    {
        private readonly double? _alpha60;
        private readonly Alpha60Model _alpha60Model;

        public double BaseTempF { get; }
        public int? Rounding { get; }

        public ButaneCorrectionEngine(
            double? alpha60 = null,
            Alpha60Model alpha60Model = null,
            double baseTempF = 60.0,
            int? rounding = 5)
        {
            _alpha60 = alpha60;
            _alpha60Model = alpha60Model;
            BaseTempF = baseTempF;
            Rounding = rounding;
        }

        private double ResolveAlpha60(double? rho60LbGal)
        {
            if (_alpha60.HasValue) return _alpha60.Value;
            if (_alpha60Model != null && rho60LbGal.HasValue)
                return _alpha60Model.GetAlpha60(rho60LbGal.Value);

            throw new InvalidOperationException(
                "Must supply alpha60 OR alpha60 model + rho60.");
        }

        /// <summary>
        /// Compute CTL/VCF using exponential equation.
        /// </summary>
        public double CTL(double tempObsF, double? rho60LbGal = null)
        {
            double a60 = ResolveAlpha60(rho60LbGal);
            double dT = tempObsF - BaseTempF;

            double ctl = Math.Exp(-a60 * dT * (1 + 0.8 * a60 * dT));

            if (Rounding.HasValue)
                return Math.Round(ctl, Rounding.Value);

            return ctl;
        }

        public double VolumeObservedToBase(double volObsGal, double tempObsF, double? rho60LbGal = null)
        {
            return volObsGal * CTL(tempObsF, rho60LbGal);
        }

        public double VolumeBaseToObserved(double volBaseGal, double tempObsF, double? rho60LbGal = null)
        {
            return volBaseGal / CTL(tempObsF, rho60LbGal);
        }

        public double DensityBaseToObserved(double rho60LbGal, double tempObsF)
        {
            return rho60LbGal / CTL(tempObsF, rho60LbGal);
        }

        public double DensityObservedToBase(double rhoObsLbGal, double tempObsF, double? rho60LbGal = null)
        {
            return rhoObsLbGal * CTL(tempObsF, rho60LbGal);
        }

        public double MassToVolume(double massLb, double rhoLbGal)
        {
            return massLb / rhoLbGal;
        }

        public double VolumeToMass(double volumeGal, double rhoLbGal)
        {
            return volumeGal * rhoLbGal;
        }
    }
