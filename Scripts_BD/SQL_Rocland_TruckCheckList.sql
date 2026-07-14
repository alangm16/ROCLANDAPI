/* =====================================================================
   ROCLAND — TRUCK CHECKLIST v1.0
   Módulo de registro de entrada/salida de vehículos.

   Tablas:
   ─ TBL_ROCLAND_TRUCK_SUCURSALES   Catálogo de sucursales / CEDIS
   ─ TBL_ROCLAND_TRUCK_VEHICULOS    Catálogo de unidades (placas)
   ─ TBL_ROCLAND_TRUCK_CHOFERES     Catálogo ligero de choferes (autocompletado)
   ─ TBL_ROCLAND_TRUCK_CHECKLIST    Registro operativo principal

   Auth (usuarios / guardia) viene de TBL_ROCLAND_SUPERADMIN_USUARIOS.
   ===================================================================== */


/* =====================================================================
   1. SUCURSALES
   ===================================================================== */

IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_SUCURSALES') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_SUCURSALES (
        Id      INT           IDENTITY PRIMARY KEY,
        Nombre  NVARCHAR(100) NOT NULL,
        Activo  BIT           NOT NULL DEFAULT 1
    );
    PRINT 'Tabla TBL_ROCLAND_TRUCK_SUCURSALES creada.';
END
GO

select * from TBL_ROCLAND_TRUCK_SUCURSALES

/* =====================================================================
   2. VEHICULOS
   ===================================================================== */

IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_VEHICULOS') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_VEHICULOS (
        Id      INT           IDENTITY PRIMARY KEY,
        Placas  NVARCHAR(20)  NOT NULL,
        Activo  BIT           NOT NULL DEFAULT 1,

        CONSTRAINT UQ_TRUCK_VEHICULOS_Placas UNIQUE (Placas)
    );
    PRINT 'Tabla TBL_ROCLAND_TRUCK_VEHICULOS creada.';
END
GO

select * from TBL_ROCLAND_TRUCK_VEHICULOS

/* =====================================================================
   3. CHOFERES
      Tabla ligera de autocompletado.
      Se puebla automáticamente cuando se registra un nombre nuevo
      en el checklist. No requiere mantenimiento manual.
   ===================================================================== */

IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHOFERES') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_CHOFERES (
        Id      INT           IDENTITY PRIMARY KEY,
        Nombre  NVARCHAR(150) NOT NULL,
        Activo  BIT           NOT NULL DEFAULT 1,

        CONSTRAINT UQ_TRUCK_CHOFERES_Nombre UNIQUE (Nombre)
    );
    PRINT 'Tabla TBL_ROCLAND_TRUCK_CHOFERES creada.';
END
GO

/* =====================================================================
   4. CHECKLIST
      Registro operativo principal.
      ─ FechaHora      se asigna desde el servidor (DEFAULT).
      ─ TipoRegistro   'Entrada' | 'Salida'.
      ─ NombreChofer   campo desnormalizado (lo que escribe el guardia).
      ─ IdChofer       FK al catálogo ligero (puede ser NULL si es nombre nuevo
                       antes de que el trigger lo registre, o si se omite).
      ─ IdGuardia      FK a SuperAdmin — el usuario autenticado en la app.
      ─ Los booleanos del checklist usan BIT NOT NULL; el guardia debe
        marcar explícitamente cada uno (sin valores por defecto para
        forzar el llenado consciente).
   ===================================================================== */

IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_CHECKLIST (
        Id                  INT            IDENTITY PRIMARY KEY,

        -- Temporalidad (el servidor la asigna)
        FechaHora           DATETIME2      NOT NULL DEFAULT GETDATE(),

        -- Tipo de movimiento
        TipoRegistro        NVARCHAR(10)   NOT NULL
                            CONSTRAINT CK_TRUCK_CHECKLIST_TipoRegistro
                            CHECK (TipoRegistro IN ('Entrada', 'Salida')),

        -- Catálogos
        IdSucursal          INT            NOT NULL,
        IdVehiculo          INT            NOT NULL,

        -- Ítems del checklist
        Candados            BIT            NOT NULL,
        Licencia            BIT            NOT NULL,
        SinDaniosNuevos     BIT            NOT NULL,
        LlantasBienEstado   BIT            NOT NULL,
        LucesFuncionando    BIT            NOT NULL,
        SinFugasVisibles    BIT            NOT NULL,

        -- Chofer (desnormalizado + referencia ligera)
        NombreChofer        NVARCHAR(150)  NOT NULL,
        IdChofer            INT            NULL,      -- se resuelve por trigger / lógica de negocio

        -- Guardia (viene del Auth de SuperAdmin)
        IdGuardia           INT            NOT NULL,

        -- Observaciones
        Observacion         NVARCHAR(500)  NULL,

        -- Auditoría
        FechaCreacion       DATETIME2      NOT NULL DEFAULT GETDATE(),

        -- Foreign Keys
        CONSTRAINT FK_TRUCK_CHECKLIST_Sucursal
            FOREIGN KEY (IdSucursal) REFERENCES TBL_ROCLAND_TRUCK_SUCURSALES(Id),

        CONSTRAINT FK_TRUCK_CHECKLIST_Vehiculo
            FOREIGN KEY (IdVehiculo) REFERENCES TBL_ROCLAND_TRUCK_VEHICULOS(Id),

        CONSTRAINT FK_TRUCK_CHECKLIST_Chofer
            FOREIGN KEY (IdChofer) REFERENCES TBL_ROCLAND_TRUCK_CHOFERES(Id),

        CONSTRAINT FK_TRUCK_CHECKLIST_Guardia
            FOREIGN KEY (IdGuardia) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );
    PRINT 'Tabla TBL_ROCLAND_TRUCK_CHECKLIST creada.';
END
GO

