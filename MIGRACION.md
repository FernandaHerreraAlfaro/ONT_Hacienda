# Mapeo de Migración — ONT Hacienda Pro
**ArcGIS Desktop 10.x → ArcGIS Pro SDK (.NET 8 / MVVM)**

> Documento de referencia para rastrear el estado de cada componente migrado.
> Actualizar cuando se complete un ítem.

---

## 1. Arquitectura: Legacy vs Nuevo

| Capa | Legacy (ArcGIS Desktop) | Nuevo (ArcGIS Pro) | Estado |
|------|------------------------|-------------------|--------|
| Entrada | `BtnPrincipal.cs` (ESRI Button) | `BtnPrincipal1.cs` + `Config.daml` | ✅ |
| UI principal | `PostProceso.cs` (WinForms) | `DockPaneHacienda.xaml` + `DockPaneHaciendaViewModel.cs` | ✅ |
| Sub-UIs | Formularios independientes | Pestañas con sub-ViewModels | ✅ |
| Fachada lógica | `Proveedor.cs` | Eliminado — VMs llaman directo a repos | ✅ |
| Acceso a datos | `Conexion.cs` (una clase gigante) | Repositorios separados por entidad | ✅ |
| Cálculos | Métodos en `Conexion.cs` | `ServicioCalculos.cs` | ✅ |
| Orquestación | Métodos en `PostProceso.cs` | `ServicioMuestras.cs` | ✅ |
| Renderizado de reportes | `Microsoft.Reporting.WinForms` | `ReportViewerCore.NETCore` + `ServicioReportes.cs` | ✅ |
| Sesión/Usuario | Variables en `Conexion.cs` | `SesionApp.cs` (estático) | ✅ |
| Estadísticas | Métodos en `Conexion.cs` | `Estadisticas.cs` | ✅ |
| Configuración | Hard-coded en `Conexion.cs` | `ConfigPersistencia.cs` | ✅ |
| Modelos de datos | `Objetos/` (18 clases) | `Objetos/` (migradas) | ✅ |
| Reportes | 8 Forms + 15+ archivos .rdlc | `ReportesViewModel.cs` + `ServicioReportes.cs` | ✅ |
| Observaciones | `Observaciones.cs` (Form) | — | ⬜ PENDIENTE |
| Descarga fotos | `DescargarFotos()` en `Conexion.cs` | — | ⬜ PENDIENTE |

---

## 2. Conexion.cs → Repositorios (método a método)

### 2.1 Inicialización y Configuración

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `InicializarWorspace()` | `AppDbContext.ObtenerConexionAsync()` | `AccesoDatos/AppDbContext.cs` | ✅ |
| `EstablecerConexion()` | `AppDbContext.ObtenerConexionAsync()` | `AccesoDatos/AppDbContext.cs` | ✅ |
| `EstablecerUsuarioYRol(string)` | `SesionApp.UsuarioActual/RolActual` | `Utilidades/SesionApp.cs` | ✅ |
| `ActualizaNombresCapas(ArrayList)` | `SesionApp.Capa*` properties | `Utilidades/SesionApp.cs` | ✅ |
| `BuscarCapa(string)` | `AppDbContext.BuscarCapaEnMapa(string)` | `AccesoDatos/AppDbContext.cs` | ✅ |
| `ObtenerNombreCapas()` | `AppDbContext.ObtenerNombreCapasAsync()` | `AccesoDatos/AppDbContext.cs` | ✅ |
| `EsUsuarioValuador()` | `SesionApp.EsUsuarioValuador` | `Utilidades/SesionApp.cs` | ✅ |
| `EsUsuarioPoscampo()` | `SesionApp.EsUsuarioPoscampo` | `Utilidades/SesionApp.cs` | ✅ |

### 2.2 Obtener / Consultar Muestras

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerMuestrasCampo(...)` | `RepositorioMuestras.ObtenerMuestrasCampoAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ObtenerMuestraCampo(...)` | `RepositorioMuestras.ObtenerMuestraEspecificaAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ObtenerMuestrasFinal(...)` | `RepositorioMuestras.ObtenerMuestrasFinalAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ObtenerMuestraFinal(...)` | `RepositorioMuestras.ObtenerMuestraEspecificaAsync(..., esFinal:true)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ObtenerMuestrasSeleccionadas()` | `RepositorioMuestras.ObtenerMuestrasSeleccionadasAsync()` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ConsultarMuestras(...)` | `ServicioMuestras.ConsultarMuestrasAsync(...)` | `Servicios/ServicioMuestras.cs` | ✅ |
| `MuestraExisteEnFinal(Muestra)` | `RepositorioMuestras.MuestraExisteEnFinalAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `LlenarMuestraConDatosDeCampo()` | `MapearFilaAMuestra()` interno al repo | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `LlenarMuestraConDatosFinal()` | `MapearFilaAMuestra()` interno al repo | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ObtenerShape(Muestra)` | Geometría manejada por Pro SDK | — | ✅ |

