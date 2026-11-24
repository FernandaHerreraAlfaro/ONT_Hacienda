/*======================================================================
  ONT Hacienda — Roles y privilegios de base de datos (SQL Server eGDB)
  ----------------------------------------------------------------------
  Contexto:
    - El add-in (ArcMap legacy y ArcGIS Pro) NO gestiona credenciales.
      Hereda la conexion SDE de las capas del mapa. Con AUTENTICACION DE SO
      cada usuario se conecta con su LOGIN de Windows -> necesita privilegios
      reales sobre las feature classes / tablas, o el add-in abre la conexion
      pero falla al leer/guardar.
    - Esto es INDEPENDIENTE de la tabla de aplicacion UsuariosApp
      (que solo decide el flujo poscampo vs valuador dentro del add-in).
    - La matriz espeja EXACTAMENTE lo que hace el legacy. En el legacy la
      guarda es BINARIA e identica en todos los metodos de escritura
      (if (!EsUsuarioPoscampo() && !EsUsuarioValuador()) ... return;), y
      NO existe ninguna guarda que bloquee una operacion por rol. Por lo
      tanto AMBOS roles tienen los MISMOS permisos:
        * ambos escriben MuestrasCampo, MuestrasPosCampo y MuestrasFinal
          (una muestra NUEVA se guarda en las 3 capas -> Conexion.cs:1152/1173/1174,
           sin importar el rol)
        * ambos escriben las tablas de lote-tipo/construcciones
        * ambos leen catalogos, referencias y UsuariosApp
      (La separacion REAL campo/final solo existe como routing de lectura
       en la UI, no como restriccion de escritura. Endurecerla requiere
       cambiar el codigo, no solo los GRANT.)

  COMO USAR:
    1. Ajustar las variables de la SECCION 0 (BD, esquema/owner, miembros).
    2. Ejecutar conectado a la BD de la geodatabase con un login con
       permisos para crear roles y otorgar privilegios (p.ej. el DUENO
       de los datos, el sde, o db_owner).
    3. Para DATOS VERSIONADOS o con EDITOR TRACKING ver la NOTA IMPORTANTE
       al final: conviene usar ChangePrivileges de ArcGIS en vez de GRANT
       crudo para que tambien cubra las tablas delta (A/D) y las vistas
       multiversionadas.
======================================================================*/

USE [ONTP_2026];   -- <<< 0) AJUSTAR: nombre de la BD de la geodatabase
GO

SET NOCOUNT ON;

/*----------------------------------------------------------------------
  0) PARAMETROS
----------------------------------------------------------------------*/
DECLARE @Schema SYSNAME = N'DBO';   -- <<< AJUSTAR: owner/esquema de los datos
                                    --     (ej: DBO, ONT, SDE). Es el prefijo
                                    --     que aparece en el nombre calificado
                                    --     de la FC, p.ej. ONTP_2026.[DBO].DISTRITOS

/*----------------------------------------------------------------------
  1) ROLES DE APLICACION (idempotente)
----------------------------------------------------------------------*/
IF DATABASE_PRINCIPAL_ID(N'r_poscampo') IS NULL
    CREATE ROLE [r_poscampo];
IF DATABASE_PRINCIPAL_ID(N'r_valuador') IS NULL
    CREATE ROLE [r_valuador];
GO