/* =====================================================================
   A. CATÁLOGO DE ZONAS DEL CAMIÓN
      Definimos las partes fijas que el guardia puede seleccionar.
   ===================================================================== */
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_ZONAS_DANIO') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_ZONAS_DANIO (
        Id      INT           IDENTITY PRIMARY KEY,
        Nombre  NVARCHAR(50)  NOT NULL, -- Ej: 'Frente', 'Lado Izq Cabina', 'Trasera'
        Activo  BIT           NOT NULL DEFAULT 1
    );
    
    -- Insertamos las zonas básicas
    INSERT INTO TBL_ROCLAND_TRUCK_ZONAS_DANIO (Nombre)
    VALUES 
        ('Frente Cabina'), ('Cristal Parabrisas'), 
        ('Lado Izquierdo Cabina'), ('Lado Derecho Cabina'),
        ('Lado Izquierdo Caja'), ('Lado Derecho Caja'),
        ('Parte Trasera / Puertas'), ('Techo'), ('Llantas / Ejes');
        
    PRINT 'Tabla TBL_ROCLAND_TRUCK_ZONAS_DANIO creada y poblada.';
END
GO

/* =====================================================================
   B. DETALLE DE DAÑOS POR CHECKLIST
      Aquí se guardan las zonas que el guardia marcó en rojo en el dibujo.
   ===================================================================== */
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST_DANIOS') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_TRUCK_CHECKLIST_DANIOS (
        Id              INT           IDENTITY PRIMARY KEY,
        IdChecklist     INT           NOT NULL,
        IdZonaDanio     INT           NOT NULL,
        Notas           NVARCHAR(250) NULL, 
        
        CONSTRAINT FK_Danios_Checklist 
            FOREIGN KEY (IdChecklist) REFERENCES TBL_ROCLAND_TRUCK_CHECKLIST(Id)
            ON DELETE CASCADE,
            
        CONSTRAINT FK_Danios_Zona 
            FOREIGN KEY (IdZonaDanio) REFERENCES TBL_ROCLAND_TRUCK_ZONAS_DANIO(Id)
    );
    PRINT 'Tabla TBL_ROCLAND_TRUCK_CHECKLIST_DANIOS creada.';
END
GO

/* =====================================================================
   5. ÍNDICES
      Consultas más frecuentes esperadas:
      ─ Historial por vehículo (placas)
      ─ Registros del día / por fecha
      ─ Registros por guardia
      ─ Registros por sucursal
   ===================================================================== */

-- Por vehículo
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST') AND name = N'IX_TRUCK_CHECKLIST_IdVehiculo')
BEGIN
    CREATE NONCLUSTERED INDEX IX_TRUCK_CHECKLIST_IdVehiculo
    ON TBL_ROCLAND_TRUCK_CHECKLIST (IdVehiculo);
    PRINT 'Índice IX_TRUCK_CHECKLIST_IdVehiculo creado.';
END
GO

-- Por fecha (reportes diarios / rango de fechas)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST') AND name = N'IX_TRUCK_CHECKLIST_FechaHora')
BEGIN
    CREATE NONCLUSTERED INDEX IX_TRUCK_CHECKLIST_FechaHora
    ON TBL_ROCLAND_TRUCK_CHECKLIST (FechaHora DESC);
    PRINT 'Índice IX_TRUCK_CHECKLIST_FechaHora creado.';
END
GO

-- Por guardia
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST') AND name = N'IX_TRUCK_CHECKLIST_IdGuardia')
BEGIN
    CREATE NONCLUSTERED INDEX IX_TRUCK_CHECKLIST_IdGuardia
    ON TBL_ROCLAND_TRUCK_CHECKLIST (IdGuardia);
    PRINT 'Índice IX_TRUCK_CHECKLIST_IdGuardia creado.';
END
GO

-- Por sucursal
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_TRUCK_CHECKLIST') AND name = N'IX_TRUCK_CHECKLIST_IdSucursal')
BEGIN
    CREATE NONCLUSTERED INDEX IX_TRUCK_CHECKLIST_IdSucursal
    ON TBL_ROCLAND_TRUCK_CHECKLIST (IdSucursal);
    PRINT 'Índice IX_TRUCK_CHECKLIST_IdSucursal creado.';
END
GO

/* =====================================================================
   6. TRIGGER — Autoregistro de chofer
      Cuando se inserta un registro en CHECKLIST con un NombreChofer
      que aún no existe en CHOFERES, lo agrega automáticamente y
      actualiza IdChofer en el mismo registro.
      Así el catálogo se puebla solo sin intervención manual.
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TR_TRUCK_CHECKLIST_AutoChofer') AND type = N'TR')
EXEC('
CREATE TRIGGER TR_TRUCK_CHECKLIST_AutoChofer
ON TBL_ROCLAND_TRUCK_CHECKLIST
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Insertar choferes nuevos que no existan en el catálogo
    INSERT INTO TBL_ROCLAND_TRUCK_CHOFERES (Nombre)
    SELECT DISTINCT i.NombreChofer
    FROM inserted i
    WHERE i.NombreChofer IS NOT NULL
      AND NOT EXISTS (
          SELECT 1 FROM TBL_ROCLAND_TRUCK_CHOFERES c
          WHERE c.Nombre = i.NombreChofer
      );

    -- Actualizar IdChofer en los registros recién insertados
    UPDATE cl
    SET cl.IdChofer = c.Id
    FROM TBL_ROCLAND_TRUCK_CHECKLIST cl
    INNER JOIN inserted i  ON cl.Id = i.Id
    INNER JOIN TBL_ROCLAND_TRUCK_CHOFERES c ON c.Nombre = i.NombreChofer
    WHERE cl.IdChofer IS NULL;
END
');
GO
PRINT 'Trigger TR_TRUCK_CHECKLIST_AutoChofer creado.';
GO

/* =====================================================================
   7. VISTA — Checklist expandido
      Une todas las FKs para consultas de reporte / pantalla de historial.
      Devuelve fechas en hora local MX (UTC-6, ajustar si cambia zona).
   ===================================================================== */

CREATE OR ALTER VIEW VW_ROCLAND_TRUCK_CHECKLIST
AS
SELECT
    cl.Id,
    cl.TipoRegistro,
    s.Id     AS IdSucursal,
    s.Nombre AS Sucursal,
    v.Id     AS IdVehiculo,
    v.Placas,
    cl.Candados,
    cl.Licencia,
    cl.SinDaniosNuevos,
    cl.LlantasBienEstado,
    cl.LucesFuncionando,
    cl.SinFugasVisibles,
    cl.NombreChofer,
    u.Id             AS IdGuardia,
    u.NombreCompleto AS Guardia,
    cl.Observacion,
    prev.FechaHora AS FechaUltimaSalida,
    CASE
        WHEN cl.TipoRegistro = 'Entrada'
             AND prev.FechaHora IS NOT NULL
        THEN DATEDIFF(MINUTE, prev.FechaHora, cl.FechaHora)
        ELSE NULL
    END AS MinutosAfuera,
    cl.FechaCreacion