### 2.3 Actualizar / Insertar Muestras

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ActualizarMuestraPoscampo(Muestra)` | `RepositorioMuestras.ActualizarMuestraPoscampoAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ActualizarMuestraFinal(Muestra, bool)` | `RepositorioMuestras.ProcesarActualizacionMuestraFinalAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `ActualizarMuestraFinalValorZonal(Muestra)` | `RepositorioMuestras.ActualizarMuestraFinalValorZonalAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `InsertarMuestraPoscampo(Muestra)` | `RepositorioMuestras.InsertarMuestraGenericaAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |
| `InsertarMuestraFinal(Muestra)` | `RepositorioMuestras.InsertarMuestraGenericaAsync(...)` | `AccesoDatos/RepositorioMuestras.cs` | ✅ |

### 2.4 Catálogos / Dominios

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerProvincias()` | `RepositorioCatalogos.ObtenerProvinciasAsync()` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerCantones(codProv)` | `RepositorioCatalogos.ObtenerCantonesAsync(codProv)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerDistritos(codProv, codCant)` | `RepositorioCatalogos.ObtenerDistritosAsync(codProv, codCant)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerZonasHomogeneas(...)` | `RepositorioCatalogos.ObtenerZonasHomogeneasAsync(...)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerNombreZonaHomogenea(concat)` | `RepositorioCatalogos.ObtenerNombresUbicacionAsync(...)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerColorZonaHomogenea(concat)` | `RepositorioCatalogos.ObtenerColorZonaHomogeneaAsync(...)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerValoresDominio(nombreDominio)` | `RepositorioCatalogos.ObtenerValoresDominioAsync(...)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |
| `ObtenerObservaciones(tipo)` | `RepositorioCatalogos.ObtenerObservacionesAsync(tipo)` | `AccesoDatos/RepositorioCatalogo.cs` | ✅ |

### 2.5 Construcciones

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerConstrucciones(...)` | `RepositorioConstrucciones.ObtenerConstruccionesAsync(...)` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |
| `InsertarConstrucciones(...)` | `RepositorioConstrucciones.InsertarConstruccionesAsync(...)` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |
| `EliminarConstrucciones(...)` | `RepositorioConstrucciones.EliminarConstruccionesAsync(...)` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |
| `ObtenerTiposConstrucciones()` | `RepositorioConstrucciones.ObtenerCodigosTipologiasAsync()` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |
| `ObtenerTipoConstruccion(codigo)` | `RepositorioConstrucciones.ObtenerTipoConstruccionAsync(...)` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |
| `ObtenerValorDepreciacionEstado(cod)` | `RepositorioConstrucciones.ObtenerValorDepreciacionEstadoAsync(...)` | `AccesoDatos/RepositorioConstrucciones.cs` | ✅ |

### 2.6 Predios

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerAreasPredios(...)` | `RepositorioLotesYPredios.ObtenerAreasPrediosAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ObtenerAreasPredios2/3(...)` | Mismo método, loop sobre capas | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ObtenerFrentesPredios(...)` | `RepositorioLotesYPredios.ObtenerFrentesPrediosAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ObtenerFrentesPredios2/3(...)` | Mismo método, loop sobre capas | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |

### 2.7 Lotes Tipo Total

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerLotesTipoTotal(...)` | `RepositorioLotesYPredios.ObtenerLotesTipoTotalAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ConsultarAreaLotesTipoTotal(...)` | `RepositorioLotesYPredios.ConsultarExisteEnLotesTipoTotalAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `AgregarAreaLoteTipo(...)` | `RepositorioLotesYPredios.AgregarAreaLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `AgregarFrenteLoteTipo(...)` | `RepositorioLotesYPredios.AgregarFrenteLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `EliminarAreaLoteTipo(...)` | `RepositorioLotesYPredios.EliminarAreaLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `EliminarFrenteLoteTipo(...)` | `RepositorioLotesYPredios.EliminarFrenteLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ActualizarLotesTipoTotal(...)` | `RepositorioLotesYPredios.ActualizarLotesTipoTotalAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |

