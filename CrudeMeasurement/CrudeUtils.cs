using System;

namespace CrudeMeasurement;

public interface ICrudeAlpha60Model
{
    double GetAlpha60(double rho60KgM3);
}

/// <summary>
/// API MPMS 11.1 Group 1 alpha60 model.
/// </summary>
public sealed class ApiMpms111Group1Alpha60Model : ICrudeAlpha60Model
{
    public double GetAlpha60(double rho60KgM3)
    {
        return CrudeAlpha60.FromRhoKgM3(rho60KgM3);
    }
}

/// <summary>
/// Provides unit conversions and density/API/SG utilities for crude oil.
/// Based on API MPMS Chapter 11.1 standard relationships.
/// (Water density at 60°F ? 999.016 kg/m³)
/// </summary>
public static class CrudeDensityUtils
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

    /// <summary>
    /// Converts API gravity to specific gravity at 60°F.
    /// SG60 = 141.5 / (API + 131.5)
    /// </summary>
    public static double ApiToSG60(double api)
    {
        return 141.5 / (api + 131.5);
    }

    /// <summary>
    /// Converts specific gravity at 60°F to API gravity.
    /// </summary>
    public static double SG60ToApi(double sg60)
    {
        return (141.5 / sg60) - 131.5;
    }

    /// <summary>
    /// Converts specific gravity at 60°F to density in lb/gal at 60°F.
    /// </summary>
    public static double SG60ToRho60LbGal(double sg60)
    {
        double rhoWaterLbGal = KgM3ToLbGal(RhoWater60KgM3);
        return sg60 * rhoWaterLbGal;
    }

    /// <summary>
    /// Converts API gravity to density in lb/gal at 60°F.
    /// </summary>
    public static double ApiToRho60LbGal(double api)
    {
        return SG60ToRho60LbGal(ApiToSG60(api));
    }

    /// <summary>
    /// Converts density in lb/gal at 60°F to API gravity.
    /// </summary>
    public static double Rho60LbGalToApi(double rho60LbGal)
    {
        double rhoWaterLbGal = KgM3ToLbGal(RhoWater60KgM3);
        double sg60 = rho60LbGal / rhoWaterLbGal;
        return SG60ToApi(sg60);
    }

    /// <summary>
    /// Converts density in lb/gal to barrels per metric ton (used in crude trading).
    /// </summary>
    public static double LbGalToBarrelsPerMetricTon(double rho60LbGal)
    {
        double rhoKgM3 = LbGalToKgM3(rho60LbGal);
        // 1 metric ton = 1000 kg; 1 bbl = 0.158987 m³
        return 1000.0 / (rhoKgM3 * 0.158987294928);
    }
}

/// <summary>
/// Computes the thermal expansion coefficient ??? for crude oil
/// using the API MPMS Chapter 11.1 (Table 6B) polynomial.
/// Valid for crude oils (Group 1): API gravity 0–100 °API.
/// </summary>
public static class CrudeAlpha60
{
    private const double K0 = 341.0957;

    /// <summary>
    /// Returns ??? (1/°F) for crude oil given density at 60°F in kg/m³.
    /// Formula: ??? = K0 / ???²   (API MPMS 11.1 Group 1)
    /// </summary>
    public static double FromRhoKgM3(double rho60KgM3)
    {
        if (rho60KgM3 <= 0)
            throw new ArgumentOutOfRangeException(nameof(rho60KgM3), "Density must be positive.");

        return K0 / (rho60KgM3 * rho60KgM3);
    }

    /// <summary>
    /// Returns ??? (1/°F) for crude oil given density at 60°F in lb/gal.
    /// </summary>
    public static double FromRhoLbGal(double rho60LbGal)
    {
        double rhoKgM3 = CrudeDensityUtils.LbGalToKgM3(rho60LbGal);
        return FromRhoKgM3(rhoKgM3);
    }

    /// <summary>
    /// Returns ??? (1/°F) for crude oil given API gravity.
    /// </summary>
    public static double FromApi(double api)
    {
        double rho60LbGal = CrudeDensityUtils.ApiToRho60LbGal(api);
        return FromRhoLbGal(rho60LbGal);
    }
}

/// <summary>
/// Temperature correction engine for crude oil.
/// CTL = exp( ???? · ?T · (1 + 0.8 · ??? · ?T) )
/// where ?T = T_observed ? T_base (°F).
/// </summary>
public sealed class CrudeCorrectionEngine
{
    private readonly ICrudeAlpha60Model _alpha60Model;

    public double BaseTempF { get; }
    public int? Rounding { get; }
    public int MaxIterations { get; }
    public double ConvergenceTolerance { get; }

    public CrudeCorrectionEngine(double baseTempF = 60.0, int? rounding = 5)
        : this(null, baseTempF, rounding)
    {
    }