FROM TBL_ROCLAND_TRUCK_CHECKLIST cl
INNER JOIN TBL_ROCLAND_TRUCK_SUCURSALES    s ON cl.IdSucursal = s.Id
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS     v ON cl.IdVehiculo = v.Id
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u ON cl.IdGuardia  = u.Id
OUTER APPLY (
    SELECT TOP 1 c2.FechaHora
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c2
    WHERE c2.IdVehiculo = cl.IdVehiculo
      AND c2.TipoRegistro = 'Salida'
      AND c2.FechaHora < cl.FechaHora
    ORDER BY c2.FechaHora DESC
) prev;
GO

/* Registrar Entrada y Salida TRIGGER */
CREATE TRIGGER TR_TRUCK_CHECKLIST_ValidarMovimiento
ON TBL_ROCLAND_TRUCK_CHECKLIST
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Detectar registros inválidos
    IF EXISTS (
        SELECT 1
        FROM inserted i
        CROSS APPLY (
            SELECT TOP 1 TipoRegistro
            FROM TBL_ROCLAND_TRUCK_CHECKLIST c
            WHERE c.IdVehiculo = i.IdVehiculo
              AND c.Id <> i.Id
            ORDER BY c.FechaHora DESC
        ) ult
        WHERE
            -- Camión ya dentro y quieren registrar otra Entrada
            (ult.TipoRegistro = 'Entrada' AND i.TipoRegistro = 'Entrada')
            OR
            -- Camión ya fuera y quieren registrar otra Salida
            (ult.TipoRegistro = 'Salida' AND i.TipoRegistro = 'Salida')
    )
    BEGIN
        RAISERROR (
            'Movimiento inválido: el estado actual del camión no permite este registro.',
            16, 1
        );
        ROLLBACK TRANSACTION;
        RETURN;
    END
END;
GO

/* Vista para camiones que pueden entrar*/

CREATE OR ALTER VIEW VW_TRUCK_CAMIONES_PUEDEN_ENTRAR AS
SELECT
    v.Id,
    v.Placas
FROM TBL_ROCLAND_TRUCK_VEHICULOS v
OUTER APPLY (
    SELECT TOP 1 TipoRegistro
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.IdVehiculo = v.Id
    ORDER BY c.FechaHora DESC
) ult
WHERE ult.TipoRegistro IS NULL
   OR ult.TipoRegistro = 'Salida';
GO

/* Vista para camiones que pueden salir*/

CREATE OR ALTER VIEW VW_TRUCK_CAMIONES_PUEDEN_SALIR AS
SELECT
    v.Id,
    v.Placas
FROM TBL_ROCLAND_TRUCK_VEHICULOS v
CROSS APPLY (
    SELECT TOP 1 TipoRegistro
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.IdVehiculo = v.Id
    ORDER BY c.FechaHora DESC
) ult
WHERE ult.TipoRegistro = 'Entrada';
GO

/* =====================================================================
   9. SEED — Catálogos iniciales
   ===================================================================== */

-- Sucursales
IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_TRUCK_SUCURSALES)
BEGIN
    INSERT INTO TBL_ROCLAND_TRUCK_SUCURSALES (Nombre, Activo)
    VALUES
        ('A01-Bodega 84', 1),
        ('A02-Bodega 219', 1),
        ('A08-Bodega 21', 1),
        ('A09-Mercahorro', 1),
        ('A11-CEDIS BRAVO', 1);
    PRINT 'Sucursal semilla insertada.';
END
GO

-- Choferes
IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_TRUCK_CHOFERES)
BEGIN
    INSERT INTO TBL_ROCLAND_TRUCK_CHOFERES (Nombre, Activo)
    VALUES
        ('Diego Alejandro López Gómez', 1),
        ('Alan Francisco Zavala Garcia', 1),
        ('Carlos Constantino Cordova del Rio', 1),

    PRINT 'Choferes semilla insertada.';
END
GO

PRINT '=== Script ROCLAND TRUCK v1.0 ejecutado correctamente. ===';

-- Agregadas el día 11/06/2026 - Falta agregar en produccion de funcionar - Ya FUNCIONANDO EN DEV y PROD

Alter table tbl_rocland_truck_checklist
ADD Kilometraje INT, 
nivelCombustible INT;

Alter table tbl_rocland_truck_checklist
ADD Constraint chk_nivel_combustible
CHECK (nivelCombustible BETWEEN 0 AND 100);

-- Normalizamos a 0 todos los datos nullos día 13/06/2026 - YA NORMALIZADOS EN DEV y PROD

UPDATE TBL_ROCLAND_TRUCK_CHECKLIST
SET Kilometraje = 0
WHERE Kilometraje IS NULL;

UPDATE TBL_ROCLAND_TRUCK_CHECKLIST
SET nivelCombustible = 0
WHERE nivelCombustible IS NULL;

-- Agregamos columna UltimoKilometraje en Vehiculos 13/06/2026 - YA AGREGADAS EN DEV Y PROD
ALTER TABLE TBL_ROCLAND_TRUCK_VEHICULOS
ADD UltimoKilometraje INT NULL;

-- Poner el último kilometraje > 0 de cada vehículo, o NULL si nunca ha registrado uno válido YA ACTUALIZADAS EN DEV y PROD
UPDATE v
SET UltimoKilometraje = (
    SELECT MAX(c.Kilometraje)
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.IdVehiculo = v.Id
      AND c.Kilometraje > 0       -- Ignora los ceros placeholder
)
FROM TBL_ROCLAND_TRUCK_VEHICULOS v;

