# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

ArcGIS Pro add-in for cadastral property valuation in Costa Rica's Hacienda system. It allows field technicians, post-campo reviewers, and valuators to collect, edit, and statistically analyze land value samples (*muestras*) organized by homogeneous zones (*Zonas Homogéneas*).

This project is a migration from a legacy ArcGIS Desktop 10.x add-in (ArcObjects + WinForms + .NET 4.8). The legacy source is at `C:\Users\mherrera\code\ont\`. The migration reference map is at `C:\Users\mherrera\code\ont\migracion_arcgis_pro.txt`.

All identifiers, variable names, and UI strings are in Spanish.

## User Roles & Workflow

Three roles operate on three separate feature classes:

```
Técnico en campo       Post-campo (r_poscampo)      Valuador (r_valuador)
      │                          │                              │
      │  Captura geográfica       │  Revisa y corrige datos      │  Calcula valor final
      │  (fuera del addin)        │  en MuestrasCampo            │  en MuestrasFinal
      ▼                          ▼                              ▼
 MuestrasCampo ────────────► MuestrasCampo ──────────────► MuestrasFinal
```

Role is resolved when the user saves the Configuración tab (not at startup, to avoid blocking add-in load if SDE is slow) by looking up the Windows username in the `UsuariosApp` table (`Nombre`, `Rol` columns) and caching it in `SesionApp`. An unregistered user — or an unreachable `UsuariosApp` — gets **no role**: they can query `MuestrasFinal` but every write is blocked with `UnauthorizedAccessException` (matches the legacy authorization behavior).

## The 5 Functional Flows

1. **Configuración inicial** — User selects which map layers correspond to each role (MuestrasCampo, PosCampo, Final, Distritos, ZonasHomogeneas, Predios ×3) and enters their username. Role is resolved from the GDB.

2. **Edición de muestras** — Loads samples from the Feature Class filtered by Provincia / Cantón / Distrito / Zona. Allows editing 65+ attributes per sample and saving back to the geodatabase.

3. **Selección interactiva** — User selects features on the map; the add-in reacts via `MapSelectionChangedEvent` and loads the selected samples automatically.

4. **Cálculo de factores y valoración** — Computes ~12 adjustment factors per sample (área, frente, regularidad, pendiente, nivel, tipo de vía, ubicación, capacidad uso suelo, hidrología, servicios 1 y 2), then calculates statistics: promedio, desviación estándar, límite inferior, límite superior.

5. **Reportes** — Generates reports from 19 RDLC templates via `Microsoft.Reporting.NETCore`.

## Build Commands

```bash
dotnet build ONT_Hacienda_Pro.sln
dotnet build ONT_Hacienda_Pro.sln -c Release
dotnet clean ONT_Hacienda_Pro.sln
```

The project targets `net8.0-windows` with WPF. Output goes to `bin/Debug/net8.0-windows/`.

To debug: open the solution in Visual Studio 2022 and press F5. This launches ArcGIS Pro (must be installed at `C:\Program Files\ArcGIS\Pro\bin\`) with the add-in loaded. Activate the add-in by clicking "Abrir Hacienda" in the ribbon.

## Architecture

ArcGIS Pro add-in (SDK 3.x) with MVVM. The legacy architecture was a monolithic 3-layer stack (`BtnPrincipal → PostProceso.cs → Proveedor.cs → Conexion.cs` — a 271KB god class). The migration split this into the layers below.

### Entry Point
- **Module1.cs**: ArcGIS Pro Module. `Initialize()` restores user configuration via `ConfigPersistencia.Cargar()`.
- **BtnPrincipal1.cs**: Ribbon button; `OnClick()` opens the main DockPane.
- **Config.daml**: Add-in manifest — defines the ribbon button, DockPane, and add-in identity.

### Data Access (`AccesoDatos/`)
All GDB operations are async and must run inside `QueuedTask.Run()` — this is an ArcGIS Pro SDK hard constraint; GDB access on the UI thread will throw.

- **AppDbContext.cs**: Static gateway to the SDE geodatabase. Resolves the connection from the active map's layers. All data access begins with `AppDbContext.ObtenerConexionAsync()`. Also resolves schema-prefixed feature class names (e.g., `ONT.ONT_Muestras`) and stores them in `SesionApp`.
- Repositories use ArcGIS Pro's `Geodatabase` API directly — no ORM. Each repository accepts a `Geodatabase` instance:
  - `RepositorioMuestras` — samples (Campo, PostCampo, Final)
  - `RepositorioConstrucciones` — building structures linked to samples
  - `RepositorioLotesYPredios` — land parcels, lot types, usage zones
  - `RepositorioCatalogos` — domain enumerations and geographic hierarchies

### Services (`Servicios/`)
- **ServicioCalculos.cs**: Pure static class with the `Calcular*()` adjustment factor methods. No I/O or state — reused from legacy with no changes needed (pure math, no ESRI dependencies).
- **ServicioMuestras.cs**: Orchestration layer. Combines `RepositorioMuestras` and `RepositorioConstrucciones` into composite `Muestra_Construccion` objects. Main public method: `ConsultarMuestrasAsync(codigoDistrito, codigoZona)`.

### ViewModels (`UI/ViewModels/`)
Use MVVM Community Toolkit: inherit `ObservableObject`, use `[ObservableProperty]` for bindable fields, and `[RelayCommand]` for async commands (auto-generates `*Command` property for XAML binding).

- **DockPaneHaciendaViewModel.cs**: Root ViewModel; aggregates the 5 child ViewModels and manages DockPane lifecycle.
- **ConfiguracionViewModel**: Layer selection and JSON persistence. Resolves available map layers and assigns them to roles.
- **MuestraViewModel**: Main sample editor (Flows 2 + 3). Filters by geographic hierarchy, edits samples and associated buildings, loads domain values from GDB.
- **LoteTipoViewModel**: Lot type distribution — computes area/front ranges and iteration counts (Flow 4).
- **ValorZonalViewModel**: Zonal value calculation with adjustment factors (Flow 4).
- **ReportesViewModel**: Report generation (Flow 5) — partially implemented, see Pending Work.

### UI (`UI/Dockpanes/`)
- **DockPaneHacienda.xaml**: Main WPF UserControl. Tab-based layout with 5 tabs, each `TabItem.DataContext` bound to its corresponding ViewModel.

### Models (`Objetos/`)
Pure data classes reused without changes from the legacy project:

- **`Muestra`** — Core entity (~65 properties): geographic codes (`CodigoProvincia`, `CodigoCanton`, `CodigoDistrito`, `CodZonah`, `NumeroMuestra`), land measurements (`Area`, `Frente`, `Regularidad`, `Nivel`, `Pendiente`), services flags (`Servicios1/2`, `Acera`, `CordonCano`, `Electricidad`, etc.), construction summary (`AreaConstruccion`, `EdadConstruccion`, `EstadoConstruccion`, `ValorConstruccion`), offer data (`ValorPedido`, `ValorPedidoDolares`, `TipoCambio`, `ValorNegociado`, `ValorTotalTerreno`, `ValorUnitarioTerreno`), metadata (`Fecha`, `Responsable`, `Observaciones`, `Imagen1/2/3`).
- **`Muestra_Construccion`** — Superset of `Muestra` with full construction fields (70+ properties total).
- **`Construccion`** — Building linked to a sample: `CodigoZona`, `NumeroMuestra`, `TipoConstruccion`, `AreaConstruccion`, `Edad`, `EstadoConstruccion`, `VidaUtil`, `DeprecEdad`, `DeprecEstado`, `FactorFinal`, `ValorConstruccion`, `ValorTipologia`.
- **`LotesTipoTotal`** — Lot type valuation master (~50 properties): zone identification, lot characteristics, `Valor`, `Promedio`, `DesviacionEstandar`, `LimiteInferior`, `LimiteSuperior`, `CantidadMuestras`.
- **`MuestrasLoteTipo`** — Sample valuation detail: `ValorInvestigacionLote`, `FactorAjusteTotal`, `ValorAjustado`, and all individual factor fields (`FactorPorArea`, `FactorFrente`, `FactorRegularidad`, `FactorPendiente`, `FactorNivel`, `FactorTipoVia`, `FactorServicios1/2`, `FactorUbicacion`, `FactorClaseSuelo`, `FactorHidrologia`).
- **`AreasLoteTipo`** / **`FrenteLoteTipo`** — Distribution objects with `Areas[]`/`Frentes[]`, `Rangos[]`, `Frecuencia[]`, `NumeroIteracion`.
- **`ObservacionesObj`** — `Id_observacion`, `Observacion`, `Tipo` (S=Singular, P=Plural).
- **`TipoConstruccion`** — `EdadUtil`, `Valor`.

### Utilities (`Utilidades/`)
- **SesionApp.cs**: Static session store. Holds current user, role (`r_poscampo` / `r_valuador`), layer names (as shown in Contents panel), and resolved feature class names. Set once by `ConfiguracionViewModel`; read by all other ViewModels.
- **ConfigPersistencia.cs**: JSON persistence to `%APPDATA%\ONT_Hacienda_Pro\config.json`.
- **Estadisticas.cs**: Statistical helpers (promedio, desviación estándar, coeficiente variación, range filtering).

## Key Design Patterns

**Cross-ViewModel State** — `SesionApp` is a static class used to share layer names, feature class names, and user identity across ViewModels without constructor injection.

**Async Commands** — All ViewModel commands follow this pattern:
```csharp
[RelayCommand]
private async Task MiComandoAsync()
{
    EstaOcupado = true;
    MensajeEstado = "";
    try { /* QueuedTask.Run(...) calls here */ }
    catch (Exception ex) { MensajeEstado = $"Error: {ex.Message}"; }
    finally { EstaOcupado = false; }
}
```
`EstaOcupado` disables buttons during work; `MensajeEstado` surfaces errors in the UI.

**Repository Construction** — Repositories are instantiated by ViewModels with a live `Geodatabase`. `ServicioMuestras` accepts repositories via constructor for testability:
```csharp
new ServicioMuestras(repoMuestras, repoConstrucciones)
```

## Geodatabase Data Model

### Feature Classes (map layers)
| Feature Class | Role | Key Fields |
|---|---|---|
| MuestrasCampo | Field survey input | `CODIGO_PROVINCIA/CANTON/DISTRITO`, `cod_ZonaH`, `NU_MUESTRA`, `AREA_Terreno`, `FRENTE` + 60 more |
| MuestrasPosCampo | Post-field review | Same schema as Campo |
| MuestrasFinal | Primary edit target | All 65+ Muestra properties |
| Distritos | Geographic boundaries | `CODIGO_PROVINCIA`, `CODIGO_CANTON`, `CODIGO_DISTRITO` |
| ZonasHomogeneas | Market zone polygons | `cod_ZonaH`, `Color` |
| Predios / Predios2 / Predios3 | Cadastral properties | Spatial + cadastral codes |

### Tables (no geometry)
| Table | Purpose | Key Fields |
|---|---|---|
| UsuariosApp | Auth & roles | `Nombre`, `Rol` (r_poscampo / r_valuador) |
| Construcciones | Buildings per sample | `CodigoZona`, `NumeroMuestra`, `TipoConstruccion`, `AreaConstruccion`, `Edad`, `EstadoConstruccion`, `ValorConstruccion` |
| TipologiasConstructivas | Construction type catalog | Code, `EdadUtil`, `Valor` |
| DepreciacionEstado | Depreciation curves | `EstadoConstruccion`, depreciation factor |
| LOTESTIPO_TOTAL | Lot type valuation master | `CodZonaHomogenea`, `Valor`, `Promedio`, `DesviacionEstandar`, lot characteristics |
| MUESTRAS_LOTE_TIPO | Per-sample valuation detail | `CONCATENADO`, `NU_MUESTRA`, `FactorAjusteTotal`, `ValorAjustado`, all 12 factor fields |
| AreasLoteTipo | Area histogram data | Ranges, frequencies for area analysis |
| FrentesLoteTipo | Front histogram data | Ranges, frequencies for front analysis |
| TIPO_USO_OFICINA | Office use by zone | `CodZonaHomogenea`, `Comercio`, `Residencia`, `Industria` |
| Observaciones | Predefined note library | `id_observacion`, `observacion`, `tipo` (S/P) |

### Coded Value Domains (loaded via `geodatabase.GetDomains()`)
The following domain names are used — each maps to a combo box in the UI:
`TipoMuestra`, `EstadoConstruccion`, `Categorizacion`, `TipoUsoZona`, `TipoZona`, `Toponimia`, `UbicacionLote`, `UsoTierra`, `CondicionMuestra`, `UsoInmueble`, `TipoVia`, `Naturaleza`

## Adjustment Factor Methods (`ServicioCalculos.cs`)

All methods are pure static math — no I/O or GDB access. Migrated from legacy `Conexion.Calcular*()`:

```
CalcularFactorAreaUrbano(areaLoteTipo, areaLoteValorar) → double
CalcularFactorAreaUrbanoAjustado(areaLoteTipo, areaLoteValorar) → double
CalcularFactorAreaRural(areaLoteTipo, areaLoteValorar) → double
CalcularExponencial(area) → double
CalcularExponencialRegularidad(area) → double
CalcularFactorFrenteUrbano(frenteLoteTipo, frenteLoteValorar) → double
CalcularFactorFrenteRural(frenteLoteTipo, frenteLoteValorar) → double
CalcularRegularidad(areaLoteTipo, areaLoteValorar, regularidadLoteTipo, regularidadLoteValorar) → double
CalcularPendiente(pendienteLoteTipo, pendienteLoteValorar) → double
CalcularPendienteUrbano(pendienteLoteTipo, pendienteLoteValorar) → double
CalcularNivel(nivelLoteValorar, nivelLoteTipo) → double
CalcularFactorTipoVia(viaLoteTipo, viaLoteValorar) → double
CalcularFactorUbicacion(ubicacionLoteTipo, ubicacionLoteValorar, areaLoteTipo, areaLoteValorar, tipo) → double
CalcularFactorCapacidadUsoSuelo(sueloFincaValorar, sueloFincaTipo) → double
CalcularFactorHidrologia(hidrologiaLoteValorar, hidrologiaLoteTipo) → double
CalcularFactorServicios1Urbano(servicios1LoteValorar, servicios1LoteTipo) → double
CalcularFactorServicios2(servicios2LoteValorar, servicios2LoteTipo) → double
```

Statistics (in `Estadisticas.cs`):
```
CalcularPromedio(double[] arregloValorAjustado) → double
CalcularDesviacionEstandar(double[] arregloValorAjustado) → double
ObtenerLimiteInferior(double[] arregloValorAjustado) → double
ObtenerLimiteSuperior(double[] arregloValorAjustado) → double
```

## RDLC Reports (Legacy — 19 files)

The legacy project has 19 `.rdlc` templates in `C:\Users\mherrera\code\ont\Reports\`. All can be reused with `Microsoft.Reporting.NETCore`. Each report uses `DataSet1` (Muestra or list) and `DataSetSubreporte` (construction list), plus image parameters `Imagen1/2/3`.

| Report file | Content |
|---|---|
| Report1.rdlc | Formulario individual de muestra (main + construction subreport) |
| Report2–Report5.rdlc | Cálculo lote tipo por áreas (iterations 1 & 2) |
| Report6.rdlc / Report6U.rdlc | Cálculo valor zonal rural / urbano |
| Report7.rdlc / Report7U.rdlc | Variants |
| Report8.rdlc / Report8U.rdlc | Variants |
| Report10.rdlc, Report11.rdlc, Report11M.rdlc | Additional report variants |
| Report12.rdlc, Report13.rdlc, Report15.rdlc | Additional reports |
| ReportAreaFrenteLT.rdlc | Cálculo lote tipo por frentes |

Legacy wrapper forms: `Reporte.cs`, `ReporteMuestras.cs`, `ReporteMuestraFormulario.cs`, `ReporteCalculoLoteTipoFrentes.cs`, `ReporteCalculoLoteTipoAreas.cs`, `ReporteCalculoValorZonal.cs`, `ReporteCalculoValorZonalU.cs`, `ReporteMapaValores.cs`.

## ArcObjects → ArcGIS Pro SDK Quick Reference

| ArcObjects | ArcGIS Pro SDK |
|---|---|
| `IApplication` / `IMxDocument` | `MapView.Active` |
| `IMap.get_Layers(UID, true)` | `map.GetLayersAsFlattenedList()` |
| `IFeatureClass` | `Table` (via `featureLayer.GetTable()`) |
| `IDataset → IFeatureWorkspace` | `Datastore` (via `table.GetDatastore()`) |
| `featureClass.Search(filter, recycling)` | `table.Search(filter, recycling)` (**inside QueuedTask**) |
| `IFeatureCursor + cursor.NextFeature()` | `RowCursor + cursor.MoveNext() / cursor.Current` |
| `row.get_Value(fields.FindField("X"))` | `row["X"]` |
| `IFeatureSelection + selectionSet.Search()` | `featureLayer.GetSelection() → SelectionSet → Search()` |
| `IEditor + StartOperation/StopOperation` | `EditOperation` + `await editOperation.ExecuteAsync()` |
| `featureClass.Update(filter) + cursor.UpdateFeature()` | `editOperation.Modify(feature, field, val)` |
| `IWorkspaceDomains.get_DomainByName(n)` | `geodatabase.GetDomains().FirstOrDefault(d => d.GetName() == n)` |
| `ICodedValueDomain.get_Value(i) / get_Name(i)` | `(domain as CodedValueDomain).GetCodedValuePairs()` |
| `IActiveViewEvents_SelectionChangedEventHandler` | `MapSelectionChangedEvent.Subscribe(OnSelectionChanged)` |
| `ESRI.ArcGIS.Desktop.AddIns.Button` | `ArcGIS.Desktop.Framework.Contracts.Button` |

## Pending Work

Items flagged `⬜ PENDIENTE` in `MIGRACION.md`:

- **ReportesViewModel**: 19 RDLC templates exist in the legacy project and can be reused with `Microsoft.Reporting.NETCore`. The `ReportViewer` wiring, DataSource binding, and ViewModel commands are not yet implemented. Legacy wrapper forms (listed above) show how parameters and DataSources were configured.
- **Observaciones**: Dialog form (`Observaciones.cs` in legacy) loads records from the `Observaciones` table filtered by `tipo` (S/P), lets user check items, and returns concatenated text. Not yet wired in the new UI.
- **Descarga de Fotos**: `DescargarFotos(pCodProvincia, pCodCanton, pCodigoDistrito, pCodigoZona)` — photo download not yet implemented.
- **DepreciacionEstado**: `ObtenerValorDepreciacionEstado(pCodEstadoConstruccion)` reads the `DepreciacionEstado` table — not yet migrated to a repository method.
- **ObtenerAreasPredios / ObtenerFrentesPredios**: Three variants each (Predios, Predios2, Predios3) for querying cadastral property areas/fronts — `RepositorioLotesYPredios` needs all three.
- **ActualizarMuestraFinalValorZonal**: Partial update for zonal values only (separate from full `ActualizarMuestraFinal`) — not yet in `RepositorioMuestras`.