    public CrudeCorrectionEngine(
        ICrudeAlpha60Model? alpha60Model,
        double baseTempF = 60.0,
        int? rounding = 5,
        int maxIterations = 20,
        double convergenceTolerance = 1e-12)
    {
        _alpha60Model = alpha60Model ?? new ApiMpms111Group1Alpha60Model();
        BaseTempF = baseTempF;
        Rounding = rounding;
        MaxIterations = maxIterations;
        ConvergenceTolerance = convergenceTolerance;
    }

    private double ResolveAlpha60(double rho60LbGal)
    {
        double rho60KgM3 = CrudeDensityUtils.LbGalToKgM3(rho60LbGal);
        return _alpha60Model.GetAlpha60(rho60KgM3);
    }

    private double ComputeCtl(double tempObsF, double rho60LbGal, bool applyRounding)
    {
        double a60 = ResolveAlpha60(rho60LbGal);
        double dT = tempObsF - BaseTempF;
        double ctl = Math.Exp(-a60 * dT * (1.0 + 0.8 * a60 * dT));

        if (applyRounding && Rounding.HasValue)
            return Math.Round(ctl, Rounding.Value);

        return ctl;
    }

    /// <summary>
    /// Computes CTL (Volume Correction Factor) using the API MPMS 11.1 exponential equation.
    /// </summary>
    public double CTL(double tempObsF, double rho60LbGal)
    {
        return ComputeCtl(tempObsF, rho60LbGal, applyRounding: true);
    }

    /// <summary>
    /// Combined temperature and pressure correction factor.
    /// Pressure correction is not implemented in this simplified model.
    /// </summary>
    public double CTPL(double tempObsF, double rho60LbGal, double pressurePsi = 0.0)
    {
        if (Math.Abs(pressurePsi) > 0.0)
            throw new NotSupportedException("Pressure correction is not implemented.");

        return CTL(tempObsF, rho60LbGal);
    }

    /// <summary>
    /// Converts observed volume (at tempObsF) to base volume at 60°F.
    /// V?? = V_obs × CTL
    /// </summary>
    public double VolumeObservedToBase(double volObsGal, double tempObsF, double rho60LbGal)
    {
        return volObsGal * CTL(tempObsF, rho60LbGal);
    }

    /// <summary>
    /// Converts base volume at 60°F to observed volume at tempObsF.
    /// V_obs = V?? / CTL
    /// </summary>
    public double VolumeBaseToObserved(double volBaseGal, double tempObsF, double rho60LbGal)
    {
        return volBaseGal / CTL(tempObsF, rho60LbGal);
    }

    /// <summary>
    /// Converts base density (???) to observed density at tempObsF.
    /// ?_obs = ??? / CTL
    /// </summary>
    public double DensityBaseToObserved(double rho60LbGal, double tempObsF)
    {
        return rho60LbGal / ComputeCtl(tempObsF, rho60LbGal, applyRounding: false);
    }

    /// <summary>
    /// Converts observed density at tempObsF to base density at 60°F.
    /// ??? = ?_obs × CTL
    /// </summary>
    public double DensityObservedToBase(double rhoObsLbGal, double tempObsF)
    {
        if (rhoObsLbGal <= 0)
            throw new ArgumentOutOfRangeException(nameof(rhoObsLbGal), "Density must be positive.");

        double rho60 = rhoObsLbGal;
        for (int i = 0; i < MaxIterations; i++)
        {
            double next = rhoObsLbGal * ComputeCtl(tempObsF, rho60, applyRounding: false);
            if (Math.Abs(next - rho60) <= ConvergenceTolerance)
            {
                rho60 = next;
                break;
            }

            rho60 = next;
        }

        return Rounding.HasValue ? Math.Round(rho60, Rounding.Value) : rho60;
    }

    /// <summary>
    /// Converts mass in pounds to volume in gallons at 60°F.
    /// V = m / ???
    /// </summary>
    public double MassToVolume(double massLb, double rho60LbGal)
    {
        return massLb / rho60LbGal;
    }

    /// <summary>
    /// Converts volume in gallons at 60°F to mass in pounds.
    /// m = V × ???
    /// </summary>
    public double VolumeToMass(double volumeGal, double rho60LbGal)
    {
        return volumeGal * rho60LbGal;
    }

    /// <summary>
    /// Converts base volume in gallons at 60°F to barrels (1 bbl = 42 gal).
    /// </summary>
    public double GallonsToBarrels(double gallons)
    {
        return gallons / 42.0;
    }

    /// <summary>
    /// Converts barrels to gallons at 60°F.
    /// </summary>
    public double BarrelsToGallons(double barrels)
    {
        return barrels * 42.0;
    }

    /// <summary>
    /// Converts observed barrel volume to base barrels at 60°F.
    /// </summary>
    public double BarrelsObservedToBase(double bblObs, double tempObsF, double rho60LbGal)
    {
        return bblObs * CTL(tempObsF, rho60LbGal);
    }
}