-- Agregamos trigger - ya creado en dev y prod
CREATE OR ALTER TRIGGER TR_TRUCK_CHECKLIST_ActualizarKm
ON TBL_ROCLAND_TRUCK_CHECKLIST
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Validar que el kilometraje no sea menor al último conocido para cada vehículo
    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v ON v.Id = i.IdVehiculo
        WHERE i.Kilometraje > 0                    -- Sólo validar si escribió algo >0
          AND v.UltimoKilometraje IS NOT NULL
          AND i.Kilometraje < v.UltimoKilometraje  -- Regresión detectada
    )
    BEGIN
        RAISERROR(
            'El kilometraje no puede ser menor al último registrado para el vehículo.',
            16, 1
        );
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- Actualizar el último kilometraje si el nuevo es mayor (o el primero)
    UPDATE v
    SET UltimoKilometraje = i.MaxKm
    FROM TBL_ROCLAND_TRUCK_VEHICULOS v
    INNER JOIN (
        SELECT IdVehiculo, MAX(Kilometraje) AS MaxKm
        FROM inserted
        WHERE Kilometraje > 0
        GROUP BY IdVehiculo
    ) i ON v.Id = i.IdVehiculo
    WHERE (v.UltimoKilometraje IS NULL OR i.MaxKm > v.UltimoKilometraje);
    -- Con UPDLOCK implícito por el UPDATE, se serializa el acceso a la fila del vehículo.
END

-- ya actualizadas en dev y prod
CREATE OR ALTER VIEW VW_TRUCK_CAMIONES_PUEDEN_ENTRAR AS
SELECT
    v.Id,
    v.Placas,
    v.UltimoKilometraje
FROM TBL_ROCLAND_TRUCK_VEHICULOS v
OUTER APPLY (
    SELECT TOP 1 TipoRegistro
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.IdVehiculo = v.Id
    ORDER BY c.FechaHora DESC
) ult
WHERE ult.TipoRegistro IS NULL OR ult.TipoRegistro = 'Salida';
GO

-- ya actualizadas en dev y prod
CREATE OR ALTER VIEW VW_TRUCK_CAMIONES_PUEDEN_SALIR AS
SELECT
    v.Id,
    v.Placas,
    v.UltimoKilometraje
FROM TBL_ROCLAND_TRUCK_VEHICULOS v
CROSS APPLY (
    SELECT TOP 1 TipoRegistro
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.IdVehiculo = v.Id
    ORDER BY c.FechaHora DESC
) ult
WHERE ult.TipoRegistro = 'Entrada';
GO

-- indice creado en dev y prod

IF NOT EXISTS (
    SELECT * FROM sys.indexes 
    WHERE object_id = OBJECT_ID('TBL_ROCLAND_TRUCK_CHECKLIST') 
      AND name = 'IX_TRUCK_CHECKLIST_IdVehiculo_Km'
)
BEGIN
    CREATE INDEX IX_TRUCK_CHECKLIST_IdVehiculo_Km
    ON TBL_ROCLAND_TRUCK_CHECKLIST (IdVehiculo, Kilometraje DESC);
END

-- Actualizamos ultimo en 0 ya en dev y prod

update TBL_ROCLAND_TRUCK_VEHICULOS
set UltimoKilometraje = 0
where ultimoKilometraje is null

------------------------------------------------------

-- Agregamos columnas marca, modelo, año y capacidadTanque en DevRocland ya en Rocland

ALTER TABLE TBL_ROCLAND_TRUCK_VEHICULOS
ADD Marca VARCHAR(20) NULL,
Modelo VARCHAR(20) NULL,
Anio INT NULL,
CapacidadTanque INT NULL;

UPDATE TBL_ROCLAND_TRUCK_VEHICULOS
SET Marca = 'Freightliner', Modelo = 'FL 360', CapacidadTanque = 125
where Placas IN ('ET0723D','ET0724D','ET0725D')

UPDATE TBL_ROCLAND_TRUCK_VEHICULOS
SET Marca = 'Nissan', Modelo = 'NP300', CapacidadTanque = 80
where Placas = 'ET6767D'

ALTER TABLE TBL_ROCLAND_TRUCK_SUCURSALES
ADD DistanciaCEDIS int null

update tbl_rocland_truck_sucursales
set DistanciaCEDIS = 0
where id = 1

update tbl_rocland_truck_sucursales
set DistanciaCEDIS = 20
where id IN (2,3)

update tbl_rocland_truck_sucursales
set DistanciaCEDIS = 15
where id = 4

update tbl_rocland_truck_sucursales
set DistanciaCEDIS = 25
where id = 5
-----------------------------------------------

/* =====================================================================
   ROCLAND — TRUCK MANTENIMIENTO & ANÁLISIS  v2.0 ya funcionando en Dev Rocland y en Rocland
   Fecha    : 2026-06-19
   Depende  : SQL_Rocland_TruckCheckList.sql  (v1.0 ya aplicado)

   Nuevas tablas
   ─ TBL_TRUCK_TIPOS_MANTENIMIENTO       Catálogo de tipos de servicio
   ─ TBL_TRUCK_PROGRAMAS_MANTENIMIENTO   Intervalos km/días por vehículo
   ─ TBL_TRUCK_MANTENIMIENTOS            Historial de servicios realizados

   Nuevas vistas
   ─ VW_TRUCK_VIAJES                     Empareja Salida↔Entrada, calcula métricas
   ─ VW_TRUCK_RENDIMIENTO                Promedio km/L por vehículo
   ─ VW_TRUCK_ALERTAS_MANTENIMIENTO      Estado actual de cada programa por vehículo
   ─ VW_TRUCK_ALERTAS_KM_ANOMALO         Viajes con kilometraje estadísticamente anómalo
   ===================================================================== */


/* =====================================================================
   1. TIPOS DE MANTENIMIENTO
      Catálogo genérico — el intervalo se configura por vehículo
      en TBL_TRUCK_PROGRAMAS_MANTENIMIENTO.
   ===================================================================== */
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_TRUCK_TIPOS_MANTENIMIENTO') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_TRUCK_TIPOS_MANTENIMIENTO (
        Id      INT           IDENTITY PRIMARY KEY,
        Nombre  NVARCHAR(100) NOT NULL,
        Activo  BIT           NOT NULL DEFAULT 1,

        CONSTRAINT UQ_TIPOS_MANT_Nombre UNIQUE (Nombre)
    );

    -- Catálogo base — ajusta según tus proveedores
    INSERT INTO TBL_TRUCK_TIPOS_MANTENIMIENTO (Nombre) VALUES
        ('Cambio de aceite y filtro'),
        ('Revisión y ajuste de frenos'),
        ('Cambio de filtro de aire'),
        ('Cambio de filtro de combustible'),
        ('Revisión de suspensión y dirección'),
        ('Rotación / cambio de llantas'),
        ('Afinación general'),
        ('Verificación vehicular');

    PRINT 'Tabla TBL_TRUCK_TIPOS_MANTENIMIENTO creada y poblada.';
