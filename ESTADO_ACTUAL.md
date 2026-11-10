# ESTADO ACTUAL — ONT Hacienda Pro
*Generado: 2026-06-01 · Última actualización: 2026-08-10*

---

## Sesión 2026-08-10 — Revisión de roles y autorización (paridad con el legacy)

Revisión a fondo del **modelo de roles y autorización** (legacy `Conexion.cs` vs add-in Pro) y ajustes para que el comportamiento quede **idéntico al legacy**.

### Cambios de código

| Archivo | Cambio |
|---|---|
| `AccesoDatos/RepositorioMuestras.cs` | Agregada la **guarda de autorización** (`if (!SesionApp.EstaAutenticado) throw UnauthorizedAccessException`) al inicio de los 4 métodos de escritura: `ActualizarMuestraPoscampoAsync`, `ActualizarMuestraGeneralAsync`, `InsertarMuestraGenericaAsync`, `ActualizarMuestraFinalValorZonalAsync`. Faltaban (el legacy sí las tenía). |
| `AccesoDatos/RepositorioConstrucciones.cs` | Las 2 guardas usan ahora `!SesionApp.EstaAutenticado` (antes forma larga). |
| `AccesoDatos/RepositorioLotesYPredios.cs` | Las 9 guardas usan ahora `!SesionApp.EstaAutenticado`. |
| `UI/ViewModels/ConfiguracionViewModel.cs` | **Fallback de rol revertido a paridad con el legacy:** usuario no registrado / tabla inaccesible → `RolActual = null` (antes `"r_valuador"`). Queda **bloqueado para editar** pero **puede consultar** Final. Comentarios actualizados y mensaje de estado muestra `sin rol (no autorizado para editar)` cuando corresponde. |
| `AccesoDatos/RepositorioCatalogo.cs` | Sin cambio neto (se probó escapar la comilla en `ObtenerRolUsuarioAsync` y se **revirtió** para quedar 100 % igual al legacy). |

### Comportamiento resultante (idéntico al legacy)

| Usuario | Lectura | Escritura |
|---|---|---|
| `r_poscampo` | MuestrasCampo | Final + PosCampo |
| `r_valuador` | MuestrasFinal | Final |
| No registrado / tabla inaccesible | MuestrasFinal (consulta) | **Bloqueado** (`Usuario no autorizado`) |

> Diferencias que **permanecen** respecto al legacy son solo **arquitectónicas** (no de comportamiento): el rol se resuelve una vez y se cachea en `SesionApp` (en vez de re-consultar la BD en cada chequeo) y se resuelve al **Guardar** configuración en vez de al arrancar.

### Verificación

Compilado con el **MSBuild de Visual Studio** (`…\2022\Community\MSBuild\Current\Bin\MSBuild.exe`) → `ONT_Hacienda_Pro.dll` + `.esriAddinX` generados, 0 errores. (`dotnet build` falla en el target de empaquetado del SDK — usar MSBuild de VS. El aviso `RegisterAddIn.exe not recognized` es normal fuera de VS.)

### Documentación (Word, español) — creada/actualizada

| Documento | Contenido |
|---|---|
| `MANUAL_USUARIO_COMPLETO.docx` | Manual de usuario por módulos, con 10 capturas. Actualizado el comportamiento de "usuario no registrado". |
| `DOC_TECNICO_ARQUITECTURA.docx` | Arquitectura del add-in (capas, MVVM, modelo GDB, factores). |
| `DOC_TECNICO_MIGRACION.docx` | Cambios notables legacy→Pro, con **diagrama antes/después**. Actualizado el fallback de rol. |

Los tres se regeneran con **pandoc** desde markdown en el scratchpad; el diagrama antes/después se rasteriza con **Chrome headless** desde HTML/CSS.

### Pendiente

- ✅ Alineados los markdown fuente del repo con el nuevo comportamiento de roles: `MANUAL_USUARIO.md` (frase "valuador por defecto"), `CLAUDE.md` (resolución al Guardar + sin rol → bloqueado) y `MIGRACION.md` (corregido: `UsuariosApp` **no** fue eliminada; se consulta en `ObtenerRolUsuarioAsync`).
- Cambios en el árbol de trabajo, **sin commitear**.

---

## Sesión 2026-06-01 — Resumen

