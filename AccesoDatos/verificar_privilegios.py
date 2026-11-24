# -*- coding: utf-8 -*-
# Verifica (READ-ONLY) los privilegios que tienen r_poscampo / r_valuador
# en SQL Server, a traves de la conexion .sde (no necesita SSMS).
import arcpy

SDE = r"C:\Users\mherrera\Downloads\ONTPROSDE.sde"   # <<< AJUSTAR

SQL = """
SELECT pr.name AS Rol, o.name AS Objeto, p.permission_name AS Permiso
FROM   sys.database_permissions p
JOIN   sys.database_principals pr ON pr.principal_id = p.grantee_principal_id
JOIN   sys.objects o              ON o.object_id = p.major_id
WHERE  pr.name IN ('r_poscampo','r_valuador')
ORDER BY pr.name, o.name, p.permission_name
"""

exe = arcpy.ArcSDESQLExecute(SDE)
print("Conectado como:", exe.execute("SELECT SUSER_SNAME()"), flush=True)

filas = exe.execute(SQL)
if not filas or filas is True:
    print("SIN resultados: los roles no tienen ningun permiso otorgado.", flush=True)
else:
    print(f"\n{'ROL':12} {'OBJETO':35} PERMISO", flush=True)
    print("-" * 65, flush=True)
    for rol, obj, perm in filas:
        print(f"{rol:12} {obj:35} {perm}", flush=True)
    print(f"\nTotal filas: {len(filas)}", flush=True)
