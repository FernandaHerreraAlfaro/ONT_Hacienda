# Sesión de pruebas tab-por-tab

Última actualización: **2026-06-18**.

## Dónde retomar

**Probar los cambios aplicados en esta sesión y luego retomar Tab 5 — Pruebas D (Valor Zonal) y E (Mapa de Valores).**

Para reanudar:
1. F5 desde Visual Studio
2. Verificar primero los 11 cambios aplicados (tabla abajo)
3. Una vez OK, terminar Pruebas D y E del Tab Reportes (ahora con Excel)

## Cambios aplicados en sesión 2026-06-17

Feedback del cliente + correcciones técnicas:

| # | Tab | Cambio | Estado |
|---|---|---|---|
| 1 | Configuración | Auto-selecciona capa llamada "Distritos" si existe | ✅ |
| 2 | Muestras | Quitado botón "Generar Reporte de Muestra Actual" del subtab Datos Calculados en Oficina | ✅ |
| 3 | Lote Tipo | "Calcular Lote Tipo" (Áreas/Frentes) auto-procesa todas las zonas del distrito si no hay datos cargados ni zonas agregadas manualmente | ✅ |
| 4 | Valor Zonal | Lote a Valorar soporta múltiples Zonas Homogéneas: "Consultar" → "Agregar"; grid binds a `LotesAgregados`; context menu Quitar | ✅ |
| 5 | Valor Zonal | Lote Tipo grid solo se llena tras "Cargar Muestras" (Consultar ya no carga muestras existentes) | ✅ |
| 6 | Valor Zonal | Resultados y Estadísticas con `Visibility="{Binding MostrarResultados}"` — solo visibles tras Calcular | ✅ |
| 7 | Valor Zonal | Observaciones convertido a multilínea (Height=90, AcceptsReturn, Wrap); Guardar en fila separada | ✅ |
| 8 | Lote Tipo | Agregados campos faltantes vs legacy: Área Máx/Mín/Rango/Intervalo (panel Áreas) y Frente Máx/Mín/Rango/Intervalo (panel Frentes). Label "Rango a Aplicar" → "Cantidad clases 6-10:" | ✅ |
| 9 | Reportes | Reportes 3, 4, 6, 7 cambiados de PDF a Excel (`EXCELOPENXML`). Reports #1 Muestras Individuales y #5 Formulario blanco siguen en PDF | ✅ |
| 10 | Reportes | Nombres de archivos Excel matchean legacy: `AE-{prov}{cant}-{dist}-{zonaH}.xlsx`, `DF-...xlsx`, `{prov}{cant}_Matriz_PVTZH_{año}.xlsx`, `Depuración_Muestra.xlsx` | ✅ |
| 11 | Reportes | Refactor `ValidarFiltrosMinimos` y todos los `throw new InvalidOperationException` → set MensajeEstado + return (evita first-chance breaks en VS) | ✅ |

### Tabla resumen de los 4 reportes Excel y sus nombres

| Reporte | RDLC | Nombre archivo |
|---|---|---|
| Cálculo Valor Zonal Rural/Urbano | Report6 / Report6U | `Depuración_Muestra.xlsx` (literal) |
| Mapa de Valores | Report10 | `{prov}{cant}_Matriz_PVTZH_{DateTime.Now.Year}.xlsx` |
| Lote Tipo - Áreas | Report12 | `AE-{prov}{cant}-{dist}-{zonaH sin /}.xlsx` |
| Lote Tipo - Frentes | Report13 | `DF-{prov}{cant}-{dist}-{zonaH sin /}.xlsx` |

Ejemplos legacy compartidos: `AE-613-01-R03U03.xlsx`, `DF-613-01-R03U03.xlsx`, `613_Matriz_PVTZH_2026.xlsx`, `Depuración_Muestra.xls`.

## Archivos modificados en esta sesión

- `UI/ViewModels/ConfiguracionViewModel.cs` — auto-select Distritos
- `UI/ViewModels/MuestraViewModel.cs` — borrado GenerarReporteMuestraActualAsync + usings huérfanos
- `UI/ViewModels/LoteTipoViewModel.cs` — helper AsegurarDatosCargadosAsync; nombres Excel
- `UI/ViewModels/ValorZonalViewModel.cs` — refactor estructural a LotesAgregados, comandos Agregar/Quitar, MostrarResultados, FilaMuestraValor gana LoteTipoConcatenado/CodTipoZona
- `UI/ViewModels/ReportesViewModel.cs` — Excel callers, refactor throws, nombres archivos
- `UI/Dockpanes/DockPaneHacienda.xaml` — todos los cambios de UI (botón removido, Agregar+Quitar, Observaciones grande, BooleanToVisibilityConverter, campos faltantes Lote Tipo)
- `Reportes/ServicioReportes.cs` — render `EXCELOPENXML` para 4 reportes; helper `AbrirExcel`

