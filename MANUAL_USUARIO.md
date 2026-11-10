# Manual de Usuario — ONT Hacienda (Add-in ArcGIS Pro)

Add-in de **edición de muestras y valoración catastral** para el sistema de Hacienda (Costa Rica).
Extiende ArcGIS Pro con herramientas para capturar, revisar y analizar estadísticamente
muestras de valor de terreno organizadas por *Zonas Homogéneas*.

> **Nota:** Todas las pantallas y campos están en español. Este manual cubre tanto la
> **configuración inicial** (administrador) como los **flujos de trabajo diarios** (usuario final).

---

## Tabla de contenidos

1. [Requisitos y limitaciones](#1-requisitos-y-limitaciones)
2. [Instalación](#2-instalación)
3. [Roles de usuario](#3-roles-de-usuario)
4. [Abrir el add-in](#4-abrir-el-add-in)
5. [Configuración inicial (administrador)](#5-configuración-inicial-administrador)
6. [Tab Muestra](#6-tab-muestra)
7. [Tab Cálculo de Lote Tipo](#7-tab-cálculo-de-lote-tipo)
8. [Tab Cálculo de Valor Zonal](#8-tab-cálculo-de-valor-zonal)
9. [Tab Reportes](#9-tab-reportes)
10. [Solución de problemas](#10-solución-de-problemas)
11. [Glosario](#11-glosario)

---

## 1. Requisitos y limitaciones

### Requisitos

| Requisito | Detalle |
|---|---|
| **ArcGIS Pro** | Versión 3.6 o superior, licencia **Standard** o **Advanced** (Basic **no** sirve). |
| **Datos** | Una **geodatabase** (File GDB o **enterprise/SDE**) con las capas y tablas de Hacienda. |
| **Mapa activo** | Debe haber un **mapa abierto** en Pro con las capas cargadas. |
| **Versionado** | Datos **no versionados** o con **versionado tradicional**. |

### Limitaciones importantes

- ❌ **No funciona contra capas *hosted* de ArcGIS Online** (feature services). Los datos deben estar en una geodatabase.
- ❌ **No soporta *branch versioning*** (branch se edita solo por feature services). Usar datos no versionados o versionado tradicional.
- ❌ **ArcGIS Pro Basic no alcanza** para editar geodatabase empresarial — se requiere **Standard** como mínimo. (Advanced no es necesario.)
- ℹ️ **No consume créditos** de ArcGIS Online ni requiere extensiones (Spatial Analyst, etc.).

---

## 2. Instalación

1. Cerrá ArcGIS Pro.
2. Hacé doble clic en el archivo **`ONT_Hacienda_Pro.esriAddInX`**. Se abrirá el instalador de add-ins de Esri.
3. Confirmá la instalación.
4. Abrí ArcGIS Pro y un **proyecto con el mapa de Hacienda** (con sus capas cargadas).
5. En la cinta (ribbon) aparecerá la pestaña **Hacienda** con el botón **Abrir Hacienda**.

---

## 3. Roles de usuario

El add-in reconoce **dos roles**, según el **usuario de Windows** con el que iniciaste sesión:

| Rol | Quién es | Sobre qué capa trabaja |
|---|---|---|
| **`r_poscampo`** | Revisor de post-campo | Revisa/corrige muestras en **MuestrasCampo** |
| **`r_valuador`** | Valuador | Calcula la valoración final en **MuestrasFinal** |

- El rol se define en la tabla **`UsuariosApp`** de la geodatabase (columna `Nombre` = usuario Windows, columna `Rol` = `r_poscampo` o `r_valuador`).
- **No hay pantalla de login**: el add-in toma automáticamente tu usuario de Windows.
- Si tu usuario **no está registrado** en `UsuariosApp`, podés **consultar** las muestras pero **no guardar cambios**: al intentar editar aparece *«Usuario no autorizado»*. Pedile al administrador que te registre con tu rol.

**Flujo general de trabajo:**

```
Técnico de campo (captura, fuera del add-in)
        ↓
r_poscampo  → revisa/corrige en MuestrasCampo
        ↓
r_valuador  → calcula la valoración final en MuestrasFinal
        ↓
        → Lote Tipo / Valor Zonal / Reportes
```

---

## 4. Abrir el add-in

1. En la cinta, pestaña **Hacienda** → botón **Abrir Hacienda**.
2. Se abre el panel acoplable **"Edición de Muestras"** con las pestañas:
   - **Configuración**
   - **Muestra**
   - **Cálculo de Lote Tipo**
   - **Cálculo de Valor Zonal**
   - **Reportes**

> Si los combos aparecen vacíos, asegurate de tener un **mapa activo** y usá **"Recargar capas del mapa"** (ver Configuración).

---

## 5. Configuración inicial (administrador)

La primera vez (o al cambiar de proyecto/capas) hay que configurar qué capas usa el add-in.

### Pasos

1. Abrí la pestaña **Configuración**.
2. Si los combos están vacíos, clic en **"Recargar capas del mapa"**.
3. Asigná cada capa desde los combos (que listan las capas del **mapa activo**):

   | Campo | Qué capa |
   |---|---|
   | **Capa Campo** | MuestrasCampo |
   | **Capa PostCampo** | MuestrasPosCampo |
   | **Capa Final** | MuestrasFinal |
   | **Capa Distritos** | Distritos |
   | **Capa Zonas H** | Zonas Homogéneas |
   | **Capa Predios 1 / 2 / 3** | Capas de predios (opcionales) |

4. **Carpeta fotos:** clic en **`...`** y elegí la carpeta donde están las fotos de las muestras.
5. Clic en **Guardar**.

### Notas para el administrador

- Las **5 capas principales** (Campo, PostCampo, Final, Distritos, Zonas H) son **obligatorias**; los Predios son opcionales.
- La configuración se **persiste** entre sesiones (no hay que reconfigurar cada vez, salvo que cambien las capas).
- Al **Guardar** se resuelve tu **rol** desde `UsuariosApp` y se registra tu usuario para la auditoría (`EditadoPor`).
- **Tablas auxiliares** (Construcciones, TipologiasConstructivas, DepreciacionEstado, LOTESTIPO_TOTAL, UsuariosApp, etc.) **no** hace falta cargarlas como capas en el mapa: se leen directo de la geodatabase por nombre. Solo deben existir en la misma GDB.
- **Convención de nombre de fotos:** cada foto debe llamarse
  `{provincia}{cantón}{distrito}M{número de muestra}_{N}.jpg`
  (ej. `61001M5_1.jpg`, `61001M5_2.jpg`, `61001M5_3.jpg`).

---

## 6. Tab Muestra

Pestaña para **consultar, navegar, crear y editar** muestras.

### 6.1 Consultar muestras

1. Seleccioná **Provincia**, **Cantón** y **Distrito** (obligatorios). Opcional: **Zona Homogénea** y **Fecha**.
2. Clic en **Consultar**.
3. Se cargan las muestras:
   - Si sos **poscampo** → de **MuestrasCampo**.
   - Si sos **valuador** → de **MuestrasFinal**.

### 6.2 Navegación

Barra de navegación: **◀◀** (primera) · **◀** (anterior) · contador **"N de M"** · **▶** (siguiente) · **▶▶** (última).

- **Ir a la muestra:** escribí un número de muestra y se posiciona en ella (si está en la lista cargada).
- El botón **💾** guarda la muestra actual (ver 6.7).

### 6.3 Buscar una muestra puntual

1. En la barra de búsqueda, completá **Zona H** y **# Muestra**.
2. Clic en **Buscar**. Si la encuentra, navega a ella (o la carga si no estaba en la lista).

### 6.4 Crear una muestra nueva

1. Seleccioná **Provincia / Cantón / Distrito / Zona** arriba.
2. Marcá el checkbox **Crear Muestra**. El formulario se limpia y se pre-cargan los códigos de ubicación.
3. Escribí el **# Muestra** (ahora editable) en el subtab *Datos de Campo*.
4. Completá los datos en los subtabs.
5. Clic en **💾 Guardar** → la muestra se inserta.

### 6.5 Subtabs de datos

| Subtab | Contenido |
|---|---|
| **Datos de Campo** | Zona, Año, # Muestra, Fecha, Ubicación, **Tipo Zona**, Uso Inmueble, Tipo Vía, Pendiente, Nivel, Tipo Muestra, Uso Suelo, Naturaleza, Email, **servicios** (Acera, Cordón, Electricidad, Alumbrado, Teléfono, Cañería, Servicios 1/2), **Estado**. |
| **Datos de Catastro** | Dirección, Propietario, N° Finca, N° Plano. |
| **Datos Oferta** | Nombre Barrio, Página Web, Teléfono, Frente, **Valores** (Pedido ₡/$, Tipo Cambio, Área, % Negociación/Comercialización, Valor Negociado, Valor Unitario, Valor Total, Valor Unitario -20%), Imágenes, Observaciones. |
| **Datos Calculados en Oficina** | Hidrología, Regularidad, Responsable. |

#### Comportamientos automáticos

- **Rural/Urbano (Tipo Zona):** al elegir **Rural**, los servicios urbanos (Acera, Cordón) se **deshabilitan** y `Servicios 1` pasa a -1; al elegir **Urbano**, se habilitan y `Servicios 1 = 1`.
- **Cálculos de Oferta (automáticos al salir del campo):**
  - `Valor Pedido ₡ = Valor Pedido $ × Tipo Cambio`
  - `Valor Negociado = Valor Pedido × (100 − %Negociación − %Comercialización) / 100`
  - `Valor Unitario = Valor Total Terreno / Área` · `Valor Unitario -20% = Valor Unitario × 0.8`
- **Estado "3":** si la muestra tiene **Estado = 3**, se **bloquean** (deshabilitan) Hidrología, Regularidad, Frente, Área, Tipo Zona, Uso Inmueble, Tipo Vía, Nivel, Ubicación y Pendiente, y se limpian los servicios.

### 6.6 Grid de Construcciones

Debajo de los subtabs, el grid **Edición de Construcciones** permite registrar las construcciones de la muestra.

- **Columnas editables:** Tipo, Área, Edad, Estado.
- **Columnas calculadas (automáticas, solo lectura):** Valor Tipología, Vida Útil, Deprec. Edad, Deprec. Estado, Factor Final, Valor Construcción.
- Al editar **Tipo** → se traen *Valor Tipología* y *Vida Útil*. Al poner **Edad**/**Estado** → se calculan la depreciación, el *Factor Final* y el *Valor Construcción*, y se ajusta el *Valor Total Terreno* de la muestra.
- Para **agregar** una construcción, escribí en la última fila vacía del grid.

### 6.7 Guardar la muestra

Clic en **💾 Guardar**:
- **Muestra existente:** se actualiza en **MuestrasFinal** (y, si sos poscampo, también en **MuestrasPosCampo**).
- **Muestra nueva:** se guarda en las **3 capas** (Campo + PosCampo + Final).
- Las **construcciones** del grid se guardan junto con la muestra.

### 6.8 Fotos

Las pestañas **Imagen1 / Imagen2 / Imagen3** muestran las fotos de la muestra, buscándolas en la **carpeta de fotos** configurada con el nombre
`{prov}{cant}{dist}M{muestra}_N.jpg`. Si el archivo no existe, la pestaña queda vacía.

---

## 7. Tab Cálculo de Lote Tipo

Determina el **lote tipo** (área y frente representativos) de una o varias zonas homogéneas, a partir de la distribución estadística de los predios.

### 7.1 Agregar zonas

1. Seleccioná Provincia / Cantón / Distrito / Zona Homogénea.
2. Si la zona es **dual U/U**, elegí la sub-zona (radios).
3. Clic en **Agregar**. La zona aparece en la lista (formato `610-01-R07`).
4. Para quitar una zona: click derecho sobre ella → **Quitar zona**.

### 7.2 Consultar

Clic en **Consultar**: carga las **áreas** y **frentes** de todos los predios de las zonas agregadas y los muestra (ordenados) en los dos grids (Áreas y Frentes).

### 7.3 Calcular Lote Tipo (Áreas)

1. Indicá la **cantidad de clases** (6–10).
2. Clic en **Calcular Lote Tipo** (panel Áreas): genera la distribución de frecuencias (mín, máx, rango, intervalo).
3. **Iteración:** seleccioná las filas de la **clase modal** (la de mayor frecuencia) y volvé a dar **Calcular Lote Tipo** para refinar. Repetí hasta converger.
4. Escribí el **Área Lote Tipo** resultante.
5. Clic en **Guardar Iteración** (panel Áreas) → guarda el área.

### 7.4 Frentes

1. Con la clase modal de áreas seleccionada, clic en **→Generar Frentes**: pasa los frentes de esas posiciones al panel de Frentes.
2. Indicá cantidad de clases y clic en **Calcular Lote Tipo** (panel Frentes); iterá igual que con las áreas.
3. Escribí el **Frente Lote Tipo** y clic en **Guardar Iteración** (panel Frentes).

### 7.5 Ver Reporte Completo

Clic en **Ver Reporte Completo**: pide una carpeta y genera **2 archivos Excel**:
- **DF** (`DF-…xlsx`): distribución de Área/Frente (2 hojas: rural + urbana).
- **AE** (`AE-…xlsx`): valores con factores de ajuste.

Los nombres incluyen la fecha (`_ddMMyyyy`) para no sobrescribir.

---

## 8. Tab Cálculo de Valor Zonal

Calcula el **valor unitario de terreno** de una zona, ajustando cada muestra respecto al *lote tipo* mediante factores (área, frente, regularidad, pendiente, nivel, vía, servicios, ubicación, clase de suelo, hidrología).

### 8.1 Flujo

1. Seleccioná Provincia / Cantón / Distrito / Zona y el tipo (**Rural** / **Urbano**).
2. Clic en **Consultar**: carga el **Lote a Valorar** (características del lote tipo) en el grid, con el código de zona concatenado (ej. `61001R07`).
3. **Editá las características del lote** en el grid (Regularidad, Pendiente, Nivel, etc.) según corresponda. > ⚠️ La **Regularidad** debe tener un valor > 0; con 0 el factor total da 0 y las muestras quedan en valor 0.
4. Clic en **Cargar Muestras**: trae las muestras finales de la zona (separando rural/urbano por área) y calcula los factores de cada una respecto al lote editado.
5. Clic en **Calcular**: recalcula los factores desde el lote actual y las estadísticas (promedio, desviación, coeficiente de variación, límites inferior/superior) sobre las muestras **incluidas**.
6. En el grid de **Resultados**, podés **excluir** muestras (se quitan del cálculo y del grid).
7. Clic en **Guardar**: persiste el valor calculado. Rural y urbano se guardan **por separado**.

---

## 9. Tab Reportes

Genera reportes en **Excel**. Seleccioná Provincia / Cantón / Distrito / Zona Homogénea y elegí el reporte.

### 9.1 Reporte General de Muestras

Clic en **Reporte General Muestras** → pide dónde guardar y genera un Excel con **todas las muestras** del filtro (una fila por construcción de cada muestra). Nombre: `{ddMMyyyy}{prov}{cant}{dist}{zona}.xlsx`.

### 9.2 Reporte Mapa de Valores

Clic en **Reporte Mapa de Valores** → pide dónde guardar y genera la **matriz de valores** por zona homogénea del distrito, con nombres de zona, usos (comercio/residencia/industria) y colores, ordenada por número de zona.

---

## 10. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| Los combos de capas están **vacíos** | No hay mapa activo, o el mapa cargó después del add-in | Activá un mapa con las capas y clic en **Recargar capas del mapa** |
| "Usuario no autorizado" | Tu usuario Windows no está en `UsuariosApp` (o falta la tabla) | Registrar el usuario en `UsuariosApp`, o verificar la tabla en la GDB |
| **Consultar no trae nada** | Falta seleccionar Provincia/Cantón/Distrito, o no hay datos | Completá los 3 filtros; verificá la zona |
| En **Valor Zonal**, "no hay muestras incluidas" al Calcular | La **Regularidad** del lote está en 0 → factor total 0 | Poné una Regularidad > 0 en el grid Lote a Valorar y recalculá |
| Las **fotos no aparecen** | Carpeta de fotos mal configurada o nombre de archivo no coincide | Verificá la carpeta en Configuración y el nombre `{prov}{cant}{dist}M{muestra}_N.jpg` |
| El add-in **no abre o se cuelga** | Conexión a la geodatabase lenta / mapa no listo | Esperá a que el mapa cargue; reintentá; verificá la conexión SDE |
| No puedo editar (capas hosted de AGOL) | Los datos están en ArcGIS Online, no en geodatabase | Usar datos en geodatabase (File o enterprise SDE) |

---

## 11. Glosario

- **Zona Homogénea (ZH):** unidad territorial con valor de terreno homogéneo. Puede ser **dual** (rural + urbana, ej. `R07/U07`).
- **Lote Tipo:** lote representativo (área y frente) de una zona, base para los factores de ajuste.
- **Muestra:** oferta/registro de un terreno con sus características físicas, de catastro, de oferta y valoración.
- **Factor de ajuste:** coeficiente que ajusta el valor de una muestra respecto al lote tipo (por área, frente, pendiente, etc.).
- **DF / AE:** reportes de Lote Tipo — **DF** = distribución de Área/Frente; **AE** = valores con factores.
- **r_poscampo / r_valuador:** los dos roles de usuario (ver sección 3).
- **UsuariosApp:** tabla de la geodatabase que mapea usuario de Windows → rol.

---

*Documento generado como referencia de uso del add-in ONT Hacienda para ArcGIS Pro.*
*Ministerio de Hacienda — Órgano de Normalización Técnica (ONT).*
