# ButaneMeasurement - n-Butane Volume and Temperature Correction Library

A C# library for n-butane temperature correction calculations using equation-based methods (no proprietary tables).

## Overview

The CTL/VCF exponential formula and thermal‑expansion‑based correction workflow are consistent with:

API 2540 Volume Correction Factor procedure, which uses correlation parameters for density shift and temperature‑based correction, including computation of the VCF from thermal expansion terms. [globalcodestreet.com]
API Gravity & Specific Gravity Fundamentals, which defines SG↔API↔density relationships and the water baseline at 60 °F. [standardsservice.com]

This C# engine uses:

The equation-based CTL/VCF form used in API correlation workflows (legal to implement; math is not copyrighted).
No table lookups, which avoids copyright issues.
Your own α₆₀ model hook, so you can plug in your licensed coefficients from MPMS 11.2.4.


✅ Goals of This Implementation
✔ 100% table‑free, pure equation‑based
✔ N‑butane compatible
✔ Accepts SG60/API/ρ60 input
✔ Accepts direct α₆₀ OR α₆₀‑model function
✔ Computes:

CTL/VCF
Observed ↔ Base volume
Observed ↔ Base density
Mass ↔ Volume conversions

---

## Classes

### 1. `DensityUtils` (Static Utility Class)

Provides unit conversions and density/API/SG utilities based on industry-standard relationships for liquid hydrocarbons.

**Key Constants:**
- Water density at 60°F: 999.016 kg/m³

**Available Methods:**

| Method | Description |
|--------|-------------|
| `KgM3ToLbGal(double rhoKgM3)` | Converts density from kg/m³ to lb/gal |
| `LbGalToKgM3(double rhoLbGal)` | Converts density from lb/gal to kg/m³ |
| `ApiToSG60(double api)` | Converts API gravity to specific gravity at 60°F |
| `SG60ToApi(double sg60)` | Converts specific gravity at 60°F to API gravity |
| `SG60ToRho60LbGal(double sg60)` | Converts SG60 to density in lb/gal at 60°F |
| `ApiToRho60LbGal(double api)` | Converts API gravity to density in lb/gal at 60°F |

### 2. `Alpha60Model`

A flexible alpha60 (thermal expansion coefficient) model that allows you to plug in your own MPMS 11.2.4 coefficients or custom functions.

**Constructor:**
```csharp
public Alpha60Model(Func<double, double> func)
```

**Method:**
- `GetAlpha60(double rho60LbGal)`: Returns α₆₀ for a given density

### 3. `ButaneCorrectionEngine`

Fully equation-based correction engine for n-butane temperature corrections.

**Formula Used:**
```
CTL = exp( -α₆₀ × ΔT × (1 + 0.8 × α₆₀ × ΔT) )
```

**Constructor Parameters:**
- `alpha60` (optional): Fixed α₆₀ value (1/°F)
- `alpha60Model` (optional): Alpha60Model instance for density-dependent α₆₀
- `baseTempF`: Base temperature in °F (default: 60.0)
- `rounding`: Decimal places for CTL rounding (default: 5)

**Available Methods:**

| Method | Description |
|--------|-------------|
| `CTL(tempObsF, rho60LbGal)` | Calculate Correction for Temperature to base temp (CTL/VCF) |
| `VolumeObservedToBase(volObsGal, tempObsF, rho60LbGal)` | Convert observed volume to base (60°F) volume |
| `VolumeBaseToObserved(volBaseGal, tempObsF, rho60LbGal)` | Convert base volume to observed volume at temperature |
| `DensityBaseToObserved(rho60LbGal, tempObsF)` | Convert base density to observed density |
| `DensityObservedToBase(rhoObsLbGal, tempObsF, rho60LbGal)` | Convert observed density to base density |
| `MassToVolume(massLb, rhoLbGal)` | Convert mass in pounds to volume in gallons |
| `VolumeToMass(volumeGal, rhoLbGal)` | Convert volume in gallons to mass in pounds |

---

## Usage Examples

### Example 1: Basic Density Conversions

```csharp
using ButaneMeasurement;

// Convert specific gravity to density in lb/gal
double sg60 = 0.584;  // Typical commercial n-butane
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);
Console.WriteLine($"SG60 {sg60} = {rho60:F4} lb/gal");
// Output: SG60 0.584 = 4.8651 lb/gal

// Convert API gravity to density
double apiGravity = 110.0;
double rhoFromApi = DensityUtils.ApiToRho60LbGal(apiGravity);
Console.WriteLine($"API {apiGravity} = {rhoFromApi:F4} lb/gal");

// Convert between API and SG
double sg = DensityUtils.ApiToSG60(apiGravity);
Console.WriteLine($"API {apiGravity} = SG60 {sg:F4}");
```