END
GO


/* =====================================================================
   2. PROGRAMAS DE MANTENIMIENTO
      Define cada cuántos km Y/O días se realiza cada tipo
      para un vehículo específico.

      Regla de disparo: se alerta cuando se cumple CUALQUIERA
      de los dos umbrales (el que llegue primero).

      Ambos pueden coexistir o uno puede ser NULL:
        IntervaloKm   NULL  →  solo se controla por días
        IntervaloDias NULL  →  solo se controla por km
   ===================================================================== */
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_TRUCK_PROGRAMAS_MANTENIMIENTO') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_TRUCK_PROGRAMAS_MANTENIMIENTO (
        Id                    INT  IDENTITY PRIMARY KEY,
        IdVehiculo            INT  NOT NULL,
        IdTipoMantenimiento   INT  NOT NULL,
        IntervaloKm           INT  NULL,   -- km entre servicios  (NULL = no aplica)
        IntervaloDias         INT  NULL,   -- días entre servicios (NULL = no aplica)
        Activo                BIT  NOT NULL DEFAULT 1,

        CONSTRAINT UQ_PROG_MANT_Vehiculo_Tipo
            UNIQUE (IdVehiculo, IdTipoMantenimiento),

        CONSTRAINT FK_PROG_MANT_Vehiculo
            FOREIGN KEY (IdVehiculo)
            REFERENCES TBL_ROCLAND_TRUCK_VEHICULOS(Id),

        CONSTRAINT FK_PROG_MANT_Tipo
            FOREIGN KEY (IdTipoMantenimiento)
            REFERENCES TBL_TRUCK_TIPOS_MANTENIMIENTO(Id),

        -- Al menos uno de los dos intervalos debe estar definido
        CONSTRAINT CK_PROG_MANT_AlMenosUnIntervalo
            CHECK (IntervaloKm IS NOT NULL OR IntervaloDias IS NOT NULL)
    );
    PRINT 'Tabla TBL_TRUCK_PROGRAMAS_MANTENIMIENTO creada.';
END
GO

/* -----------------------------------------------------------------------
   SEED — Programas iniciales
   Ajusta los intervalos a los valores reales de tus unidades.

   Freightliner FL 360 diesel  →  ET0723D, ET0724D, ET0725D
   Nissan NP300 gasolina       →  ET6767D

   IMPORTANTE: sustituye los IdVehiculo por los IDs reales de tu tabla
   si los IDENTITY no arrancaron desde 1, o si el orden de inserción fue
   diferente. Ejecuta primero:
       SELECT Id, Placas FROM TBL_ROCLAND_TRUCK_VEHICULOS;
   ----------------------------------------------------------------------- */
DECLARE @FL360_1 INT, @FL360_2 INT, @FL360_3 INT, @NP300 INT;
DECLARE @Aceite INT, @Frenos INT, @FiltroAire INT, @FiltroComb INT,
        @Suspension INT, @Llantas INT, @Afinacion INT, @Verificacion INT;

SELECT @FL360_1 = Id FROM TBL_ROCLAND_TRUCK_VEHICULOS WHERE Placas = 'ET0723D';
SELECT @FL360_2 = Id FROM TBL_ROCLAND_TRUCK_VEHICULOS WHERE Placas = 'ET0724D';
SELECT @FL360_3 = Id FROM TBL_ROCLAND_TRUCK_VEHICULOS WHERE Placas = 'ET0725D';
SELECT @NP300   = Id FROM TBL_ROCLAND_TRUCK_VEHICULOS WHERE Placas = 'ET6767D';

SELECT @Aceite       = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Cambio de aceite y filtro';
SELECT @Frenos       = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Revisión y ajuste de frenos';
SELECT @FiltroAire   = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Cambio de filtro de aire';
SELECT @FiltroComb   = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Cambio de filtro de combustible';
SELECT @Suspension   = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Revisión de suspensión y dirección';
SELECT @Llantas      = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Rotación / cambio de llantas';
SELECT @Afinacion    = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Afinación general';
SELECT @Verificacion = Id FROM TBL_TRUCK_TIPOS_MANTENIMIENTO WHERE Nombre = 'Verificación vehicular';

-- Freightliner FL360 (diesel) — cada uno de los tres camiones
INSERT INTO TBL_TRUCK_PROGRAMAS_MANTENIMIENTO
    (IdVehiculo, IdTipoMantenimiento, IntervaloKm, IntervaloDias)
SELECT v, t, km, dias FROM (VALUES
    -- Aceite diesel cada 10 000 km o 3 meses
    (@FL360_1, @Aceite,       10000,  90),
    (@FL360_2, @Aceite,       10000,  90),
    (@FL360_3, @Aceite,       10000,  90),
    -- Frenos cada 30 000 km o 12 meses
    (@FL360_1, @Frenos,       30000, 365),
    (@FL360_2, @Frenos,       30000, 365),
    (@FL360_3, @Frenos,       30000, 365),
    -- Filtro de aire cada 15 000 km
    (@FL360_1, @FiltroAire,   15000, NULL),
    (@FL360_2, @FiltroAire,   15000, NULL),
    (@FL360_3, @FiltroAire,   15000, NULL),
    -- Filtro de combustible diesel cada 20 000 km
    (@FL360_1, @FiltroComb,   20000, NULL),
    (@FL360_2, @FiltroComb,   20000, NULL),
    (@FL360_3, @FiltroComb,   20000, NULL),
    -- Suspensión cada 40 000 km
    (@FL360_1, @Suspension,   40000, NULL),
    (@FL360_2, @Suspension,   40000, NULL),
    (@FL360_3, @Suspension,   40000, NULL),
    -- Llantas cada 50 000 km
    (@FL360_1, @Llantas,      50000, NULL),
    (@FL360_2, @Llantas,      50000, NULL),
    (@FL360_3, @Llantas,      50000, NULL),
    -- Verificación anual (solo por días)
    (@FL360_1, @Verificacion,  NULL, 365),
    (@FL360_2, @Verificacion,  NULL, 365),
    (@FL360_3, @Verificacion,  NULL, 365)
) AS src(v, t, km, dias)
WHERE NOT EXISTS (
    SELECT 1 FROM TBL_TRUCK_PROGRAMAS_MANTENIMIENTO p
    WHERE p.IdVehiculo = src.v AND p.IdTipoMantenimiento = src.t
);