## Estado por tab

| Tab | Estado | Notas |
|---|---|---|
| 1. Configuración | ✅ Probado + feedback aplicado | Falta verificar auto-select Distritos en sesión nueva |
| 2. Muestras | ✅ Probado + feedback aplicado | Falta verificar que ya no aparezca el botón |
| 3. Cálculo de Lote Tipo | ✅ Probado + feedback aplicado | Faltan dos verificaciones: (a) auto-carga todas zonas del distrito; (b) campos Máx/Mín/Rango/Intervalo se muestran |
| 4. Cálculo de Valor Zonal | ✅ Probado + feedback aplicado | Falta probar flow nuevo: Agregar varias zonas → Cargar Muestras → Calcular → Guardar |
| 5. Reportes | ⏸ A medias | Pruebas A, B, C ✅. Falta D (Valor Zonal Excel) y E (Mapa de Valores Excel). Ahora ambos abren en Excel |
| ~~Descargar fotos~~ | 🗑 Eliminado | A pedido del usuario |

## Hallazgos numerados (H1–H47)

### Resueltos durante la sesión 2026-06-11

| # | Tab | Descripción | Resolución |
|---|---|---|---|
| H9 | 1 | Race condition: CargarCapas corre antes de mapa listo | Subscripción a `ActiveMapViewChangedEvent` + botón "Recargar capas del mapa" |
| H10 | 1 | Misma race condition en 5 VMs | Mismo patrón aplicado a Muestra/LoteTipo/ValorZonal/Reportes/DescargaFotos VMs |
| H19 | 2 | `catch { }` vacío en ServicioReportes ocultaba errores | Mejorado para devolver `ultimoError` |
| H20 | 2 | `AppDomain.BaseDirectory` apuntaba a Pro, no al addin → todos los reportes fallaban | Usar `typeof(ServicioReportes).Assembly.Location` |
| H21 | 2 | ComboBox Hidrología guardaba el objeto ComboBoxItem | Agregar `SelectedValuePath="Content"` |
| H22 | 2 | Faltaban 13 RDLCs en el proyecto | Copiados desde legacy + registrados como Content |
| H23 | 3 | Reportes Lote Tipo eran stubs | Implementados con Report12.rdlc + Report13.rdlc |
| H32 | 3 | Concatenado mal construido para query de Predios | Formato `"{prov}{cant}-{dist}-{zonaH}"` |
| H33 | 3 | CodTipoZona no se mapeaba (Rural=2/Urbano=1) | Mapeo agregado |
| H34 | 3 | Concatenado mal armado para LOTESTIPO_TOTAL | Formato `"{prov}{cant}{dist}{zonaH}"` |
| H35 | 3 | INSERT incompleto en LOTESTIPO_TOTAL — perdía Frente y estadísticas | INSERT ampliado a 16 campos |
| H36 | 4 | Concatenado mal armado en ValorZonal CargarAsync | Mismo formato que Tab 3 al guardar |
| H41 | 4 | Grid Lote a Valorar no editable → factores en 0 | `IsReadOnly="False"` + UpdateSourceTrigger en celdas |
| — | 4 | Diálogo Observaciones no implementado | Creado `UI/Dialogs/ObservacionesDialog` + comando en VM |

### Anotados sin arreglar (para futuro)

