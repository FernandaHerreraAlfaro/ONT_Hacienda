# -*- coding: utf-8 -*-
# READ-ONLY: compara el usuario Windows con las filas de UsuariosApp.
import arcpy, getpass

SDE = r"C:\Users\mherrera\Downloads\ONTPROSDE.sde"   # <<< AJUSTAR

bare = getpass.getuser()
print("Usuario Windows (sin dominio, lo que busca el add-in):", repr(bare), flush=True)

exe = arcpy.ArcSDESQLExecute(SDE)
rows = exe.execute("SELECT Nombre, Rol FROM SDE.UsuariosApp ORDER BY Nombre")
print(f"\nFilas en UsuariosApp: {len(rows) if isinstance(rows, list) else 0}", flush=True)
print(f"{'Nombre (repr)':35} Rol", flush=True)
print("-" * 55, flush=True)
match = False
for n, r in (rows or []):
    marca = "  <-- COINCIDE" if (n or "").strip().lower() == bare.lower() else ""
    if marca:
        match = True
    print(f"{repr(n):35} {repr(r)}{marca}", flush=True)

print("\n>>> El usuario", repr(bare),
      "SI tiene fila" if match else "NO tiene fila (o no coincide exacto)",
      "en UsuariosApp", flush=True)