Sesión completa de análisis, documentación, construcción de UI, implementación de reportes RDLC y corrección de todas las sub-tabs del tab Muestra para que coincidan fielmente con el original. La migración está **funcionalmente completa** con todas las pestañas y sub-tabs replicando el diseño y comportamiento del legado.

---

## Archivos creados en esta sesión

| Archivo | Descripción |
|---|---|
| `CLAUDE.md` | Guía de arquitectura (múltiples iteraciones) |
| `ESTADO_ACTUAL.md` | Este archivo |
| `UI/ViewModels/ReportesViewModel.cs` | ViewModel completo con 5 comandos reales de reporte |
| `UI/ViewModels/DescargaFotosViewModel.cs` | ViewModel para tab Descargar fotos |
| `UI/Converters/StringEqualsConverter.cs` | Converter para RadioButtons con binding de string |
| `UI/Converters/InvertBoolConverter.cs` | Converter para invertir bool (checkbox "No Incluir") |
| `Reportes/ServicioReportes.cs` | Servicio estático de renderizado RDLC |
| `Reports/Report1.rdlc` | Copiado del legado — General de muestras (Excel) |
| `Reports/Report6.rdlc` | Copiado del legado — Valor Zonal Rural (PDF) |
| `Reports/Report6U.rdlc` | Copiado del legado — Valor Zonal Urbano (PDF) |
| `Reports/Report10.rdlc` | Copiado del legado — Mapa de Valores (PDF) |
| `Reports/Report11M.rdlc` | Copiado del legado — Formulario muestra en blanco (PDF) |
| `Reports/Report15.rdlc` | Copiado del legado — Formulario F01 ONT individual (PDF) |

## Archivos modificados en esta sesión

| Archivo | Cambios principales |
|---|---|
| `MIGRACION.md` | Actualizado completo |
| `ONT_Hacienda_Pro.csproj` | `ReportViewerCore.NETCore` v15.1.33 + 6 RDLC como Content |
| `UI/Dockpanes/DockPaneHacienda.xaml` | Todos los tabs y sub-tabs corregidos para coincidir con el original |
| `UI/Dockpanes/DockPaneHacienda.xaml.cs` | Handlers de selección multi-fila para DataGrids de LoteTipo |
| `UI/Dockpanes/DockPaneHaciendaViewModel.cs` | Propiedad `DescargaFotos` agregada |
| `UI/ViewModels/LoteTipoViewModel.cs` | Refactor completo — selección de filas, Rural/Urbano, Generar Frentes |
| `UI/ViewModels/ValorZonalViewModel.cs` | `LoteTipoLista` + `FilaMuestraValor` extendido con 14 props físicas |
| `UI/ViewModels/MuestraViewModel.cs` | Agregado `GenerarReporteMuestraActualCommand` |

---

## Trabajo detallado por área

### 1. Sub-tabs del tab "Muestra" — correcciones para coincidir con el original

#### "Datos de Catastro"
- **Antes**: tenía Dirección, Propietario, N° Finca, N° Plano, Nombre Barrio, Email, Página Web
- **Ahora**: solo Dirección, Propietario, N° Finca | N° Plano (igual al original `tbDatosCatastro`)
- Nombre Barrio, Email, Página Web removidos (estaban mal ubicados)

#### "Datos Oferta"
- **Antes**: comenzaba con Área/Frente, layout de 2 columnas, imágenes al final separadas
- **Ahora** (coincide con imagen original):
  - Nombre Barrio (ancho completo) — movido desde Datos de Catastro
  - Página Web (ancho completo) — movido desde Datos de Catastro
  - Teléfono | Frente | Valor Pedido ₡ (3 columnas)
  - Valor Pedido $ | Tipo Cambio (2 columnas)
  - Área | % Negociación | Valor Negociado (3 columnas)
  - % Comercialización | Valor Unitario Terreno | **Imagen1** (3 columnas, imagen alineada derecha)
  - Valor Total Terreno | Valor Unitario -20% | **Imagen2**
  - (vacío) | (vacío) | **Imagen3**
  - Observaciones (ancho completo, área grande)

#### "Datos Calculados en Oficina"
- **Antes**: Responsable → Regularidad+Hidrología → Valor ₡/m²+ZH Preliminar (3 filas)
- **Ahora** (coincide con imagen original):
  - Hidrología [ComboBox 1-5] | Regularidad [TextBox] (primera fila, Hidrología primero)
  - Responsable [ancho completo] (segunda fila)
  - Eliminados: Valor ₡/m² y ZH Preliminar (no pertenecían a este tab en el original)
  - Botón **[Generar Reporte de Muestra Actual]** alineado abajo a la derecha — **funcional**