### Example 2: Temperature Correction with Fixed α₆₀

```csharp
using ButaneMeasurement;

// Setup: n-butane with fixed thermal expansion coefficient
double sg60 = 0.584;
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);
double alpha60 = 0.00150;  // 1/°F (example - use lab/API values)

var engine = new ButaneCorrectionEngine(alpha60: alpha60);

// Calculate CTL at 30°F
double tempObsF = 30.0;
double ctl = engine.CTL(tempObsF, rho60);
Console.WriteLine($"CTL at {tempObsF}°F → 60°F: {ctl:F5}");
// Output: CTL at 30°F → 60°F: 1.04771

// Convert observed volume to base volume (60°F)
double volObs = 1000.0;  // gallons at 30°F
double volBase = engine.VolumeObservedToBase(volObs, tempObsF, rho60);
Console.WriteLine($"{volObs} gal @ {tempObsF}°F = {volBase:F2} gal @ 60°F");
// Output: 1000 gal @ 30°F = 1047.71 gal @ 60°F
```

### Example 3: Mass-Volume Conversions

```csharp
using ButaneMeasurement;

double sg60 = 0.584;
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);
double alpha60 = 0.00150;

var engine = new ButaneCorrectionEngine(alpha60: alpha60);

// Convert mass to volume at base conditions
double massLb = 10000.0;
double vol60 = engine.MassToVolume(massLb, rho60);
Console.WriteLine($"{massLb} lb = {vol60:F2} gal @ 60°F");
// Output: 10000 lb = 2055.47 gal @ 60°F

// Convert volume to mass
double volumeGal = 500.0;
double mass = engine.VolumeToMass(volumeGal, rho60);
Console.WriteLine($"{volumeGal} gal = {mass:F2} lb");
// Output: 500 gal = 2432.55 lb
```

### Example 4: Using Alpha60Model for Density-Dependent α₆₀

```csharp
using ButaneMeasurement;

// Create a custom alpha60 model based on density
// (Replace this with your MPMS 11.2.4 coefficients)
var alpha60Model = new Alpha60Model(rho60LbGal =>
{
    // Example polynomial model (use your own coefficients)
    return 0.0012 + (rho60LbGal - 4.8) * 0.0001;
});

var engine = new ButaneCorrectionEngine(alpha60Model: alpha60Model);

double sg60 = 0.584;
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);

// CTL calculation will use density-dependent α₆₀
double tempObsF = 40.0;
double ctl = engine.CTL(tempObsF, rho60);
Console.WriteLine($"CTL with density-dependent α₆₀: {ctl:F5}");
```

### Example 5: Complete Workflow - Tank Measurement

```csharp
using ButaneMeasurement;

// Step 1: Define product properties
double sg60 = 0.584;  // n-butane specific gravity
double rho60 = DensityUtils.SG60ToRho60LbGal(sg60);
double alpha60 = 0.00150;

// Step 2: Create correction engine
var engine = new ButaneCorrectionEngine(alpha60: alpha60);

// Step 3: Measured conditions
double tempObserved = 35.0;  // °F
double volObserved = 5000.0;  // gallons measured at 35°F

// Step 4: Correct to base conditions (60°F)
double volBase = engine.VolumeObservedToBase(volObserved, tempObserved, rho60);
Console.WriteLine($"Observed: {volObserved:F2} gal @ {tempObserved}°F");
Console.WriteLine($"Base (60°F): {volBase:F2} gal");

// Step 5: Calculate mass
double totalMass = engine.VolumeToMass(volBase, rho60);
Console.WriteLine($"Total mass: {totalMass:F2} lb");

// Step 6: Calculate observed density
double rhoObserved = engine.DensityBaseToObserved(rho60, tempObserved);
Console.WriteLine($"Density @ {tempObserved}°F: {rhoObserved:F4} lb/gal");
Console.WriteLine($"Density @ 60°F: {rho60:F4} lb/gal");
```

---

## Notes

- All temperature inputs are in degrees Fahrenheit (°F)
- Volume units are in U.S. gallons
- Density units are in pounds per gallon (lb/gal)
- Mass units are in pounds (lb)
- Default base temperature is 60°F (standard API reference)
- The α₆₀ (alpha60) coefficient is in units of 1/°F

