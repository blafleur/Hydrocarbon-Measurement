# Hydrocarbon Measurement Calculations — Technical Details

> **Purpose:** This document provides all formulas, constants, algorithms, data-flow descriptions, and API surface details needed for an AI agent (or human developer) to faithfully re-implement the butane and crude-oil measurement features in any application.

---

## Table of Contents

1. [Overview](#1-overview)
2. [Shared Physical Constants](#2-shared-physical-constants)
3. [Density / Unit-Conversion Utilities](#3-density--unit-conversion-utilities)
   - 3.1 [kg/m³ ? lb/gal](#31-kgm³--lbgal)
   - 3.2 [API Gravity ? Specific Gravity at 60 °F](#32-api-gravity--specific-gravity-at-60-f)
   - 3.3 [Specific Gravity ? Density at 60 °F (lb/gal)](#33-specific-gravity--density-at-60-f-lbgal)
   - 3.4 [API Gravity ? Density at 60 °F (lb/gal)](#34-api-gravity--density-at-60-f-lbgal)
   - 3.5 [Density (lb/gal) ? API Gravity (crude only)](#35-density-lbgal--api-gravity-crude-only)
   - 3.6 [Density (lb/gal) ? Barrels per Metric Ton (crude only)](#36-density-lbgal--barrels-per-metric-ton-crude-only)
4. [Thermal Expansion Coefficient (???)](#4-thermal-expansion-coefficient-???)
   - 4.1 [Butane — User-Supplied or Model-Based ???](#41-butane--user-supplied-or-model-based-???)
   - 4.2 [Crude Oil — API MPMS 11.1 Group 1 Polynomial](#42-crude-oil--api-mpms-111-group-1-polynomial)
5. [CTL / Volume Correction Factor (VCF)](#5-ctl--volume-correction-factor-vcf)
6. [Butane Correction Engine — Full API](#6-butane-correction-engine--full-api)
7. [Crude Oil Correction Engine — Full API](#7-crude-oil-correction-engine--full-api)
8. [Worked Examples](#8-worked-examples)
   - 8.1 [Butane Example](#81-butane-example)
   - 8.2 [Crude Oil Example](#82-crude-oil-example)
9. [Implementation Notes](#9-implementation-notes)

---

## 1. Overview

This workspace contains two independent .NET 10 console projects that implement **temperature-corrected volume and density calculations** for hydrocarbon custody-transfer measurement:

| Project | Product | Standard Basis |
|---|---|---|
| **ButaneMeasurement** | n-Butane (NGL / LPG) | API MPMS Chapter 11.2.4 (API 2540) |
| **CrudeMeasurement** | Crude Oil | API MPMS Chapter 11.1 (Table 6B, Group 1) |

Both projects share the same core equation for the **CTL (Correction for Temperature on Liquid)**, also called **VCF (Volume Correction Factor)**:

```
CTL = exp( ???? × ?T × (1 + 0.8 × ??? × ?T) )
```

where:
- **???** = thermal expansion coefficient at 60 °F (units: 1/°F)
- **?T** = T_observed ? T_base (°F) ; T_base defaults to **60.0 °F**

The key difference between the two products is **how ??? is determined**:
- **Butane:** ??? is either supplied directly by the caller or resolved from a pluggable `Alpha60Model` delegate.
- **Crude Oil:** ??? is computed automatically from the crude's density at 60 °F using the API MPMS 11.1 Group 1 polynomial.

---

## 2. Shared Physical Constants

| Constant | Symbol | Value | Unit | Notes |
|---|---|---|---|---|
| Density of water at 60 °F | ?_water?? | **999.016** | kg/m³ | NIST / API reference |
| kg/m³ to lb/ft³ conversion | — | **0.0624279606** | lb/ft³ per kg/m³ | Exact IEEE-754 double |
| ft³ per US gallon | — | **0.13368055555555555** | ft³/gal | ? 1/7.48052 |
| Gallons per barrel | — | **42.0** | gal/bbl | US petroleum barrel |
| m³ per barrel | — | **0.158987294928** | m³/bbl | Used in bbl/MT calc |

### Derived: Density of water at 60 °F in lb/gal

```
?_water?? (lb/gal) = ?_water?? (kg/m³) × 0.0624279606 × 0.13368055555555555
                    = 999.016 × 0.0624279606 × 0.13368055555555555
                    ? 8.33712 lb/gal
```

This derived value is used when converting SG?? to lb/gal.

---

## 3. Density / Unit-Conversion Utilities

Both projects implement the same core conversion functions. The crude project adds two extra functions (§3.5, §3.6).

### 3.1 kg/m³ ? lb/gal

**kg/m³ ? lb/gal:**
```
? (lb/ft³) = ? (kg/m³) × 0.0624279606
? (lb/gal) = ? (lb/ft³) × 0.13368055555555555
```

**lb/gal ? kg/m³ (inverse):**
```
? (lb/ft³) = ? (lb/gal) / 0.13368055555555555
? (kg/m³)  = ? (lb/ft³) / 0.0624279606
```

### 3.2 API Gravity ? Specific Gravity at 60 °F

**API ? SG??:**
```
SG?? = 141.5 / (API + 131.5)
```

**SG?? ? API:**
```
API = (141.5 / SG??) ? 131.5
```

### 3.3 Specific Gravity ? Density at 60 °F (lb/gal)

```
??? (lb/gal) = SG?? × ?_water?? (lb/gal)
```

where `?_water?? (lb/gal)` is derived as shown in §2.

### 3.4 API Gravity ? Density at 60 °F (lb/gal)

Composite of §3.2 and §3.3:
```
??? (lb/gal) = SG??_from_API(API) × ?_water?? (lb/gal)
```

### 3.5 Density (lb/gal) ? API Gravity (crude only)

Reverse path:
```
SG?? = ??? (lb/gal) / ?_water?? (lb/gal)
API   = (141.5 / SG??) ? 131.5
```

### 3.6 Density (lb/gal) ? Barrels per Metric Ton (crude only)

Used in crude-oil trading:
```
? (kg/m³)    = LbGalToKgM3( ??? (lb/gal) )          // §3.1 inverse
bbl/MT       = 1000.0 / ( ? (kg/m³) × 0.158987294928 )
```

- 1 metric ton = 1000 kg
- 1 barrel = 0.158987294928 m³

---

## 4. Thermal Expansion Coefficient (???)

### 4.1 Butane — User-Supplied or Model-Based ???

The butane engine supports two modes for obtaining ???:

| Mode | When Used | Description |
|---|---|---|
| **Direct value** | `alpha60` constructor parameter is non-null | The caller provides a fixed ??? (1/°F). Typical commercial n-butane value: **~0.00150 1/°F** |
| **Model-based** | `alpha60Model` constructor parameter is non-null | A delegate/function `f(??? lb/gal) ? ???` is called. The caller must also provide `???` on each call. |

**Resolution priority:** If both `alpha60` and `alpha60Model` are supplied, the direct value takes precedence.

**Error condition:** If neither is supplied (or if model mode is used but `???` is not provided), an `InvalidOperationException` is thrown.

#### Alpha60Model Interface

The model is a simple wrapper around a function delegate:

```
Alpha60Model:
  Constructor: Alpha60Model( Func<double, double> func )
  Method:      double GetAlpha60( double rho60LbGal )
               ? calls the internal function with ??? and returns ???
```

This allows plugging in any correlation, table lookup, or API MPMS 11.2.4 coefficient set.

### 4.2 Crude Oil — API MPMS 11.1 Group 1 Polynomial

For crude oil, ??? is **always** computed from density using the API MPMS Chapter 11.1 Group 1 polynomial.

**Polynomial coefficients:**

| Coefficient | Value |
|---|---|
| K? | **341.0957** |
| K? | **0.0** |
| K? | **0.0** |

**Formula (density in kg/m³):**
```
??? = (K? + K? × ???) / ???²
```

Since K? = 0 and K? = 0 in this implementation, this simplifies to:
```
??? = K? / ???²  =  341.0957 / ???²   (??? in kg/m³)
```

**Input conversion paths:**

| Starting Unit | Conversion Steps |
|---|---|
| ??? (kg/m³) | Direct: `??? = 341.0957 / ???²` |
| ??? (lb/gal) | Convert lb/gal ? kg/m³ (§3.1), then apply formula |
| API gravity | Convert API ? lb/gal (§3.4), then lb/gal ? kg/m³, then apply formula |

**Validation:** ??? must be > 0, otherwise an `ArgumentOutOfRangeException` is thrown.

---

## 5. CTL / Volume Correction Factor (VCF)

Both engines use the same exponential CTL equation:

```
?T  = T_observed (°F) ? T_base (°F)
CTL = exp( ???? × ?T × (1 + 0.8 × ??? × ?T) )
```

**Parameters:**

| Parameter | Default | Notes |
|---|---|---|
| T_base | 60.0 °F | Configurable via constructor |
| Rounding | 5 decimal places | Configurable; set to `null` for no rounding |

**Behavior:**
- When ?T = 0 (observed temp equals base temp), CTL = 1.0 exactly.
- When ?T > 0 (observed is hotter than base), CTL < 1.0 (liquid expands, so base volume is less than observed).
- When ?T < 0 (observed is colder than base), CTL > 1.0 (liquid contracts, so base volume is more than observed).
- If `Rounding` is non-null, the result is rounded to that many decimal places using standard `Math.Round` (banker's rounding / MidpointRounding.ToEven by default in .NET).

---

## 6. Butane Correction Engine — Full API

### Constructor

```
ButaneCorrectionEngine(
    double?      alpha60      = null,     // fixed ??? value (1/°F)
    Alpha60Model alpha60Model = null,     // pluggable model
    double       baseTempF    = 60.0,     // base temperature (°F)
    int?         rounding     = 5         // decimal places for CTL; null = no rounding
)
```

### Methods

| Method | Signature | Formula / Description |
|---|---|---|
| **CTL** | `double CTL(double tempObsF, double? rho60LbGal = null)` | Returns CTL using the equation in §5. ??? is resolved per §4.1. |
| **VolumeObservedToBase** | `double VolumeObservedToBase(double volObsGal, double tempObsF, double? rho60LbGal = null)` | `V_base = V_obs × CTL` |
| **VolumeBaseToObserved** | `double VolumeBaseToObserved(double volBaseGal, double tempObsF, double? rho60LbGal = null)` | `V_obs = V_base / CTL` |
| **DensityBaseToObserved** | `double DensityBaseToObserved(double rho60LbGal, double tempObsF)` | `?_obs = ??? / CTL` |
| **DensityObservedToBase** | `double DensityObservedToBase(double rhoObsLbGal, double tempObsF, double? rho60LbGal = null)` | `??? = ?_obs × CTL` |
| **MassToVolume** | `double MassToVolume(double massLb, double rhoLbGal)` | `V = m / ?` |
| **VolumeToMass** | `double VolumeToMass(double volumeGal, double rhoLbGal)` | `m = V × ?` |

### Key Difference from Crude Engine

- ??? can be a **fixed constant** (no density dependency), making the butane engine usable without knowing ??? at call time.
- `DensityObservedToBase` is a direct multiplication (non-iterative) because ??? is independent of ??? when a fixed value is used.

---

## 7. Crude Oil Correction Engine — Full API

### Constructor

```
CrudeCorrectionEngine(
    double baseTempF = 60.0,     // base temperature (°F)
    int?   rounding  = 5         // decimal places for CTL; null = no rounding
)
```

No ??? parameter — it is always computed from density via the Group 1 polynomial (§4.2).

### Methods

| Method | Signature | Formula / Description |
|---|---|---|
| **CTL** | `double CTL(double tempObsF, double rho60LbGal)` | Returns CTL using §5 equation. ??? is computed from ??? via `CrudeAlpha60.FromRhoLbGal()`. |
| **VolumeObservedToBase** | `double VolumeObservedToBase(double volObsGal, double tempObsF, double rho60LbGal)` | `V_base = V_obs × CTL` |
| **VolumeBaseToObserved** | `double VolumeBaseToObserved(double volBaseGal, double tempObsF, double rho60LbGal)` | `V_obs = V_base / CTL` |
| **DensityBaseToObserved** | `double DensityBaseToObserved(double rho60LbGal, double tempObsF)` | `?_obs = ??? / CTL` |
| **DensityObservedToBase** | `double DensityObservedToBase(double rhoObsLbGal, double tempObsF)` | **Iterative** — see below |
| **MassToVolume** | `double MassToVolume(double massLb, double rho60LbGal)` | `V = m / ?` |
| **VolumeToMass** | `double VolumeToMass(double volumeGal, double rho60LbGal)` | `m = V × ?` |
| **GallonsToBarrels** | `double GallonsToBarrels(double gallons)` | `bbl = gal / 42.0` |
| **BarrelsToGallons** | `double BarrelsToGallons(double barrels)` | `gal = bbl × 42.0` |
| **BarrelsObservedToBase** | `double BarrelsObservedToBase(double bblObs, double tempObsF, double rho60LbGal)` | `bbl_base = bbl_obs × CTL` |

### DensityObservedToBase — Iterative Algorithm

Because ??? for crude depends on ??? (the very value being solved for), a **fixed-point iteration** is used:

```
Algorithm: DensityObservedToBase(?_obs, T_obs)
1. Set ???_estimate = ?_obs          // initial guess
2. Repeat 10 times:
   a. ctl = CTL(T_obs, ???_estimate)   // uses current ??? estimate for ???
   b. ???_estimate = ?_obs × ctl       // update estimate
3. If rounding is set, round result.
4. Return ???_estimate
```

- **10 iterations** is hardcoded and generally sufficient for convergence in petroleum density ranges.
- This iterative approach is **not needed for butane** when a fixed ??? is used.

---

## 8. Worked Examples

### 8.1 Butane Example

**Given:**
- SG?? = 0.584 (typical commercial n-butane)
- ??? = 0.00150 1/°F
- T_observed = 30.0 °F
- V_observed = 1000.0 gallons
- Mass = 10,000 lb

**Step 1: Density at 60 °F**
```
?_water?? (lb/gal) = 999.016 × 0.0624279606 × 0.13368055555555555 ? 8.33712
??? (lb/gal) = 0.584 × 8.33712 ? 4.8689
```

**Step 2: CTL at 30 °F**
```
?T = 30.0 ? 60.0 = ?30.0
CTL = exp( ?0.00150 × (?30.0) × (1 + 0.8 × 0.00150 × (?30.0)) )
    = exp( 0.045 × (1 ? 0.036) )
    = exp( 0.045 × 0.964 )
    = exp( 0.04338 )
    ? 1.04434
```

**Step 3: Volume Observed ? Base**
```
V_base = 1000.0 × 1.04434 ? 1044.34 gal @60 °F
```

**Step 4: Mass ? Volume**
```
V?? = 10000 / 4.8689 ? 2053.86 gal @60 °F
```

### 8.2 Crude Oil Example

**Given:**
- API gravity = 35.0 °API (typical medium crude)
- T_observed = 95.0 °F
- V_observed = 1,000,000 gallons
- Mass = 500,000 lb

**Step 1: Density at 60 °F**
```
SG?? = 141.5 / (35.0 + 131.5) = 141.5 / 166.5 ? 0.8498
??? (lb/gal) = 0.8498 × 8.33712 ? 7.0849
```

**Step 2: Compute ??? for crude**
```
??? (kg/m³) = LbGalToKgM3(7.0849)
             = (7.0849 / 0.13368055555555555) / 0.0624279606
             ? 849.0 kg/m³   (approximate)

??? = 341.0957 / (849.0)²
     = 341.0957 / 720801
     ? 0.000473 1/°F
```

**Step 3: CTL at 95 °F**
```
?T = 95.0 ? 60.0 = 35.0
CTL = exp( ?0.000473 × 35.0 × (1 + 0.8 × 0.000473 × 35.0) )
    = exp( ?0.016555 × (1 + 0.013244) )
    = exp( ?0.016555 × 1.013244 )
    = exp( ?0.016774 )
    ? 0.98337
```

**Step 4: Volume Observed ? Base**
```
V_base = 1,000,000 × 0.98337 ? 983,370 gal @60 °F
```

**Step 5: Barrels**
```
bbl_obs  = 1,000,000 / 42 ? 23,809.52 bbl
bbl_base = 23,809.52 × 0.98337 ? 23,413.57 bbl
```

**Step 6: Mass ? Volume**
```
V?? = 500,000 / 7.0849 ? 70,571 gal @60 °F
bbl?? = 70,571 / 42 ? 1,680.26 bbl
```

**Step 7: Density Base ? Observed**
```
?_obs = 7.0849 / 0.98337 ? 7.2046 lb/gal
```

**Step 8: Density Observed ? Base (iterative)**
```
Start: ???_est = 7.2046
Iterate 10×:
  Compute ??? from ???_est ? compute CTL ? ???_est = 7.2046 × CTL
  Converges back to ? 7.0849 lb/gal
```

**Step 9: Barrels per Metric Ton**
```
? (kg/m³) ? 849.0
bbl/MT = 1000.0 / (849.0 × 0.158987294928) ? 7.41
```

---

## 9. Implementation Notes

### General Architecture

- Both projects are standalone .NET 10 console applications with **no external NuGet dependencies**.
- All calculations use `System.Math` (`Exp`, `Round`) and standard `double` arithmetic.
- The correction engines are **stateless per-call** — all state is in the constructor parameters (base temp, rounding, ??? config). They are safe to reuse across calls.

### Unit System

All functions use the following consistent unit system:

| Quantity | Unit |
|---|---|
| Temperature | °F (Fahrenheit) |
| Volume | US gallons (gal); barrels (bbl) = 42 gal (crude only) |
| Density | lb/gal (primary); kg/m³ (intermediate); lb/ft³ (intermediate) |
| Mass | pounds (lb) |
| Specific Gravity | dimensionless (relative to water at 60 °F) |
| API Gravity | °API |
| Thermal expansion coeff | 1/°F |

### Rounding

- CTL rounding is applied after the `exp()` computation.
- Default rounding is **5 decimal places**.
- Rounding uses .NET `Math.Round()` which defaults to **MidpointRounding.ToEven** (banker's rounding).
- In the crude `DensityObservedToBase`, rounding is applied **only to the final result**, not during iterations.

### Extensibility Points

| Feature | Butane | Crude |
|---|---|---|
| ??? source | Pluggable via `Alpha60Model` delegate | Hardcoded Group 1 polynomial (K? = 341.0957) |
| Base temperature | Constructor parameter | Constructor parameter |
| Barrel conversions | Not included | Included (GallonsToBarrels, BarrelsToGallons, BarrelsObservedToBase) |
| Density ? API roundtrip | Not included | Included (Rho60LbGalToApi) |
| bbl/MT trading unit | Not included | Included (LbGalToBarrelsPerMetricTon) |

### Relationship Diagram: Volume Correction

```
                    ????????????????????
                    ?  Input: T_obs,   ?
                    ?  ??? (or ???)   ?
                    ????????????????????
                             ?
                    ????????????????????
                    ? Resolve ???      ?
                    ? (fixed, model,   ?
                    ?  or polynomial)  ?
                    ????????????????????
                             ?
                    ????????????????????
                    ? ?T = T_obs ? 60  ?
                    ????????????????????
                             ?
                    ????????????????????????????????????????
                    ? CTL = exp(???? × ?T × (1+0.8????T))?
                    ????????????????????????????????????????
                             ?
              ???????????????????????????????
              ?              ?              ?
        V_base =       ?_obs =       ??? =
        V_obs × CTL    ??? / CTL    ?_obs × CTL
                                    (iterative for crude)
```

### Conversion Chain Summary

```
API ??? SG?? ??? ??? (lb/gal) ??? ??? (kg/m³) ??? ??? ??? CTL
 ?                     ?                                        ?
 ?                     ???? mass ? volume                       ???? V_base
 ?                     ?                                        ???? ?_obs
 ?????????????????????????? bbl/MT (crude)                      ???? ??? (from obs)
```

### Class Summary (for re-implementation)

| Class / Module | Project | Static? | Description |
|---|---|---|---|
| `DensityUtils` | Butane | Yes | Unit conversions: kg/m³?lb/gal, API?SG, SG???? |
| `Alpha60Model` | Butane | No | Wrapper for pluggable ??? function |
| `ButaneCorrectionEngine` | Butane | No | CTL, volume/density/mass conversions for butane |
| `CrudeDensityUtils` | Crude | Yes | Same as DensityUtils + Rho?API + bbl/MT |
| `CrudeAlpha60` | Crude | Yes | API MPMS 11.1 Group 1 ??? polynomial |
| `CrudeCorrectionEngine` | Crude | No | CTL, volume/density/mass/barrel conversions for crude |

### Error Handling

| Condition | Behavior |
|---|---|
| Neither ??? nor ??? model supplied (butane) | `InvalidOperationException` |
| Model mode but ??? not provided (butane) | `InvalidOperationException` |
| ??? ? 0 for crude ??? computation | `ArgumentOutOfRangeException` |

---

*Generated from the ButaneMeasurement and CrudeMeasurement projects in this workspace.*
