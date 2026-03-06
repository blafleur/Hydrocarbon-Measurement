using CrudeMeasurement;

// --- Density from API gravity ---
double api = 35.0; // typical medium crude
double rho60 = CrudeDensityUtils.ApiToRho60LbGal(api);
double sg60 = CrudeDensityUtils.ApiToSG60(api);
Console.WriteLine($"API {api}° ? SG60 = {sg60:F4}, ??? = {rho60:F4} lb/gal");

// Reverse: lb/gal ? API
double apiBack = CrudeDensityUtils.Rho60LbGalToApi(rho60);
Console.WriteLine($"??? {rho60:F4} lb/gal ? API = {apiBack:F2}°");

// Barrels per metric ton (trading unit)
double bblPerMT = CrudeDensityUtils.LbGalToBarrelsPerMetricTon(rho60);
Console.WriteLine($"Barrels per metric ton: {bblPerMT:F2}");

Console.WriteLine();

// --- CTL / Volume Correction ---
var engine = new CrudeCorrectionEngine();

double tempObsF = 95.0; // pipeline temperature
double ctl = engine.CTL(tempObsF, rho60);
Console.WriteLine($"CTL @{tempObsF}°F ? 60°F: {ctl}");

// Observed gallons ? base gallons
double volObsGal = 1_000_000.0;
double volBaseGal = engine.VolumeObservedToBase(volObsGal, tempObsF, rho60);
Console.WriteLine($"{volObsGal:N0} gal @{tempObsF}°F = {volBaseGal:N2} gal @60°F");

// Observed barrels ? base barrels
double bblObs = engine.GallonsToBarrels(volObsGal);
double bblBase = engine.BarrelsObservedToBase(bblObs, tempObsF, rho60);
Console.WriteLine($"{bblObs:N2} bbl @{tempObsF}°F = {bblBase:N2} bbl @60°F");

Console.WriteLine();

// --- Mass ? Volume ---
double massLb = 500_000.0;
double vol60 = engine.MassToVolume(massLb, rho60);
double bbl60 = engine.GallonsToBarrels(vol60);
Console.WriteLine($"{massLb:N0} lb ? {vol60:N2} gal @60°F ({bbl60:N2} bbl)");

double massBack = engine.VolumeToMass(vol60, rho60);
Console.WriteLine($"{vol60:N2} gal ? {massBack:N0} lb");

Console.WriteLine();

// --- Density correction (base ? observed) ---
double rhoObs = engine.DensityBaseToObserved(rho60, tempObsF);
Console.WriteLine($"??? {rho60:F4} lb/gal @60°F ? ?_obs @{tempObsF}°F = {rhoObs:F4} lb/gal");

// Density correction (observed ? base), iterative
double rho60Recovered = engine.DensityObservedToBase(rhoObs, tempObsF);
Console.WriteLine($"?_obs {rhoObs:F4} lb/gal @{tempObsF}°F ? ??? = {rho60Recovered:F4} lb/gal");