## References

- API Manual of Petroleum Measurement Standards (MPMS) Chapter 11.2.4
- API 2540 Volume Correction Factor procedures
- Standard water density: 999.016 kg/m³ at 60°F

---

# CrudeMeasurement - Crude Oil Volume and Temperature Correction Library

A C# library for crude oil temperature correction calculations following **API MPMS Chapter 11.1** (Table 6B, Group 1). Like the ButaneMeasurement project, it is fully equation-based with no proprietary table lookups.

## Overview

Crude oil CTL corrections use the Group 1 polynomial defined in API MPMS Chapter 11.1 to derive the thermal expansion coefficient (α₆₀) directly from the product density at 60°F. This means no user-supplied α₆₀ is needed — it is computed automatically from API gravity or density.

✅ Goals of This Implementation
✔ 100% table-free, pure equation‑based
✔ Crude oil (Group 1) compatible — API gravity range 0–100 °API
✔ Accepts API gravity, SG60, or lb/gal input
✔ Derives α₆₀ automatically via the MPMS 11.1 Group 1 polynomial
✔ Computes:

- CTL/VCF
- Observed ↔ Base volume (gallons and barrels)
- Observed ↔ Base density (iterative solver for the inverse)
- Mass ↔ Volume conversions
- Barrels per metric ton (crude trading unit)

---

## Classes

### 1. `CrudeDensityUtils` (Static Utility Class)

Provides unit conversions and density/API/SG utilities for crude oil.

**Key Constants:**
- Water density at 60°F: 999.016 kg/m³
- Gallons per barrel: 42

**Available Methods:**

| Method | Description |
|--------|-------------|
| `KgM3ToLbGal(double rhoKgM3)` | Converts density from kg/m³ to lb/gal |
| `LbGalToKgM3(double rhoLbGal)` | Converts density from lb/gal to kg/m³ |
| `ApiToSG60(double api)` | Converts API gravity to specific gravity at 60°F |
| `SG60ToApi(double sg60)` | Converts specific gravity at 60°F to API gravity |
| `SG60ToRho60LbGal(double sg60)` | Converts SG60 to density in lb/gal at 60°F |
| `ApiToRho60LbGal(double api)` | Converts API gravity to density in lb/gal at 60°F |
| `Rho60LbGalToApi(double rho60LbGal)` | Converts density in lb/gal at 60°F to API gravity |
| `LbGalToBarrelsPerMetricTon(double rho60LbGal)` | Converts density to barrels per metric ton |

### 2. `CrudeAlpha60` (Static Utility Class)

Computes α₆₀ (thermal expansion coefficient, 1/°F) for crude oil using the **API MPMS Chapter 11.1 Group 1 polynomial**.

**Formula:**
```
α₆₀ = K₀ / ρ₆₀²     where K₀ = 341.0957, ρ₆₀ in kg/m³
```

**Available Methods:**

| Method | Description |
|--------|-------------|
| `FromRhoKgM3(double rho60KgM3)` | Computes α₆₀ from density in kg/m³ |
| `FromRhoLbGal(double rho60LbGal)` | Computes α₆₀ from density in lb/gal |
| `FromApi(double api)` | Computes α₆₀ from API gravity |

### 3. `CrudeCorrectionEngine`

The main correction engine. α₆₀ is derived internally from ρ₆₀ on every call — no manual coefficient is required.

**Constructor:**
```csharp
public CrudeCorrectionEngine(double baseTempF = 60.0, int? rounding = 5)
```

**Available Methods:**

| Method | Description |
|--------|-------------|
| `CTL(double tempObsF, double rho60LbGal)` | Computes the Volume Correction Factor |
| `VolumeObservedToBase(double volObsGal, double tempObsF, double rho60LbGal)` | Converts observed gallons to base gallons at 60°F |
| `VolumeBaseToObserved(double volBaseGal, double tempObsF, double rho60LbGal)` | Converts base gallons to observed gallons |
| `BarrelsObservedToBase(double bblObs, double tempObsF, double rho60LbGal)` | Converts observed barrels to base barrels at 60°F |
| `DensityBaseToObserved(double rho60LbGal, double tempObsF)` | Converts base density to observed density |
| `DensityObservedToBase(double rhoObsLbGal, double tempObsF)` | Converts observed density to base density (iterative) |
| `MassToVolume(double massLb, double rho60LbGal)` | Converts mass in lb to volume in gallons at 60°F |
| `VolumeToMass(double volumeGal, double rho60LbGal)` | Converts volume in gallons to mass in lb |
| `GallonsToBarrels(double gallons)` | Converts gallons to barrels (÷ 42) |
| `BarrelsToGallons(double barrels)` | Converts barrels to gallons (× 42) |