| # | Severidad | Descripción |
|---|---|---|
| H1 | 🟡 Medio | Rol siempre hardcoded `r_valuador` — sistema de roles via `UsuariosApp` no se usa |
| H2 | 🟡 Medio | `ConfigPersistencia` con `catch { }` vacíos silencia errores |
| H4 | 🟢 Bajo | `MensajeEstado` no se limpia al recargar combos en Tab Configuración |
| H5 | 🟡 Bajo | Permite seleccionar la misma capa en dos roles (Campo == Final) |
| H6 | 🔴 Alto | `ObtenerNombreFC` retorna el nombre original si capa no existe — bug silencioso |
| H7 | 🟡 Bajo | `dotnet build` falla packaging del addin (CLAUDE.md desactualizado) |
| H8 | 🔴 Alto | ConfiguracionViewModel no hidrata las selecciones desde JSON al abrir → riesgo de sobrescribir config buena |
| H11 | 🟡 Medio | Tab 2 Consultar solo exige provincia → riesgo de cargar miles de muestras |
| H12 | 🟡 Bajo | Race condition en navegación rápida en Tab 2 (▶ rápido) |
| H13 | 🟡 Medio | Tab 2: cambios sin guardar se pierden silenciosamente al navegar |
| H14 | 🟢 Bajo | `CargarDominiosAsync` con `catch { }` |
| H15 | 🟢 Bajo | `CargarConstruccionesAsync` con `catch { }` |
| H16 | 🟡 Medio | Fallback hardcoded a `"MuestrasFinal"` |
| H17 | 🟡 Medio | Mismo H1 — rol siempre valuador, PostCampo nunca se usa |
| H18 | 🟢 Bajo | 4 VMs cargan provincias por separado — sin caché |
| H24 | 🟢 Bajo | Iteraciones radios no se marcan en Tab 3 sin selección de filas |
| H25 | 🟢 Bajo | Tab 3 cargar* en cascada usa `ObtenerConexionAsync` (no Try) |
| H26 | 🟡 Medio | Tab 3 cascada uses throwing version |
| H27 | 🟡 Medio | Fallback hardcoded a `"Predios"` cuando no hay capas configuradas |
| H28 | 🟢 Bajo | `CalcularDistribucion` genera filas con ceros (ruido en grids/reportes) |
| H29 | 🟢 Bajo | Performance: N zonas × 2 queries c/u en Tab 3 |
| H30 | 🟢 Bajo | Último parámetro hardcoded en 0 en `ObtenerAreasPrediosAsync` |
| H37 | 🟡 Medio | Tab 4 cascada también usa `ObtenerConexionAsync` (no Try) |
| H38 | 🟡 Medio | Tab 4: `CalcularDesdeFinales` descarta muestras con `ValorUnitarioTerreno <= 0` |
| H42 | 🟡 Medio | Gap UX: Tab 3 solo captura Área + Frente — el resto se llena en Tab 4 |
| H43 | 🟢 Bajo | Tab 5 Reporte 5 mal etiquetado ("Reporte Muestra" pero es formulario blanco) |
| H44 | 🟡 Medio | Tab 5 Reporte 1: 1 query por muestra → lento con muchas |
| H45 | 🟢 Bajo | Tab 5 UX inconsistente: 3 reportes guardan en %TEMP%, 2 piden destino |
| H47 | 🟡 Bajo | Tab 5 Reporte 2 usa concatenado sin zona homogénea |

## Cambios estructurales acumulados

- **Tab "Descargar fotos" eliminado**: XAML + VM + property en DockPaneVM
- **`TryObtenerConexionAsync` agregado**: nueva versión safe que devuelve null en lugar de tirar excepción
- **19 RDLCs ahora en `/Reports/`**: copiados del legacy + registrados como `<Content>` con `CopyToOutputDirectory=PreserveNewest`
- **SpatialQueryFilter para Predios**: `ObtenerAreasPrediosPorGeometriaAsync` y `ObtenerFrentesPrediosPorGeometriaAsync` usan polígono de Zonas_H en lugar de campo `CODIGO_ZONA_HOMEGENEA` (vacío en GDB del cliente)
- **Patrón Try*-no-throw para validaciones**: ValidarFiltrosMinimos devuelve bool; throws reemplazados por MensajeEstado + return (evita first-chance breaks en VS)
- **Reportes 3, 4, 6, 7 ahora son Excel**: `EXCELOPENXML` en lugar de `PDF`
- **ValorZonalViewModel refactor multi-zona**: `LoteTipo` (single) reemplazado por `LotesAgregados` (collection); flow Agregar+lista; Cargar Muestras itera; Guardar agrupa por LoteTipo origen

## Setup conocido del entorno

- **Mapa de Pro:** capas activas relevantes: ONT_MuestrasCampo2, Muestras_PosCampo, Muestras_Final, Distritos_ONT, Zonas_H, Catastro_610
- **Config guardada en:** `%APPDATA%\ONT_Hacienda_Pro\config.json`
- **Usuario:** activeD (Windows username)
- **Rol asumido:** `r_valuador` (hardcoded por ahora, ver H1)
- **VS configurado:** rompe en first-chance exceptions → ahora la mayoría de validaciones no lanzan excepciones, lo que reduce los breaks. Para los que queden, presionar Continue (F5) o desmarcar en Debug → Windows → Exception Settings

## Quick reference

- **Build:** F5 desde Visual Studio (no usar `dotnet build` para deploy — falla el empaquetado del addin)
- **Concatenado para query Predios:** `{prov}{cant}-{dist}-{zonaH}` ej: `"610-01-R07/U07"`
- **Concatenado para LOTESTIPO_TOTAL:** `{prov}{cant}{dist}{zonaH}` ej: `"61001R07/U07"`
- **CodTipoZona:** Rural = `"2"`, Urbano = `"1"`
- **Legacy en:** `C:\Users\mherrera\code\ont\`
- **Nombre archivos Excel:**
  - Áreas: `AE-{prov}{cant}-{dist}-{zonaHsinSlash}.xlsx`
  - Frentes: `DF-{prov}{cant}-{dist}-{zonaHsinSlash}.xlsx`
  - Mapa Valores: `{prov}{cant}_Matriz_PVTZH_{año}.xlsx`
  - Valor Zonal: `Depuración_Muestra.xlsx` (literal)