/*----------------------------------------------------------------------
  2) MIEMBROS DE LOS ROLES
     Con autenticacion de SO, NO se otorga usuario por usuario:
     se agregan logins de Windows (o mejor, GRUPOS de Active Directory)
     como miembros del rol. Alta/baja de empleado = agregar/quitar del
     grupo AD, sin tocar la BD.

     Descomentar y ajustar. Se muestra el patron para:
       (a) un GRUPO de AD  (recomendado)
       (b) un usuario de Windows individual (alternativa)
----------------------------------------------------------------------*/
/*
-- (a) GRUPO de Active Directory  ------------------------------------
--     Repetir el bloque para r_valuador con su grupo.
IF SUSER_ID(N'MIDOMINIO\ONT_Poscampo') IS NULL
    CREATE LOGIN [MIDOMINIO\ONT_Poscampo] FROM WINDOWS;
IF DATABASE_PRINCIPAL_ID(N'MIDOMINIO\ONT_Poscampo') IS NULL
    CREATE USER [MIDOMINIO\ONT_Poscampo] FOR LOGIN [MIDOMINIO\ONT_Poscampo];
GRANT CONNECT TO [MIDOMINIO\ONT_Poscampo];
ALTER ROLE [r_poscampo] ADD MEMBER [MIDOMINIO\ONT_Poscampo];

IF SUSER_ID(N'MIDOMINIO\ONT_Valuadores') IS NULL
    CREATE LOGIN [MIDOMINIO\ONT_Valuadores] FROM WINDOWS;
IF DATABASE_PRINCIPAL_ID(N'MIDOMINIO\ONT_Valuadores') IS NULL
    CREATE USER [MIDOMINIO\ONT_Valuadores] FOR LOGIN [MIDOMINIO\ONT_Valuadores];
GRANT CONNECT TO [MIDOMINIO\ONT_Valuadores];
ALTER ROLE [r_valuador] ADD MEMBER [MIDOMINIO\ONT_Valuadores];

-- (b) usuario de Windows individual (alternativa) --------------------
IF SUSER_ID(N'MIDOMINIO\ecordero') IS NULL
    CREATE LOGIN [MIDOMINIO\ecordero] FROM WINDOWS;
IF DATABASE_PRINCIPAL_ID(N'MIDOMINIO\ecordero') IS NULL
    CREATE USER [MIDOMINIO\ecordero] FOR LOGIN [MIDOMINIO\ecordero];
GRANT CONNECT TO [MIDOMINIO\ecordero];
ALTER ROLE [r_poscampo] ADD MEMBER [MIDOMINIO\ecordero];
*/

/*----------------------------------------------------------------------
  3) MATRIZ DE PRIVILEGIOS
     Tabla temporal (objeto, privilegio_poscampo, privilegio_valuador).
       'R'  = SELECT
       'E'  = SELECT, INSERT, UPDATE          (edicion sin borrado)
       'W'  = SELECT, INSERT, UPDATE, DELETE  (edicion completa)
       ''   = sin privilegio
     Se recorre y se otorga con GRANT dinamico calificado por @Schema.
----------------------------------------------------------------------*/
DECLARE @Priv TABLE (Objeto SYSNAME, Poscampo CHAR(1), Valuador CHAR(1));

INSERT INTO @Priv (Objeto, Poscampo, Valuador) VALUES
  -- Feature classes de muestras: en el legacy AMBOS roles escriben las 3
  -- (muestra nueva -> se guarda en Campo, PosCampo y Final). S/I/U sin DELETE.
  (N'MuestrasCampo',           'E', 'E'),
  (N'MuestrasPosCampo',        'E', 'E'),
  (N'MuestrasFinal',           'E', 'E'),

  -- Feature classes de referencia (solo lectura para ambos)
  (N'Distritos',               'R', 'R'),
  (N'ZonasHomogeneas',         'R', 'R'),
  (N'Predios',                 'R', 'R'),
  -- Si existen las variantes Predios2/Predios3 como FC separadas, descomentar:
  --(N'Predios2',              'R', 'R'),
  --(N'Predios3',              'R', 'R'),

  -- Tabla de aplicacion: resolucion de rol. Solo lectura, nunca escritura.
  (N'UsuariosApp',             'R', 'R'),

  -- Catalogos (solo lectura para ambos)
  (N'TipologiasConstructivas', 'R', 'R'),
  (N'DepreciacionEstado',      'R', 'R'),
  (N'AreasLoteTipo',           'R', 'R'),
  (N'FrentesLoteTipo',         'R', 'R'),
  (N'Observaciones',           'R', 'R'),

  -- Tablas editables NO separadas por rol en el add-in -> escriben AMBOS.
  (N'Construcciones',          'W', 'W'),
  (N'LOTESTIPO_TOTAL',         'W', 'W'),
  (N'MUESTRAS_LOTE_TIPO',      'W', 'W'),
  (N'TIPO_USO_OFICINA',        'W', 'W');

/*----------------------------------------------------------------------
  4) APLICAR GRANTS
----------------------------------------------------------------------*/
DECLARE @obj SYSNAME, @p CHAR(1), @v CHAR(1), @full NVARCHAR(300), @sql NVARCHAR(MAX);

DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT Objeto, Poscampo, Valuador FROM @Priv;
OPEN cur;
FETCH NEXT FROM cur INTO @obj, @p, @v;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @full = QUOTENAME(@Schema) + N'.' + QUOTENAME(@obj);

    -- Verifica que el objeto exista antes de otorgar (evita error por FC ausente)
    IF OBJECT_ID(@Schema + N'.' + @obj) IS NULL
    BEGIN
        PRINT N'[OMITIDO] No existe: ' + @full;
    END
    ELSE
    BEGIN
        -- r_poscampo
        IF @p = 'R' SET @sql = N'GRANT SELECT ON ' + @full + N' TO [r_poscampo];';
        ELSE IF @p = 'E' SET @sql = N'GRANT SELECT, INSERT, UPDATE ON ' + @full + N' TO [r_poscampo];';
        ELSE IF @p = 'W' SET @sql = N'GRANT SELECT, INSERT, UPDATE, DELETE ON ' + @full + N' TO [r_poscampo];';
        ELSE SET @sql = NULL;
        IF @sql IS NOT NULL BEGIN EXEC sp_executesql @sql; PRINT N'[poscampo] ' + @sql; END

        -- r_valuador
        IF @v = 'R' SET @sql = N'GRANT SELECT ON ' + @full + N' TO [r_valuador];';
        ELSE IF @v = 'E' SET @sql = N'GRANT SELECT, INSERT, UPDATE ON ' + @full + N' TO [r_valuador];';
        ELSE IF @v = 'W' SET @sql = N'GRANT SELECT, INSERT, UPDATE, DELETE ON ' + @full + N' TO [r_valuador];';
        ELSE SET @sql = NULL;
        IF @sql IS NOT NULL BEGIN EXEC sp_executesql @sql; PRINT N'[valuador] ' + @sql; END
    END

    FETCH NEXT FROM cur INTO @obj, @p, @v;
END
CLOSE cur;
DEALLOCATE cur;
GO

PRINT N'== Roles y grants aplicados. Verificar con la consulta de la SECCION 5. ==';
GO

/*----------------------------------------------------------------------
  5) VERIFICACION — privilegios efectivos por rol
----------------------------------------------------------------------*/
SELECT  pr.name              AS Rol,
        o.name               AS Objeto,
        p.permission_name    AS Privilegio,
        p.state_desc         AS Estado
FROM    sys.database_permissions p
JOIN    sys.database_principals pr ON pr.principal_id = p.grantee_principal_id
JOIN    sys.objects o              ON o.object_id = p.major_id
WHERE   pr.name IN (N'r_poscampo', N'r_valuador')
ORDER BY pr.name, o.name, p.permission_name;
GO

/*======================================================================
  NOTA IMPORTANTE — DATOS VERSIONADOS / EDITOR TRACKING
  ----------------------------------------------------------------------
  Si las feature classes de muestras estan REGISTRADAS COMO VERSIONADAS
  (versionado tradicional) o usan archiving, un GRANT crudo sobre la
  tabla base NO alcanza: faltan privilegios sobre las tablas delta
  (A### / D###) y la vista multiversionada, y la edicion fallara.

  En ese caso, en vez de la SECCION 4, otorgar con la herramienta de
  ArcGIS "Change Privileges" (arcpy), que propaga a esos objetos.
  En SQL Server el parametro "User" acepta un ROL de BD:

    import arcpy
    sde = r"C:\\conexiones\\ONT_dueno.sde"   # conexion del DUENO de los datos

    # Opcion A (fiel al legacy): ambos roles IDENTICOS.
    lectura   = [ "Distritos","ZonasHomogeneas","Predios","UsuariosApp",
                  "TipologiasConstructivas","DepreciacionEstado",
                  "AreasLoteTipo","FrentesLoteTipo","Observaciones" ]
    esc_ambos = [ "MuestrasCampo","MuestrasPosCampo","MuestrasFinal",
                  "Construcciones","LOTESTIPO_TOTAL",
                  "MUESTRAS_LOTE_TIPO","TIPO_USO_OFICINA" ]

    def grant(fcs, rol, edit):
        for fc in fcs:
            arcpy.management.ChangePrivileges(
                f"{sde}\\{fc}", rol,
                View="GRANT",
                Edit=("GRANT" if edit else "AS_IS"))

    for rol in ("r_poscampo", "r_valuador"):
        grant(lectura,   rol, edit=False)
        grant(esc_ambos, rol, edit=True)

  (Los roles r_poscampo / r_valuador deben existir ya: crearlos con la
   SECCION 1 antes de correr este bloque.)
======================================================================*/