### 2.8 Tipo Uso Oficina

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerTipoUsoOficina(...)` | `RepositorioLotesYPredios.ObtenerTipoUsoOficinaAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ActualizarTipoUsoOficina(...)` | `RepositorioLotesYPredios.ActualizarTipoUsoOficinaAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |

### 2.9 Muestras Lote Tipo

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `ObtenerMuestrasLoteTipo(...)` | `RepositorioLotesYPredios.ObtenerMuestrasLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `ActualizarMuestrasLoteTipo(...)` | `RepositorioLotesYPredios.ActualizarMuestrasLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `EliminarMuestrasLoteTipo(...)` | `RepositorioLotesYPredios.EliminarMuestrasLoteTipoAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |
| `EliminarMuestrasLoteTipoTotal(...)` | `RepositorioLotesYPredios.EliminarMuestrasLoteTipoTotalAsync(...)` | `AccesoDatos/RepositorioLotesYPredios.cs` | ✅ |

### 2.10 Cálculos de Factores

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `CalcularFactorAreaUrbano(...)` | `ServicioCalculos.FactorAreaUrbano(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorAreaUrbanoAjustado(...)` | `ServicioCalculos.FactorAreaUrbanoAjustado(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorAreaRural(...)` | `ServicioCalculos.FactorAreaRural(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorFrenteUrbano(...)` | `ServicioCalculos.FactorFrenteUrbano(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorFrenteRural(...)` | `ServicioCalculos.FactorFrenteRural(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularRegularidad(...)` | `ServicioCalculos.FactorRegularidad(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularPendiente(...)` | `ServicioCalculos.FactorPendiente(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularPendienteUrbano(...)` | `ServicioCalculos.FactorPendienteUrbano(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularNivel(...)` | `ServicioCalculos.FactorNivel(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorTipoVia(...)` | `ServicioCalculos.FactorTipoVia(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorUbicacion(...)` | `ServicioCalculos.FactorUbicacion(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorCapacidadUsoSuelo(...)` | `ServicioCalculos.FactorCapacidadUsoSuelo(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorHidrologia(...)` | `ServicioCalculos.FactorHidrologia(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorServicios1Urbano(...)` | `ServicioCalculos.FactorServicios1Urbano(...)` | `Servicios/ServicioCalculos.cs` | ✅ |
| `CalcularFactorServicios2(...)` | `ServicioCalculos.FactorServicios2(...)` | `Servicios/ServicioCalculos.cs` | ✅ |

### 2.11 Estadísticas

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `CalcularPromedio(double[])` | `Estadisticas.Promedio(double[])` | `Utilidades/Estadisticas.cs` | ✅ |
| `CalcularDesviacionEstandar(double[])` | `Estadisticas.DesviacionEstandar(double[])` | `Utilidades/Estadisticas.cs` | ✅ |
| `ObtenerLimiteInferior(double[])` | `Estadisticas.FiltrarRango(...)` | `Utilidades/Estadisticas.cs` | ✅ |
| `ObtenerLimiteSuperior(double[])` | `ServicioCalculos.LimiteSuperior()` | `Servicios/ServicioCalculos.cs` | ✅ |
| Coeficiente de variación (inline) | `Estadisticas.CoeficienteVariacion(double[])` | `Utilidades/Estadisticas.cs` | ✅ |
| Rangos / frecuencias (inline) | `Estadisticas.CargarRangos()` / `CalcularFrecuencia()` | `Utilidades/Estadisticas.cs` | ✅ |

### 2.12 Misceláneos

| Método Legacy | Equivalente Nuevo | Archivo | Estado |
|---|---|---|---|
| `DescargarFotos(4 params)` | — | — | ⬜ PENDIENTE |

---

## 3. Proveedor.cs

> Era un proxy 1:1 hacia `Conexion.cs`. No necesita migración propia.

**Estado:** ✅ Eliminado / reemplazado por los repositorios.

---

## 4. ViewModels — PostProceso.cs → MVVM

| Funcionalidad | ViewModel Nuevo | Estado |
|---|---|---|
| Configuración inicial de capas | `ConfiguracionViewModel` | ✅ |
| Selección/edición de muestras | `MuestraViewModel` | ✅ |
| Navegación entre muestras (◀ ▶) | `MuestraViewModel` | ✅ |
| Búsqueda por zona+número | `MuestraViewModel` | ✅ |
| Selección de muestras desde el mapa | `MuestraViewModel` | ✅ |
| Construcciones de la muestra actual | `MuestraViewModel` | ✅ |
| Guardar muestra editada | `MuestraViewModel` | ✅ |
| Generar reporte de muestra actual (btnGenerarReporte) | `MuestraViewModel` | ✅ |
| Distribución de áreas con selección de filas | `LoteTipoViewModel` | ✅ |
| Distribución de frentes con selección de filas | `LoteTipoViewModel` | ✅ |
| Iteraciones por rango seleccionado (Iter #1/#2) | `LoteTipoViewModel` | ✅ |
| Tipo zona Rural/Urbano para cargar datos | `LoteTipoViewModel` | ✅ |
| Generar Frentes desde datos de zona | `LoteTipoViewModel` | ✅ |
| Guardar Lote Tipo | `LoteTipoViewModel` | ✅ |
| Cálculo de factores de ajuste | `ValorZonalViewModel` | ✅ |
| Cálculo del valor zonal | `ValorZonalViewModel` | ✅ |
| Guardar MuestrasLoteTipo + LotesTipoTotal | `ValorZonalViewModel` | ✅ |
| Reportes individuales (PDF por muestra) | `ReportesViewModel` | ✅ |
| Reporte general muestras (Excel) | `ReportesViewModel` | ✅ |
| Reporte valor zonal rural/urbano (PDF) | `ReportesViewModel` | ✅ |
| Reporte mapa de valores (PDF) | `ReportesViewModel` | ✅ |
| Formulario muestra en blanco (PDF) | `ReportesViewModel` | ✅ |
| Descarga de fotografías | `DescargaFotosViewModel` | ⬜ UI lista / lógica pendiente |
| Selector de observaciones predefinidas | — | ⬜ PENDIENTE |

---

## 5. Modelos de Datos (Objetos/)

| Clase Legacy | Clase Nueva | Estado |
|---|---|---|
| `Muestra.cs` | `Objetos/Muestra.cs` | ✅ |
| `Construccion.cs` | `Objetos/Construccion.cs` | ✅ |
| `Muestra_Construccion.cs` | `Objetos/Muestra_Construccion.cs` | ✅ |
| `LotesTipoTotal.cs` | `Objetos/LotesTipoTotal.cs` | ✅ |
| `MuestrasLoteTipo.cs` | `Objetos/MuestrasLoteTipo.cs` | ✅ |
| `AreasLoteTipo.cs` | `Objetos/AreasLoteTipo.cs` | ✅ |
| `FrentesLoteTipo.cs` | `Objetos/FrenteLoteTipo.cs` | ✅ |
| `TipoConstruccion.cs` | `Objetos/TipoConstruccion.cs` | ✅ |
| `TipoUsoOficina.cs` | `Objetos/TipoUsoOficina.cs` | ✅ |
| `PrediosCatastro.cs` | `Objetos/PrediosCatastro.cs` | ✅ |
| `ObservacionesObj.cs` | `Objetos/ObservacionesObj.cs` | ✅ |
| — (nuevo) | `Objetos/DistribucionItem.cs` | ✅ |
| — (nuevo) | `ValorZonalViewModel.cs > FilaMuestraValor` | ✅ |

---

## 6. Reportes ✅ COMPLETADOS

Paquete: `ReportViewerCore.NETCore` v15.1.33 (motor SSRS recompilado para .NET 8).
RDLC files: copiados a `Reports/` e incluidos como `Content` en el `.csproj`.
Servicio: `Reportes/ServicioReportes.cs`.

| Reporte Legacy | Método en ReportesViewModel | RDLC | Salida | Estado |
|---|---|---|---|---|
| `Reporte.cs` | `GenerarReporteMuestrasIndividualesAsync()` | `Report15.rdlc` | PDF por muestra → carpeta | ✅ |
| `ReporteMuestras.cs` | `GenerarReporteGeneralMuestrasAsync()` | `Report1.rdlc` | Excel → SaveFileDialog | ✅ |
| `ReporteCalculoValorZonal.cs` | `GenerarReporteValorZonalAsync()` (Rural) | `Report6.rdlc` | PDF → visor del sistema | ✅ |
| `ReporteCalculoValorZonalU.cs` | `GenerarReporteValorZonalAsync()` (Urbano) | `Report6U.rdlc` | PDF → visor del sistema | ✅ |
| `ReporteMapaValores.cs` | `GenerarReporteMapaValoresAsync()` | `Report10.rdlc` | PDF → visor del sistema | ✅ |
| `ReporteMuestraFormulario.cs` | `GenerarReporteMuestraAsync()` | `Report11M.rdlc` | PDF → visor del sistema | ✅ |

### Lógica migrada fielmente del legado

- **Reporte Individual**: itera todas las muestras del filtro, genera un PDF por muestra con nombre `{prov}{cant}{dist}M{num}.pdf`
- **Reporte Valor Zonal**: toma solo el primer `LotesTipoTotal`; convierte `TipoZona` "1"→"U" / else→"R"; reordena `MuestrasLoteTipo` según el orden de `Muestras`
- **Mapa de Valores**: ordena `LotesTipoTotal` por `Area` descendente; parámetro `pPCD` = "PROVINCIA X CANTÓN Y DISTRITO Z"

---

## 7. Formularios Auxiliares

### 7.1 Observaciones.cs → Dialog / Popup ⬜ PENDIENTE

| Característica | Legacy | Nuevo |
|---|---|---|
| Tipo | WinForms Form | ⬜ Dialog WPF en MuestraViewModel |
| Datos | `ObtenerObservaciones(tipo "S"/"P")` | ✅ `ObtenerObservacionesAsync(tipo)` implementado |
| UI | DataGridView + checkbox + texto | ⬜ DataGrid + ObservableCollection |
| Resultado | String concatenado | ⬜ Property en MuestraViewModel |

### 7.2 Descarga de Fotos ⬜ PENDIENTE

| Característica | Legacy | Nuevo |
|---|---|---|
| Método | `DescargarFotos(rutaServidor, ...)` | ⬜ Pendiente en `DescargaFotosViewModel.DescargarAsync()` |
| UI | Pestaña con combos + botón | ✅ Implementado |
| Nota | Estaba **comentado** en el legado también | `SesionApp.CarpetaFotos` disponible |

---

## 8. Tablas y Feature Classes

| Tabla / FC | Acceso en nuevo proyecto | Estado |
|---|---|---|
| `MuestrasCampo` (FC) | `RepositorioMuestras` via `SesionApp.FcCampo` | ✅ |
| `MuestrasPosCampo` (FC) | `RepositorioMuestras` via `SesionApp.FcPostCampo` | ✅ |
| `MuestrasFinal` (FC) | `RepositorioMuestras` via `SesionApp.FcFinal` | ✅ |
| `Distritos` (FC) | `RepositorioCatalogos` via `SesionApp.FcDistritos` | ✅ |
| `ZonasHomogeneas` (FC) | `RepositorioCatalogos` via `SesionApp.FcZonasH` | ✅ |
| `Predios` (FC ×3) | `RepositorioLotesYPredios` via `SesionApp.CapaPredios1/2/3` | ✅ |
| `UsuariosApp` | `RepositorioCatalogos.ObtenerRolUsuarioAsync()` — resuelve el rol por usuario de Windows | ✅ |
| `TipologiasConstructivas` | `RepositorioConstrucciones` | ✅ |
| `Construcciones` | `RepositorioConstrucciones` | ✅ |
| `DepreciacionEstado` | `RepositorioConstrucciones` | ✅ |
| `AreasLoteTipo` | `RepositorioLotesYPredios` | ✅ |
| `FrentesLoteTipo` | `RepositorioLotesYPredios` | ✅ |
| `LOTESTIPO_TOTAL` | `RepositorioLotesYPredios` | ✅ |
| `TIPO_USO_OFICINA` | `RepositorioLotesYPredios` | ✅ |
| `MUESTRAS_LOTE_TIPO` | `RepositorioLotesYPredios` | ✅ |
| `Observaciones` | `RepositorioCatalogos.ObtenerObservacionesAsync()` | ✅ |

---

## 9. UI — XAML (DockPaneHacienda.xaml)

| Pestaña / Sub-tab | Contenido | Fiel al original | Estado |
|---|---|---|---|
| Tab 1 — Configuración | 8 combos + carpeta fotos + Guardar | ✅ | ✅ |
| Tab 2 — Muestra | Filtros, navegación, 4 sub-tabs, fotos, construcciones | ✅ | ✅ |
| └ Datos de Campo | Prov/Cant/Dist, año, muestra, servicios, tipo zona, etc. | ✅ | ✅ |
| └ Datos de Catastro | Solo: Dirección, Propietario, N° Finca, N° Plano | ✅ corregido | ✅ |
| └ Datos Oferta | Nombre Barrio, Página Web, campos económicos 3-col, Imágenes alineadas derecha, Observaciones | ✅ corregido | ✅ |
| └ Datos Calculados en Oficina | Hidrología\|Regularidad → Responsable → [Generar Reporte de Muestra Actual] | ✅ corregido | ✅ |
| Tab 3 — Cálculo de Lote Tipo | Filtros + Radio Rural/Urbano, lista zonas (1 col), DataGrids multi-select (izq) + controles (der), Iter #1/#2, Ver Reporte, -->Generar Frentes | ✅ refactorizado | ✅ |
| Tab 4 — Cálculo de Valor Zonal | 3 DataGrids, RadioButtons Rural/Urbano, checkbox No Incluir invertido, estadísticas | ✅ corregido | ✅ |
| Tab 5 — Reportes | Filtros + 5 botones con descripción + radio Urbano/Rural | ✅ | ✅ |
| Tab 6 — Descargar fotos | Filtros + botón Descargar | ✅ | ✅ |

### Converters WPF (`UI/Converters/`)

| Archivo | Uso |
|---|---|
| `IntToBoolConverter.cs` | CheckBoxes de servicios en Tab 2 — Datos de Campo (int → bool) |
| `StringEqualsConverter.cs` | RadioButtons con binding de string: Rural/Urbano en Tabs 3 y 4; Iteración #1/#2 en Tab 3 |
| `InvertBoolConverter.cs` | Checkbox "No Incluir" en Tab 4 (invierte bool Incluir); RadioButton Urbano en Tab 3 |

---

## 10. Resumen de Estado

### ✅ Completado — migración funcional completa y visualmente fiel al original

- Todos los métodos de cálculo (18 factores + estadísticas)
- Todos los repositorios (5, cobertura 100%)
- Todos los ViewModels con lógica completa incluyendo reportes
- Todos los modelos de datos
- Infraestructura completa
- XAML de las 6 pestañas principales — fieles al original
- 4 sub-tabs de "Muestra" corregidas: Datos de Catastro, Datos Oferta, Datos Calculados en Oficina
- **Reportes RDLC completamente implementados** (6 reportes con datos reales)
- **Botón "Generar Reporte de Muestra Actual"** implementado y funcional
- 3 converters WPF (IntToBool, StringEquals, InvertBool)

### ⬜ Pendiente (2 ítems)

| Ítem | Detalle | Complejidad |
|------|---------|------------|
| **Dialog de Observaciones** | WPF equivalente de `Observaciones.cs`. Repositorio ya implementado (`ObtenerObservacionesAsync`). Falta: DataGrid con checkboxes → string concatenado → `MuestraViewModel`. | Media |
| **Descarga de Fotos** | Implementar lógica en `DescargaFotosViewModel.DescargarAsync()`. UI ya existe. También estaba sin implementar en el legado. | Media |

---

## 11. Bugs corregidos respecto al legacy

| Bug | Ubicación Legacy | Corrección |
|---|---|---|
| `lista[1]` sin validar en `ActualizarMuestrasLoteTipo` | `Conexion.cs` | `lista[0]` con guard clause |
| `FindField().ToString()` devolvía índice int | `Conexion.cs` | `row["CAMPO"]` directamente |
| `EliminarFrenteLoteTipo` filtraba por campo inexistente | `Conexion.cs` | Corregido a `CONCATENADO` |
| Triplicación de código para Predios 1/2/3 | `Conexion.cs` | Un método con loop |
| `IEditor + lRow.Store()` sin transacción | `Conexion.cs` | `EditOperation` transaccional |
| `ActualizarLotesTipoTotalAsync(ltt)` — objeto simple a método de lista | `LoteTipoViewModel.cs` | `new List<> { ltt }` |

---

*Última actualización: 2026-06-01 (sesión completa)*