-- Nissan NP300 (gasolina) — ciclos más cortos
INSERT INTO TBL_TRUCK_PROGRAMAS_MANTENIMIENTO
    (IdVehiculo, IdTipoMantenimiento, IntervaloKm, IntervaloDias)
SELECT v, t, km, dias FROM (VALUES
    -- Aceite gasolina cada 5 000 km o 2 meses
    (@NP300, @Aceite,        5000,  60),
    -- Frenos cada 20 000 km o 12 meses
    (@NP300, @Frenos,       20000, 365),
    -- Filtro de aire cada 10 000 km
    (@NP300, @FiltroAire,   10000, NULL),
    -- Filtro de combustible cada 15 000 km
    (@NP300, @FiltroComb,   15000, NULL),
    -- Suspensión cada 30 000 km
    (@NP300, @Suspension,   30000, NULL),
    -- Afinación general gasolina cada 20 000 km
    (@NP300, @Afinacion,    20000, NULL),
    -- Verificación anual
    (@NP300, @Verificacion,  NULL, 365)
) AS src(v, t, km, dias)
WHERE NOT EXISTS (
    SELECT 1 FROM TBL_TRUCK_PROGRAMAS_MANTENIMIENTO p
    WHERE p.IdVehiculo = src.v AND p.IdTipoMantenimiento = src.t
);

PRINT 'Seed TBL_TRUCK_PROGRAMAS_MANTENIMIENTO aplicado.';
GO


/* =====================================================================
   3. HISTORIAL DE MANTENIMIENTOS REALIZADOS
      El supervisor lo registra desde el panel web.
      Cada fila = un servicio completado para una unidad.
   ===================================================================== */
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_TRUCK_MANTENIMIENTOS') AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_TRUCK_MANTENIMIENTOS (
        Id                  INT             IDENTITY PRIMARY KEY,
        IdVehiculo          INT             NOT NULL,
        IdTipoMantenimiento INT             NOT NULL,
        FechaRealizacion    DATETIME2       NOT NULL,
        KmAlMomento         INT             NOT NULL,   -- odómetro al realizar el servicio
        Costo               DECIMAL(10, 2)  NULL,
        Taller              NVARCHAR(100)   NULL,
        IdSupervisor        INT             NOT NULL,
        Observaciones       NVARCHAR(500)   NULL,
        FechaCreacion       DATETIME2       NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_MANT_Vehiculo
            FOREIGN KEY (IdVehiculo)
            REFERENCES TBL_ROCLAND_TRUCK_VEHICULOS(Id),

        CONSTRAINT FK_MANT_Tipo
            FOREIGN KEY (IdTipoMantenimiento)
            REFERENCES TBL_TRUCK_TIPOS_MANTENIMIENTO(Id),

        CONSTRAINT FK_MANT_Supervisor
            FOREIGN KEY (IdSupervisor)
            REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );
    PRINT 'Tabla TBL_TRUCK_MANTENIMIENTOS creada.';
END
GO