### 2. Botón "Generar Reporte de Muestra Actual" — implementado

Nuevo `GenerarReporteMuestraActualCommand` en `MuestraViewModel`:
1. Verifica muestra seleccionada
2. Carga construcciones desde GDB para la muestra actual
3. Llama a `ServicioReportes.GenerarReporteMuestrasIndividuales` (Report15.rdlc)
4. Guarda PDF en `Path.GetTempPath()` → abre con el visor del sistema
5. Muestra resultado en `MensajeEstado`

Equivalente al `btnGenerarReporte_Click` del legado.

### 3. Tab "Cálculo de Valor Zonal" — corregido

- **RadioButtons Rural/Urbano** reemplazaron el ComboBox (usa `StringEqualsConverter`)
- **Checkbox "No Incluir"** corregido con `InvertBoolConverter` — `Incluir=true` → sin tildar

### 4. Tab "Cálculo de Lote Tipo" — refactor completo

Layout fiel al original:
- Filtros con ● Rural / ○ Urbano + [Agregar] [Consultar]
- Lista de zonas: columna única "Zona Homogénea"
- DataGrid a la izquierda (multi-select) + controles a la derecha (180px)
- Iteración por selección de filas del DataGrid → incrementa contador #1/#2
- [Calcular Lote Tipo], [Guardar Iteración], [Ver Reporte], [-->Generar Frentes]
- Observaciones dentro del panel de Áreas
- Headers: "Cálculo Áreas Lote Tipo" / "Cálculo Frentes Lote Tipo"

### 5. Reportes RDLC — implementados

`ReportViewerCore.NETCore` v15.1.33. Servicio `ServicioReportes.cs` con 6 métodos. `ReportesViewModel` con 5 comandos funcionales con carga real de GDB.

---

## Estado de builds

Todos los builds: **0 errores.**

Warnings fijos conocidos:
- **MSB3277** — conflicto `System.ServiceModel.Primitives` entre ReportViewerCore y ArcGIS SDK. Inofensivo.
- **`RegisterAddIn.exe` not found** — normal fuera de Visual Studio.

Comando de build:
```
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" ONT_Hacienda_Pro.sln /p:Configuration=Debug /v:minimal
```

---

## Estado global de la migración

### ✅ Completado — migración funcionalmente completa y visualmente fiel al original

| Área | Estado |
|---|---|
| Todos los repositorios de datos (5) | ✅ |
| Todos los servicios de cálculo | ✅ |
| Todos los ViewModels | ✅ |
| Todos los modelos de datos | ✅ |
| Infraestructura (AppDbContext, SesionApp, etc.) | ✅ |
| XAML de las 6 pestañas principales | ✅ |
| Sub-tabs de "Muestra" (4 sub-tabs) | ✅ fiel al original |
| Reportes RDLC (6 reportes) | ✅ |
| Botón "Generar Reporte de Muestra Actual" | ✅ funcional |

### ⬜ Pendiente — 2 ítems opcionales

| Ítem | Detalle | Complejidad |
|---|---|---|
| **Dialog de Observaciones** | WPF equivalente de `Observaciones.cs`. `ObtenerObservacionesAsync(tipo)` ya implementado. Falta: DataGrid con checkboxes → string concatenado → campo en `MuestraViewModel`. | Media |
| **Descarga de Fotos** | Lógica real en `DescargaFotosViewModel.DescargarAsync()`. UI lista. Era stub también en el legado. | Media |

---

## Referencia rápida

| Qué buscar | Dónde |
|---|---|
| Estado ítem por ítem | `MIGRACION.md` |
| Guía de arquitectura | `CLAUDE.md` |
| Código legado | `C:\Users\mherrera\code\ont\` |
| RDLC templates activos | `Reports/` |
| Servicio de renderizado | `Reportes/ServicioReportes.cs` |
| Converters WPF | `UI/Converters/` (IntToBool, StringEquals, InvertBool) |
| Gateway GDB | `AccesoDatos/AppDbContext.cs` |
| Sesión / capas | `Utilidades/SesionApp.cs` |
