# -*- coding: utf-8 -*-
# ============================================================================
#  ONT Hacienda Pro — Otorgar privilegios a los roles r_poscampo / r_valuador
#  ----------------------------------------------------------------------------
#  Se ejecuta con el Python de ArcGIS Pro, usando una conexion .sde del DUENO
#  (usuario sde). Usa ChangePrivileges, que:
#    - funciona sobre tablas y feature classes,
#    - funciona sobre datos versionados y NO versionados,
#    - en versionado tradicional propaga a las tablas delta (A/D) automaticamente.
#  Matriz "Opcion A" (fiel al legacy): ambos roles tienen los MISMOS permisos.
#  Nombres tomados del inventario real de la GDB ONTPRO_2026 y del config.json.
# ============================================================================
import arcpy

# --- AJUSTAR: conexion .sde autenticada como el dueno (sde) ---
SDE = r"C:\Users\mherrera\Downloads\NUEVA_SDE (1).sde"

# Si True: solo imprime lo que haria, NO modifica nada. Pasar a False para aplicar.
DRY_RUN = True

ROLES = ["r_poscampo", "r_valuador"]

# Solo lectura (View). UsuariosApp va primera: es la que resuelve el rol.
SOLO_LECTURA = [
    "SDE.UsuariosApp",
    "SDE.Distritos",
    "SDE.Distritos_ONT",
    "SDE.Zonas_H",
    "SDE.Catastro_613",
    "SDE.TipologiasConstructivas",
    "SDE.DepreciacionEstado",
    "SDE.AreasLoteTipo",
    "SDE.FrentesLoteTipo",
    "SDE.Observaciones",
]

# Lectura + edicion (View + Edit = INSERT/UPDATE/DELETE).
EDICION = [
    "SDE.Muestras_Campo2",     # versionada
    "SDE.Muestras_PosCampo",   # versionada
    "SDE.Muestras_Final",      # versionada
    "SDE.Construcciones",
    "SDE.LOTESTIPO_TOTAL",
    "SDE.MUESTRAS_LOTE_TIPO",
    "SDE.Tipo_Uso_Oficina",
]


def aplicar(objetos, edit):
    modo = "View+Edit" if edit else "View"
    for obj in objetos:
        ruta = f"{SDE}\\{obj}"
        if not arcpy.Exists(ruta):
            print(f"  [OMITIDO] no existe: {obj}")
            continue
        for rol in ROLES:
            if DRY_RUN:
                print(f"  [DRY] {modo:10} {obj:28} -> {rol}")
            else:
                try:
                    arcpy.management.ChangePrivileges(
                        ruta, rol,
                        View="GRANT",
                        Edit=("GRANT" if edit else "AS_IS"))
                    print(f"  OK   {modo:10} {obj:28} -> {rol}")
                except Exception as e:
                    print(f"  FALLO {modo:9} {obj:28} -> {rol}: {e}")


print("=" * 60)
print("MODO:", "SIMULACION (no cambia nada)" if DRY_RUN else "APLICANDO CAMBIOS")
print("Conexion:", SDE)
print("=" * 60)
print("\n-- SOLO LECTURA --")
aplicar(SOLO_LECTURA, edit=False)
print("\n-- LECTURA + EDICION --")
aplicar(EDICION, edit=True)
print("\n== FIN ==")
