using ButaneMeasurement;

// Typical commercial n‑butane SG60
double sg60 = 0.584;
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);
Console.WriteLine($"SG60 {sg60} = {rho60:F4} lb/gal");

// Example: measured alpha60 (batch-specific)
double alpha60 = 0.00150; // 1/°F (example only — replace with lab/API values)

var engine = new ButaneCorrectionEngine(alpha60: alpha60);

double tempObsF = 30.0;
double ctl = engine.CTL(tempObsF, rho60);
Console.WriteLine($"CTL @30°F → 60°F: {ctl}");

double volObs = 1000.0;
double volBase = engine.VolumeObservedToBase(volObs, tempObsF, rho60);
Console.WriteLine($"{volObs} gal @30°F = {volBase} gal @60°F");

double massLb = 10000;
double vol60 = engine.MassToVolume(massLb, rho60);
Console.WriteLine($"{massLb} lb → {vol60} gal @60°F");