---

## Usage Examples

### Example 1: Density from API Gravity

```csharp
using CrudeMeasurement;

double api   = 35.0;   // medium crude
double rho60 = CrudeDensityUtils.ApiToRho60LbGal(api);
double sg60  = CrudeDensityUtils.ApiToSG60(api);
Console.WriteLine($"API {api}° → SG60 = {sg60:F4}, ρ₆₀ = {rho60:F4} lb/gal");

// Barrels per metric ton
double bblPerMT = CrudeDensityUtils.LbGalToBarrelsPerMetricTon(rho60);
Console.WriteLine($"Barrels per metric ton: {bblPerMT:F2}");
```

### Example 2: Temperature Correction (CTL)

```csharp
using CrudeMeasurement;

double api   = 35.0;
double rho60 = CrudeDensityUtils.ApiToRho60LbGal(api);

var engine = new CrudeCorrectionEngine();

double tempObsF = 95.0;
double ctl = engine.CTL(tempObsF, rho60);
Console.WriteLine($"CTL at {tempObsF}°F → 60°F: {ctl:F5}");
```

### Example 3: Volume Correction (Gallons and Barrels)

```csharp
using CrudeMeasurement;

double api   = 35.0;
double rho60 = CrudeDensityUtils.ApiToRho60LbGal(api);
var engine   = new CrudeCorrectionEngine();

double tempObsF  = 95.0;
double volObsGal = 1_000_000.0;

double volBaseGal = engine.VolumeObservedToBase(volObsGal, tempObsF, rho60);
Console.WriteLine($"{volObsGal:N0} gal @{tempObsF}°F = {volBaseGal:N2} gal @60°F");

double bblObs  = engine.GallonsToBarrels(volObsGal);
double bblBase = engine.BarrelsObservedToBase(bblObs, tempObsF, rho60);
Console.WriteLine($"{bblObs:N2} bbl @{tempObsF}°F = {bblBase:N2} bbl @60°F");
```

### Example 4: Mass–Volume Conversions

```csharp
using CrudeMeasurement;

double api   = 35.0;
double rho60 = CrudeDensityUtils.ApiToRho60LbGal(api);
var engine   = new CrudeCorrectionEngine();

double massLb = 500_000.0;
double vol60  = engine.MassToVolume(massLb, rho60);
double bbl60  = engine.GallonsToBarrels(vol60);
Console.WriteLine($"{massLb:N0} lb → {vol60:N2} gal @60°F ({bbl60:N2} bbl)");

double massBack = engine.VolumeToMass(vol60, rho60);
Console.WriteLine($"{vol60:N2} gal → {massBack:N0} lb");
```

### Example 5: Density Round-Trip (Base ↔ Observed)

```csharp
using CrudeMeasurement;

double api      = 35.0;
double rho60    = CrudeDensityUtils.ApiToRho60LbGal(api);
var engine      = new CrudeCorrectionEngine();
double tempObsF = 95.0;

// Base → Observed
double rhoObs = engine.DensityBaseToObserved(rho60, tempObsF);
Console.WriteLine($"ρ₆₀ {rho60:F4} lb/gal → ρ_obs @{tempObsF}°F = {rhoObs:F4} lb/gal");

// Observed → Base (iterative solver)
double rho60Recovered = engine.DensityObservedToBase(rhoObs, tempObsF);
Console.WriteLine($"ρ_obs {rhoObs:F4} lb/gal → ρ₆₀ = {rho60Recovered:F4} lb/gal");
```

---

## Notes

- All temperature inputs are in degrees Fahrenheit (°F)
- Volume units are in U.S. gallons unless otherwise noted
- Density units are in pounds per gallon (lb/gal)
- Mass units are in pounds (lb)
- Default base temperature is 60°F (standard API reference)
- α₆₀ is computed automatically — no user-supplied coefficient is needed
- `DensityObservedToBase` uses a 10-iteration fixed-point solver (converges rapidly for crude)

## References

- API Manual of Petroleum Measurement Standards (MPMS) Chapter 11.1 — Crude Oil CTL (Table 6B, Group 1)
- API 2540 Volume Correction Factor procedures
- Standard water density: 999.016 kg/m³ at 60°F
"# NGLMeasurement" 