-- Índices de consulta frecuente
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_TRUCK_MANTENIMIENTOS') AND name = N'IX_MANT_Vehiculo_Tipo')
    CREATE NONCLUSTERED INDEX IX_MANT_Vehiculo_Tipo
    ON TBL_TRUCK_MANTENIMIENTOS (IdVehiculo, IdTipoMantenimiento, FechaRealizacion DESC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_TRUCK_MANTENIMIENTOS') AND name = N'IX_MANT_Vehiculo_Fecha')
    CREATE NONCLUSTERED INDEX IX_MANT_Vehiculo_Fecha
    ON TBL_TRUCK_MANTENIMIENTOS (IdVehiculo, FechaRealizacion DESC);
GO


/* =====================================================================
   4. VISTA: VW_TRUCK_VIAJES
      Empareja cada Salida con su Entrada siguiente por vehículo.
      Es la base de todo el análisis de rendimiento y anomalías.

      Notas:
      ─ KmRecorridos: solo se calcula cuando ambos registros
        tienen km > 0.
      ─ LitrosConsumidos: cuando el nivel de entrada es MAYOR
        que el de salida (recargó en camino) se registra NULL
        para no contaminar promedios.
      ─ KmPorLitro: NULL cuando no hay consumo calculable.
   ===================================================================== */
CREATE OR ALTER VIEW VW_TRUCK_VIAJES AS
WITH Salidas AS (
    SELECT
        c.Id            AS IdSalida,
        c.IdVehiculo,
        c.IdSucursal    AS IdSucursalOrigen,
        c.FechaHora     AS FechaSalida,
        c.Kilometraje   AS KmSalida,
        c.nivelCombustible AS NivelSalida,
        c.NombreChofer,
        c.IdChofer,
        c.IdGuardia
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.TipoRegistro = 'Salida'
),
Entradas AS (
    SELECT
        c.Id            AS IdEntrada,
        c.IdVehiculo,
        c.IdSucursal    AS IdSucursalDestino,
        c.FechaHora     AS FechaEntrada,
        c.Kilometraje   AS KmEntrada,
        c.nivelCombustible AS NivelEntrada
    FROM TBL_ROCLAND_TRUCK_CHECKLIST c
    WHERE c.TipoRegistro = 'Entrada'
)
SELECT
    s.IdVehiculo,
    v.Placas,
    v.Marca,
    v.Modelo,
    v.CapacidadTanque,
    s.IdSalida,
    s.FechaSalida,
    s.KmSalida,
    s.NivelSalida,
    s.IdSucursalOrigen,
    suc_o.Nombre                                    AS SucursalOrigen,
    s.NombreChofer,
    s.IdChofer,
    e.IdEntrada,
    e.FechaEntrada,
    e.KmEntrada,
    e.NivelEntrada,
    e.IdSucursalDestino,
    suc_d.Nombre                                    AS SucursalDestino,

    -- Duración del viaje en minutos
    DATEDIFF(MINUTE, s.FechaSalida, e.FechaEntrada) AS DuracionMinutos,

    -- Kilómetros recorridos (NULL si alguno de los dos es 0/sin dato)
    CASE
        WHEN s.KmSalida > 0 AND e.KmEntrada > 0
        THEN e.KmEntrada - s.KmSalida
        ELSE NULL
    END                                             AS KmRecorridos,

    -- Litros consumidos estimados
    -- NULL cuando el tanque llegó más lleno (carga en camino)
    CASE
        WHEN s.NivelSalida > e.NivelEntrada AND v.CapacidadTanque > 0
        THEN CAST(s.NivelSalida - e.NivelEntrada AS FLOAT)
             / 100.0 * v.CapacidadTanque
        ELSE NULL
    END                                             AS LitrosConsumidos,

    -- Rendimiento km/L
    CASE
        WHEN s.KmSalida > 0
         AND e.KmEntrada > 0
         AND s.NivelSalida > e.NivelEntrada
         AND v.CapacidadTanque > 0
         AND (e.KmEntrada - s.KmSalida) > 0
        THEN CAST(e.KmEntrada - s.KmSalida AS FLOAT)
             / (CAST(s.NivelSalida - e.NivelEntrada AS FLOAT) / 100.0 * v.CapacidadTanque)
        ELSE NULL
    END                                             AS KmPorLitro

FROM Salidas s
CROSS APPLY (
    SELECT TOP 1 *
    FROM Entradas e
    WHERE e.IdVehiculo = s.IdVehiculo
      AND e.FechaEntrada > s.FechaSalida
    ORDER BY e.FechaEntrada ASC
) e
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v
    ON v.Id = s.IdVehiculo
LEFT JOIN TBL_ROCLAND_TRUCK_SUCURSALES suc_o
    ON suc_o.Id = s.IdSucursalOrigen
LEFT JOIN TBL_ROCLAND_TRUCK_SUCURSALES suc_d
    ON suc_d.Id = e.IdSucursalDestino;
GO


/* =====================================================================
   5. VISTA: VW_TRUCK_RENDIMIENTO
      Resumen de rendimiento histórico por vehículo.
      Solo considera viajes con datos de km y consumo calculables.
   ===================================================================== */
CREATE OR ALTER VIEW VW_TRUCK_RENDIMIENTO AS
SELECT
    IdVehiculo,
    Placas,
    Marca,
    Modelo,
    COUNT(*)                            AS TotalViajes,
    SUM(KmRecorridos)                   AS KmTotales,
    AVG(CAST(KmRecorridos AS FLOAT))    AS PromKmPorViaje,
    AVG(LitrosConsumidos)               AS PromLitrosPorViaje,
    AVG(KmPorLitro)                     AS PromKmPorLitro,
    MIN(KmPorLitro)                     AS PeorRendimiento,
    MAX(KmPorLitro)                     AS MejorRendimiento,
    AVG(CAST(DuracionMinutos AS FLOAT)) AS PromDuracionMinutos
FROM VW_TRUCK_VIAJES
WHERE KmRecorridos IS NOT NULL
  AND LitrosConsumidos IS NOT NULL
GROUP BY IdVehiculo, Placas, Marca, Modelo;
GO


/* =====================================================================
   6. VISTA: VW_TRUCK_ALERTAS_MANTENIMIENTO
      Por cada programa activo muestra el estado actual.

      Estado:
      ─ SIN HISTORIAL  nunca se ha registrado este servicio
      ─ OK             dentro del intervalo
      ─ PROXIMO        ≤ 10 % del intervalo restante (km o días)
      ─ VENCIDO        superó el umbral

      La columna PrioridadAlerta facilita ordenar por urgencia
      en el panel web (3 = vencido, 2 = próximo, 1 = ok, 0 = sin historial).
   ===================================================================== */
CREATE OR ALTER VIEW VW_TRUCK_ALERTAS_MANTENIMIENTO AS
WITH UltimoServicio AS (
    -- Último registro por vehículo + tipo
    SELECT
        m.IdVehiculo,
        m.IdTipoMantenimiento,
        MAX(m.FechaRealizacion) AS FechaUltimo,
        MAX(m.KmAlMomento)      AS KmUltimo   -- simplificado: toma el mayor km
    FROM TBL_ROCLAND_TRUCK_MANTENIMIENTOS m
    GROUP BY m.IdVehiculo, m.IdTipoMantenimiento
)
SELECT
    p.Id                                AS IdPrograma,
    v.Id                                AS IdVehiculo,
    v.Placas,
    v.Marca,
    v.Modelo,
    v.UltimoKilometraje,
    t.Nombre                            AS TipoMantenimiento,
    p.IntervaloKm,
    p.IntervaloDias,

    -- Último servicio
    us.FechaUltimo                      AS FechaUltimoServicio,
    us.KmUltimo                         AS KmUltimoServicio,

    -- Próximo servicio estimado
    CASE WHEN p.IntervaloKm IS NOT NULL AND us.KmUltimo IS NOT NULL
         THEN us.KmUltimo + p.IntervaloKm
         ELSE NULL
    END                                 AS KmProximoServicio,

    CASE WHEN p.IntervaloDias IS NOT NULL AND us.FechaUltimo IS NOT NULL
         THEN DATEADD(DAY, p.IntervaloDias, us.FechaUltimo)
         ELSE NULL
    END                                 AS FechaProximoServicio,

    -- Km restantes para el próximo servicio
    CASE WHEN p.IntervaloKm IS NOT NULL AND us.KmUltimo IS NOT NULL
         THEN (us.KmUltimo + p.IntervaloKm) - v.UltimoKilometraje
         ELSE NULL
    END                                 AS KmRestantes,

    -- Días restantes para el próximo servicio
    CASE WHEN p.IntervaloDias IS NOT NULL AND us.FechaUltimo IS NOT NULL
         THEN DATEDIFF(DAY, GETDATE(), DATEADD(DAY, p.IntervaloDias, us.FechaUltimo))
         ELSE NULL
    END                                 AS DiasRestantes,

    -- Estado basado en el umbral que llegue primero
    CASE
        WHEN us.FechaUltimo IS NULL THEN 'SIN HISTORIAL'

        WHEN
            -- Vencido por km
            (p.IntervaloKm IS NOT NULL
             AND v.UltimoKilometraje >= us.KmUltimo + p.IntervaloKm)
            OR
            -- Vencido por días
            (p.IntervaloDias IS NOT NULL
             AND GETDATE() >= DATEADD(DAY, p.IntervaloDias, us.FechaUltimo))
        THEN 'VENCIDO'

        WHEN
            -- Próximo por km (≤ 10 % del intervalo restante)
            (p.IntervaloKm IS NOT NULL
             AND v.UltimoKilometraje >= us.KmUltimo + p.IntervaloKm * 0.90)
            OR
            -- Próximo por días (≤ 10 % del intervalo restante)
            (p.IntervaloDias IS NOT NULL
             AND DATEDIFF(DAY, GETDATE(), DATEADD(DAY, p.IntervaloDias, us.FechaUltimo))
                 <= p.IntervaloDias * 0.10)
        THEN 'PROXIMO'

        ELSE 'OK'
    END                                 AS Estado,

    -- Prioridad numérica para ordenar en el panel
    CASE
        WHEN us.FechaUltimo IS NULL THEN 0
        WHEN
            (p.IntervaloKm IS NOT NULL
             AND v.UltimoKilometraje >= us.KmUltimo + p.IntervaloKm)
            OR
            (p.IntervaloDias IS NOT NULL
             AND GETDATE() >= DATEADD(DAY, p.IntervaloDias, us.FechaUltimo))
        THEN 3  -- VENCIDO
        WHEN
            (p.IntervaloKm IS NOT NULL
             AND v.UltimoKilometraje >= us.KmUltimo + p.IntervaloKm * 0.90)
            OR
            (p.IntervaloDias IS NOT NULL
             AND DATEDIFF(DAY, GETDATE(), DATEADD(DAY, p.IntervaloDias, us.FechaUltimo))
                 <= p.IntervaloDias * 0.10)
        THEN 2  -- PROXIMO
        ELSE 1  -- OK
    END                                 AS PrioridadAlerta

FROM TBL_ROCLAND_TRUCK_PROGRAMAS_MANTENIMIENTO p
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v
    ON v.Id = p.IdVehiculo AND v.Activo = 1
INNER JOIN TBL_ROCLAND_TRUCK_TIPOS_MANTENIMIENTO t
    ON t.Id = p.IdTipoMantenimiento
LEFT JOIN UltimoServicio us
    ON us.IdVehiculo = p.IdVehiculo
    AND us.IdTipoMantenimiento = p.IdTipoMantenimiento
WHERE p.Activo = 1;
GO


/* =====================================================================
   7. VISTA: VW_TRUCK_ALERTAS_KM_ANOMALO
      Muestra los viajes donde los km recorridos superan
      el promedio histórico + 2 desviaciones estándar del vehículo.

      NOTA: El análisis es significativo a partir de ~10 viajes
      por vehículo. Con menos datos el STDEV puede ser muy amplio.
      La columna TotalViajes permite filtrar en el panel si se desea.
   ===================================================================== */
CREATE OR ALTER VIEW VW_TRUCK_ALERTAS_KM_ANOMALO AS
WITH Estadisticas AS (
    SELECT
        IdVehiculo,
        AVG(CAST(KmRecorridos AS FLOAT))    AS Promedio,
        STDEV(CAST(KmRecorridos AS FLOAT))  AS Desviacion,
        COUNT(*)                            AS TotalViajes
    FROM VW_TRUCK_VIAJES
    WHERE KmRecorridos IS NOT NULL
      AND KmRecorridos > 0
    GROUP BY IdVehiculo
)
SELECT
    v.IdVehiculo,
    v.Placas,
    v.Marca,
    v.Modelo,
    v.IdSalida,
    v.FechaSalida,
    v.FechaEntrada,
    v.KmRecorridos,
    v.NombreChofer,
    v.SucursalOrigen,
    v.SucursalDestino,
    e.Promedio                              AS PromKmHistorico,
    e.Desviacion                            AS DesvEstKm,
    e.TotalViajes,
    ROUND(
        (CAST(v.KmRecorridos AS FLOAT) - e.Promedio) / NULLIF(e.Desviacion, 0),
    2)                                      AS Zscore,  -- cuántas desv. estándar sobre la media
    ROUND(e.Promedio + 2 * e.Desviacion, 0) AS UmbralAlerta
FROM VW_TRUCK_VIAJES v
INNER JOIN Estadisticas e
    ON e.IdVehiculo = v.IdVehiculo
WHERE v.KmRecorridos IS NOT NULL
  AND v.KmRecorridos > 0
  AND e.Desviacion > 0
  AND e.TotalViajes >= 5   -- mínimo de datos para que el análisis sea útil
  AND CAST(v.KmRecorridos AS FLOAT) > e.Promedio + 2 * e.Desviacion;
GO


/* =====================================================================
   FIN DEL PARCHE
   Objetos creados:
     Tablas  : TBL_TRUCK_TIPOS_MANTENIMIENTO
               TBL_TRUCK_PROGRAMAS_MANTENIMIENTO
               TBL_TRUCK_MANTENIMIENTOS
     Vistas  : VW_TRUCK_VIAJES
               VW_TRUCK_RENDIMIENTO
               VW_TRUCK_ALERTAS_MANTENIMIENTO
               VW_TRUCK_ALERTAS_KM_ANOMALO
   ===================================================================== */
PRINT '=== Parche ROCLAND TRUCK Mantenimiento v2.0 ejecutado correctamente. ===';

-- =======================================================================

-- Aplicado en dev rocland y en rocland el 25 - 06 - 2026
EXEC sp_rename 'TBL_TRUCK_TIPOS_MANTENIMIENTO', 'TBL_ROCLAND_TRUCK_TIPOS_MANTENIMIENTO'
EXEC sp_rename 'TBL_TRUCK_PROGRAMAS_MANTENIMIENTO', 'TBL_ROCLAND_TRUCK_PROGRAMAS_MANTENIMIENTO'
EXEC sp_rename 'TBL_TRUCK_MANTENIMIENTOS', 'TBL_ROCLAND_TRUCK_MANTENIMIENTOS'