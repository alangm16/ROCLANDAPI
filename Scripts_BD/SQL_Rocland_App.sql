-- =============================================
-- SISTEMA DE RONDINES DE SEGURIDAD
-- Script v3.0 
-- =============================================

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_USUARIOS
-- Guardias y supervisores del sistema.
-- Rol 0 = Guardia, 1 = Supervisor
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_USUARIOS (
    ID          INT           IDENTITY(1,1) PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Usuario     NVARCHAR(50)  NOT NULL UNIQUE,
    Contrasena  NVARCHAR(255) NOT NULL,       -- Hash bcrypt/SHA256
    QRCode      NVARCHAR(255) NULL UNIQUE,            -- Código único para login por QR
    Rol         INT           NOT NULL DEFAULT 0,  -- 0 = Guardia, 1 = Supervisor
    FechaCreacion DATETIME    NOT NULL DEFAULT GETDATE(),
    Activo      BIT           NOT NULL DEFAULT 1
);
GO

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_TURNOS
-- Representa un turno de trabajo de un guardia.
-- Siempre asociado a un guardia
--
-- Ejemplo de turnos:
--   Diurno:   07:00 – 19:00
--   Nocturno: 19:00 – 07:00 (del siguiente día)
--
-- NOTA: Fecha es el día en que INICIA el turno.
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_TURNOS (
    ID            INT  IDENTITY(1,1) PRIMARY KEY,
    Fecha         DATE NOT NULL,                        -- Día de inicio del turno
    HoraInicio    TIME NOT NULL DEFAULT '19:00',
    HoraFin       TIME NOT NULL DEFAULT '07:00',
    GuardiaID     INT  NOT NULL,
    Estado        TINYINT NOT NULL DEFAULT 0, -- 0 = Programado / Pendiente, 1 = En progreso / Activo, 2 = Finalizado / Terminado 
    CONSTRAINT FK_Turnos_Guardia     FOREIGN KEY (GuardiaID)    REFERENCES TBL_ROCLAND_SECURITY_USUARIOS(ID),
    CONSTRAINT CHK_EstadoTurno CHECK (Estado IN (0, 1, 2))
);
GO

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_PUNTOSCONTROL
-- Los 20 puntos QR físicos del CEDIS.
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_PUNTOSCONTROL (
    ID      INT           IDENTITY(1,1) PRIMARY KEY,
    Nombre  NVARCHAR(100) NOT NULL,
    QRCode  NVARCHAR(255) NOT NULL UNIQUE,   -- Valor único del código QR
    Orden   INT           NOT NULL,            -- Orden obligatorio
    Latitud FLOAT         NOT NULL DEFAULT 0,
    Longitud FLOAT        NOT NULL DEFAULT 0
);
GO

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_RONDINES
-- Cada rondín es una vuelta programada dentro
-- de un turno. Por turno nocturno (19:00–07:00)
-- se generan 6 rondines en estos horarios:
--   20:00 / 22:00 / 00:00 / 02:00 / 04:00 / 6:00
--
-- Estado:
--   0 = Pendiente   (aún no iniciado)
--   1 = En progreso (iniciado, no finalizado)
--   2 = Completado  (todos los puntos visitados)
--   3 = Incompleto  (finalizado con puntos sin visitar)
--   4 = Con incidencia (completado pero hay incidencias)
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_RONDINES (
    ID                INT      IDENTITY(1,1) PRIMARY KEY,
    TurnoID           INT      NOT NULL,
    GuardiaID         INT      NOT NULL,                  -- Desnormalizado para consultas rápidas
    HoraProgramada    DATETIME NOT NULL,                  -- Fecha+hora exacta programada
    HoraInicio        DATETIME NULL,                      -- Cuando el guardia presionó "Iniciar"
    HoraFin           DATETIME NULL,                      -- Cuando presionó "Finalizar"
    Estado            INT      NOT NULL DEFAULT 0,
    Sincronizado      BIT      NOT NULL DEFAULT 0,
    FechaModificacion DATETIME NOT NULL DEFAULT GETDATE()
    CONSTRAINT FK_Rondines_Turno   FOREIGN KEY (TurnoID)   REFERENCES TBL_ROCLAND_SECURITY_TURNOS(ID),
    CONSTRAINT FK_Rondines_Guardia FOREIGN KEY (GuardiaID) REFERENCES TBL_ROCLAND_SECURITY_USUARIOS(ID)
);
GO

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_RONDINESPUNTOS
-- Registro de cada punto QR visitado (o no)
-- durante un rondín específico.
--
-- Estado:
--   0 = Pendiente   (no escaneado aún)
--   1 = Visitado    (escaneado correctamente)
--   2 = Omitido     (rondín finalizado sin escanear)
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_RONDINESPUNTOS (
    ID                INT      IDENTITY(1,1) PRIMARY KEY,
    RondinID          INT      NOT NULL,
    PuntoID           INT      NOT NULL,
    HoraVisita        DATETIME NULL,                   -- NULL si no fue visitado
    Estado            INT      NOT NULL DEFAULT 0,
    LatitudG          FLOAT    NULL,
    LongitudG         FLOAT    NULL,
    FotoPath          VARBINARY(MAX) NULL,
    Sincronizado      BIT      NOT NULL DEFAULT 0,
    FechaModificacion DATETIME NOT NULL DEFAULT GETDATE()
    CONSTRAINT FK_RP_Rondin FOREIGN KEY (RondinID) REFERENCES TBL_ROCLAND_SECURITY_RONDINES(ID),
    CONSTRAINT FK_RP_Punto  FOREIGN KEY (PuntoID)  REFERENCES TBL_ROCLAND_SECURITY_PUNTOSCONTROL(ID),
    CONSTRAINT UQ_RP_RondinPunto UNIQUE (RondinID, PuntoID)  
);
GO

-- =============================================
-- TABLA: TBL_ROCLAND_SECURITY_INCIDENCIAS
-- Reporte de problemas. Puede originarse:
--   a) Al escanear un punto QR (PuntoID conocido)
--   b) Fuera de un rondín activo (RondinID NULL)
--   c) En un pasillo, sin punto QR (PuntoID NULL)
--
-- La incidencia PERSISTE entre rondines y turnos
-- hasta ser marcada como resuelta.
--
-- Estado:
--   0 = Abierta
--   1 = Resuelta
-- =============================================
CREATE TABLE TBL_ROCLAND_SECURITY_INCIDENCIAS (
    ID                  INT           IDENTITY(1,1) PRIMARY KEY,
    TurnoID             INT           NOT NULL,          -- Turno en que se reportó
    RondinID            INT           NULL,               -- NULL si se reportó fuera de rondín
    PuntoID             INT           NULL,               -- NULL si es incidencia general
    GuardiaReportaID    INT           NOT NULL,           -- Quién la reportó
    Descripcion         NVARCHAR(500) NOT NULL,
    FotoPath            VARBINARY(max) NULL,               -- Ruta/URL de foto adjunta (opcional)
    FechaReporte        DATETIME      NOT NULL DEFAULT GETDATE(),
    Estado              INT           NOT NULL DEFAULT 0, -- 0 = Abierta, 1 = Resuelta
    SupervisorResuelveID INT          NULL,               -- Quién la marcó resuelta
    FechaResolucion     DATETIME      NULL,
    NotaResolucion      NVARCHAR(500) NULL,
    TurnoResolucionID   INT           NULL,               
    Sincronizado        BIT      NOT NULL DEFAULT 0,
    FechaModificacion   DATETIME NOT NULL DEFAULT GETDATE()
    CONSTRAINT FK_Inc_Turno          FOREIGN KEY (TurnoID)             REFERENCES TBL_ROCLAND_SECURITY_TURNOS(ID),
    CONSTRAINT FK_Inc_Rondin         FOREIGN KEY (RondinID)            REFERENCES TBL_ROCLAND_SECURITY_RONDINES(ID),
    CONSTRAINT FK_Inc_Punto          FOREIGN KEY (PuntoID)             REFERENCES TBL_ROCLAND_SECURITY_PUNTOSCONTROL(ID),
    CONSTRAINT FK_Inc_Guardia        FOREIGN KEY (GuardiaReportaID)    REFERENCES TBL_ROCLAND_SECURITY_USUARIOS(ID),
    CONSTRAINT FK_Inc_Supervisor     FOREIGN KEY (SupervisorResuelveID) REFERENCES TBL_ROCLAND_SECURITY_USUARIOS(ID),
    CONSTRAINT FK_Inc_TurnoRes       FOREIGN KEY (TurnoResolucionID)   REFERENCES TBL_ROCLAND_SECURITY_TURNOS(ID)
);
GO

-- =============================================
-- ÍNDICES DE RENDIMIENTO
-- Para las consultas más frecuentes de la app.
-- =============================================

-- Historial del guardia por turno
CREATE INDEX IX_Rondines_GuardiaFecha
    ON TBL_ROCLAND_SECURITY_RONDINES (GuardiaID, HoraProgramada);

-- Rondines de un turno (panel supervisor)
CREATE INDEX IX_Rondines_Turno
    ON TBL_ROCLAND_SECURITY_RONDINES (TurnoID, Estado);

-- Puntos de un rondín en orden
CREATE INDEX IX_RP_RondinOrden
    ON TBL_ROCLAND_SECURITY_RONDINESPUNTOS (RondinID);

-- Incidencias abiertas (vista supervisor)
CREATE INDEX IX_Inc_Estado
    ON TBL_ROCLAND_SECURITY_INCIDENCIAS (Estado, FechaReporte);

-- Incidencias por turno
CREATE INDEX IX_Inc_Turno
    ON TBL_ROCLAND_SECURITY_INCIDENCIAS (TurnoID, Estado);

    -- Acelera todos los queries por fecha de turno (el más usado)
CREATE NONCLUSTERED INDEX IX_Turnos_Fecha
    ON TBL_ROCLAND_SECURITY_TURNOS (Fecha)
    INCLUDE (GuardiaID, HoraInicio, HoraFin);

-- Acelera subqueries y JOINs de puntos por rondín
CREATE NONCLUSTERED INDEX IX_RondinesPuntos_RondinID_Estado
    ON TBL_ROCLAND_SECURITY_RONDINESPUNTOS (RondinID, Estado);

-- Acelera queries de incidencias por turno y por rondín
CREATE NONCLUSTERED INDEX IX_Incidencias_TurnoID
    ON TBL_ROCLAND_SECURITY_INCIDENCIAS (TurnoID)
    INCLUDE (RondinID, Estado, FechaReporte);

CREATE NONCLUSTERED INDEX IX_Incidencias_RondinID
    ON TBL_ROCLAND_SECURITY_INCIDENCIAS (RondinID)
    INCLUDE (Estado, FechaReporte);

-- Acelera la búsqueda de usuarios (AdminUsuarios)
CREATE NONCLUSTERED INDEX IX_Usuarios_Activo_Rol
    ON TBL_ROCLAND_SECURITY_USUARIOS (Activo, Rol)
    INCLUDE (Nombre, Usuario);

-- =============================================
-- VISTA: v_HistorialRondines
-- Vista para el supervisor. Muestra todos los
-- rondines con sus datos clave para historial.
-- =============================================
CREATE VIEW v_HistorialRondines AS
SELECT
    r.ID                                        AS RondinID,
    t.Fecha                                     AS FechaTurno,
    r.HoraProgramada,
    r.HoraInicio,
    r.HoraFin,
    CASE
        WHEN r.HoraInicio IS NOT NULL AND r.HoraFin IS NOT NULL
        THEN DATEDIFF(MINUTE, r.HoraInicio, r.HoraFin)
        ELSE NULL
    END                                         AS DuracionMinutos,
    ug.Nombre                                   AS NombreGuardia,
    ug.Usuario                                  AS UsuarioGuardia,
    r.Estado                                    AS EstadoRondin,
    CASE r.Estado
        WHEN 0 THEN 'Pendiente'
        WHEN 1 THEN 'En progreso'
        WHEN 2 THEN 'Completado'
        WHEN 3 THEN 'Incompleto'
        WHEN 4 THEN 'Con incidencia'
        ELSE 'Desconocido'
    END                                         AS DescripcionEstado,
    -- Puntos completados vs total
    (SELECT COUNT(*) FROM TBL_ROCLAND_SECURITY_RONDINESPUNTOS rp
     WHERE rp.RondinID = r.ID AND rp.Estado = 1) AS PuntosVisitados,
    (SELECT COUNT(*) FROM TBL_ROCLAND_SECURITY_RONDINESPUNTOS rp
     WHERE rp.RondinID = r.ID)                  AS PuntosTotal,
    -- ¿Tiene incidencias?
    (SELECT COUNT(*) FROM TBL_ROCLAND_SECURITY_INCIDENCIAS i
     WHERE i.RondinID = r.ID)                   AS TotalIncidencias,
    (SELECT COUNT(*) FROM TBL_ROCLAND_SECURITY_INCIDENCIAS i
     WHERE i.RondinID = r.ID AND i.Estado = 0)  AS IncidenciasAbiertas
FROM TBL_ROCLAND_SECURITY_RONDINES r
INNER JOIN TBL_ROCLAND_SECURITY_TURNOS  t  ON r.TurnoID   = t.ID
INNER JOIN TBL_ROCLAND_SECURITY_USUARIOS ug ON r.GuardiaID = ug.ID;
GO

-- =============================================
-- VISTA: v_IncidenciasAbiertas
-- Vista rápida para el supervisor de todo lo
-- que aún no se ha resuelto.
-- =============================================
CREATE VIEW v_IncidenciasAbiertas AS
SELECT
    i.ID                    AS IncidenciaID,
    t.Fecha                 AS FechaTurno,
    i.FechaReporte,
    ug.Nombre               AS GuardiaReporta,
    pc.Nombre               AS PuntoControl,
    pc.Orden                AS OrdenPunto,
    i.Descripcion,
    i.FotoPath,
    -- Días abierta
    DATEDIFF(DAY, i.FechaReporte, GETDATE()) AS DiasAbierta
FROM TBL_ROCLAND_SECURITY_INCIDENCIAS i
INNER JOIN TBL_ROCLAND_SECURITY_TURNOS      t  ON i.TurnoID          = t.ID
INNER JOIN TBL_ROCLAND_SECURITY_USUARIOS    ug ON i.GuardiaReportaID = ug.ID
LEFT  JOIN TBL_ROCLAND_SECURITY_PUNTOSCONTROL pc ON i.PuntoID        = pc.ID
WHERE i.Estado = 0;
GO

-- =============================================
-- SCRIPT: sp_GenerarRondinesTurno 
-- 
-- Genera los 20 puntos.
-- =============================================

IF OBJECT_ID('sp_GenerarRondinesTurno', 'P') IS NOT NULL
    DROP PROCEDURE sp_GenerarRondinesTurno;
GO

CREATE PROCEDURE sp_GenerarRondinesTurno
    @TurnoID   INT,
    @Fecha     DATE,     -- Fecha de INICIO del turno (ej. sábado)
    @GuardiaID INT
AS
BEGIN
    SET NOCOUNT ON;

    -- ─────────────────────────────────────────────────────────────────
    -- Validación: el turno debe existir y pertenecer al guardia indicado
    -- ─────────────────────────────────────────────────────────────────
    IF NOT EXISTS (
        SELECT 1 FROM TBL_ROCLAND_SECURITY_TURNOS
        WHERE ID = @TurnoID AND GuardiaID = @GuardiaID
    )
    BEGIN
        RAISERROR('Turno no encontrado o no pertenece al guardia indicado.', 16, 1);
        RETURN;
    END;

    -- ─────────────────────────────────────────────────────────────────
    -- Validación: no generar rondines si ya existen para este turno
    -- (protección contra doble llamada)
    -- ─────────────────────────────────────────────────────────────────
    IF EXISTS (
        SELECT 1 FROM TBL_ROCLAND_SECURITY_RONDINES WHERE TurnoID = @TurnoID
    )
    BEGIN
        -- Ya existen rondines; no duplicar. Salir silenciosamente.
        RETURN;
    END;

    DECLARE @HorariosTurno TABLE (HoraProg DATETIME);

    -- ─────────────────────────────────────────────────────────────────
    -- 6 rondines nocturnos (19:00–07:00), cruzando la medianoche.
    -- Los primeros 2 son el mismo día de @Fecha.
    -- Los últimos 4 son el día siguiente (DATEADD DAY 1).
    --
    -- Horario:  20:00 / 22:00 / 00:00 / 02:00 / 04:00 / 06:00
    -- ─────────────────────────────────────────────────────────────────
    INSERT INTO @HorariosTurno (HoraProg) VALUES
        (DATEADD(HOUR, 20, CAST(@Fecha AS DATETIME))),                      -- 20:00 mismo día
        (DATEADD(HOUR, 22, CAST(@Fecha AS DATETIME))),                      -- 22:00 mismo día
        (DATEADD(HOUR,  0, DATEADD(DAY, 1, CAST(@Fecha AS DATETIME)))),     -- 00:00 día siguiente
        (DATEADD(HOUR,  2, DATEADD(DAY, 1, CAST(@Fecha AS DATETIME)))),     -- 02:00 día siguiente
        (DATEADD(HOUR,  4, DATEADD(DAY, 1, CAST(@Fecha AS DATETIME)))),     -- 04:00 día siguiente
        (DATEADD(HOUR,  6, DATEADD(DAY, 1, CAST(@Fecha AS DATETIME))));     -- 06:00 día siguiente

    DECLARE @HoraProg DATETIME;
    DECLARE @RondinID INT;

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT HoraProg FROM @HorariosTurno ORDER BY HoraProg;

    OPEN cur;
    FETCH NEXT FROM cur INTO @HoraProg;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Crear el rondín en Estado=0 (Pendiente)
        INSERT INTO TBL_ROCLAND_SECURITY_RONDINES
            (TurnoID, GuardiaID, HoraProgramada, Estado, FechaModificacion)
        VALUES
            (@TurnoID, @GuardiaID, @HoraProg, 0, GETDATE());

        SET @RondinID = SCOPE_IDENTITY();

        -- Generar los 20 puntos en estado Pendiente (0)
        -- INSERT...SELECT es más eficiente que un cursor anidado
        INSERT INTO TBL_ROCLAND_SECURITY_RONDINESPUNTOS
            (RondinID, PuntoID, Estado, FechaModificacion)
        SELECT @RondinID, ID, 0, GETDATE()
        FROM TBL_ROCLAND_SECURITY_PUNTOSCONTROL
        ORDER BY Orden;

        FETCH NEXT FROM cur INTO @HoraProg;
    END

    CLOSE cur;
    DEALLOCATE cur;
END;
GO



-- =============================================
-- SCRIPT: sp_GenerarRondinesTurno 
-- 
-- Genera los 20 puntos.
-- =============================================

--IF OBJECT_ID('sp_GenerarRondinesTurno', 'P') IS NOT NULL
--    DROP PROCEDURE sp_GenerarRondinesTurno;
--GO

--CREATE PROCEDURE sp_GenerarRondinesTurno
--    @TurnoID   INT,
--    @Fecha     DATE,     -- Fecha de INICIO del turno (ej. sábado)
--    @GuardiaID INT
--AS
--BEGIN
--    SET NOCOUNT ON;

--    -- ─────────────────────────────────────────────────────────────────
--    -- Validación: el turno debe existir y pertenecer al guardia indicado
--    -- ─────────────────────────────────────────────────────────────────
--    IF NOT EXISTS (
--        SELECT 1 FROM TBL_ROCLAND_SECURITY_TURNOS
--        WHERE ID = @TurnoID AND GuardiaID = @GuardiaID
--    )
--    BEGIN
--        RAISERROR('Turno no encontrado o no pertenece al guardia indicado.', 16, 1);
--        RETURN;
--    END;

--    -- ─────────────────────────────────────────────────────────────────
--    -- Validación: no generar rondines si ya existen para este turno
--    -- (protección contra doble llamada)
--    -- ─────────────────────────────────────────────────────────────────
--    IF EXISTS (
--        SELECT 1 FROM TBL_ROCLAND_SECURITY_RONDINES WHERE TurnoID = @TurnoID
--    )
--    BEGIN
--        -- Ya existen rondines; no duplicar. Salir silenciosamente.
--        RETURN;
--    END;

--    DECLARE @HorariosTurno TABLE (HoraProg DATETIME);

--     -- 3 rondines de simulación: 15:35 / 15:45 / 15:55
--    INSERT INTO @HorariosTurno (HoraProg) VALUES
--        (DATEADD(HOUR, 15, DATEADD(MINUTE, 35, CAST(@Fecha AS DATETIME)))),
--        (DATEADD(HOUR, 15, DATEADD(MINUTE, 45, CAST(@Fecha AS DATETIME)))),
--        (DATEADD(HOUR, 15, DATEADD(MINUTE, 55, CAST(@Fecha AS DATETIME))));

--    DECLARE @HoraProg DATETIME;
--    DECLARE @RondinID INT;

--    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
--        SELECT HoraProg FROM @HorariosTurno ORDER BY HoraProg;

--    OPEN cur;
--    FETCH NEXT FROM cur INTO @HoraProg;

--    WHILE @@FETCH_STATUS = 0
--    BEGIN
--        -- Crear el rondín en Estado=0 (Pendiente)
--        INSERT INTO TBL_ROCLAND_SECURITY_RONDINES
--            (TurnoID, GuardiaID, HoraProgramada, Estado, FechaModificacion)
--        VALUES
--            (@TurnoID, @GuardiaID, @HoraProg, 0, GETDATE());

--        SET @RondinID = SCOPE_IDENTITY();

--        -- Generar los 20 puntos en estado Pendiente (0)
--        -- INSERT...SELECT es más eficiente que un cursor anidado
--        INSERT INTO TBL_ROCLAND_SECURITY_RONDINESPUNTOS
--            (RondinID, PuntoID, Estado, FechaModificacion)
--        SELECT @RondinID, ID, 0, GETDATE()
--        FROM TBL_ROCLAND_SECURITY_PUNTOSCONTROL
--        ORDER BY Orden;

--        FETCH NEXT FROM cur INTO @HoraProg;
--    END

--    CLOSE cur;
--    DEALLOCATE cur;
--END;
--GO

-- =============================================
-- FIN DEL SCRIPT
-- Versión: 3.0
-- Tablas:   TBL_ROCLAND_SECURITY_USUARIOS, 
--           TBL_ROCLAND_SECURITY_TURNOS,
--           TBL_ROCLAND_SECURITY_PUNTOSCONTROL,
--           TBL_ROCLAND_SECURITY_RONDINES,
--           TBL_ROCLAND_SECURITY_RONDINESPUNTOS,
--           TBL_ROCLAND_SECURITY_INCIDENCIAS 
-- Vistas:   v_HistorialRondines,
--           v_IncidenciasAbiertas
-- Procedim: sp_GenerarRondinesTurno
-- =============================================

------------------------------------------------
-- SELECTS 
------------------------------------------------

select * from TBL_ROCLAND_SECURITY_USUARIOS
select * from TBL_ROCLAND_SECURITY_TURNOS
select * from TBL_ROCLAND_SECURITY_PUNTOSCONTROL
select * from TBL_ROCLAND_SECURITY_RONDINES
select * from TBL_ROCLAND_SECURITY_RONDINESPUNTOS
select * from TBL_ROCLAND_SECURITY_INCIDENCIAS

--update TBL_ROCLAND_SECURITY_TURNOS
--set HoraFin = '10:45:00.0000000'
--where id = 1

--update TBL_ROCLAND_SECURITY_TURNOS
--set estado = 2
--where id = 2

--update TBL_ROCLAND_SECURITY_RONDINES
--set estado = 0
--where id in (3,4,5,6)

--SELECT

--    DATALENGTH(FotoPath) AS TamañoEnBytes,
--    CAST(DATALENGTH(FotoPath) / 1024.0 / 1024.0 AS DECIMAL(10,2)) AS TamañoEnMB
--FROM
--    TBL_ROCLAND_SECURITY_INCIDENCIAS
--WHERE
--    FotoPath IS NOT NULL;

--delete from TBL_ROCLAND_SECURITY_TURNOS
--delete from TBL_ROCLAND_SECURITY_RONDINES
--delete from TBL_ROCLAND_SECURITY_RONDINESPUNTOS
--delete from TBL_ROCLAND_SECURITY_INCIDENCIAS

-- =============================================
-- VERIFICACIÓN: ejecutar después del script
-- para confirmar que el SP quedó correctamente.
-- Debe mostrar 1 fila con name = 'sp_GenerarRondinesTurno'
-- =============================================
SELECT name, create_date, modify_date
FROM sys.objects
WHERE name = 'sp_GenerarRondinesTurno' AND type = 'P';

------------------------------------------------
-- INSERTS
------------------------------------------------
---- Crear hash de ejemplo con HASHBYTES('SHA2_256', 'contraseña')
INSERT INTO TBL_ROCLAND_SECURITY_USUARIOS (Nombre, Usuario, Contrasena, QRCode, Rol)
VALUES
('Isaac Reyes', 'iReyes', CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256','01010101'), 2), 'iReyes01', 1),
('Alan Gómez', 'alangm16', CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256','8427bc7e6e'), 2), 'alangm16', 1),
('Jesus Santos Cordoba Hidrogo', 'jsantos', CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256','88888888'), 2), 'jsantos8', 0),
('J. Cruz Martinez Ocon', 'jcruz', CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256','11111111'), 2), 'jcruz1', 0)
GO

INSERT INTO TBL_ROCLAND_SECURITY_PUNTOSCONTROL (Nombre, QRCode, Orden, Latitud, Longitud)
VALUES
('Puerta Peatonal Principal', 'PUERTA PEATONAL PRINCIPAL', 1, 25.5441705, -103.3749841),
('Acceso Estacionamiento Oficinas', 'ACCESO ESTACIONAMIENTO OFICINAS', 2, 25.5441705, -103.3749841),
('Acceso Estacionamiento Cedis', 'ACCESO ESTACIONAMIENTO CEDIS', 3, 25.5441705, -103.3749841),
('Pasillo Lateral Oficinas', 'PASILLO LATERAL OFICINAS', 4, 25.5443657, -103.37485),
('Puerta Principal Oficinas', 'PUERTA PRINCIPAL OFICINAS', 5, 25.544325, -103.3749162),
('Puerta Principal Cedis', 'PUERTA PRINCIPAL CEDIS', 6, 25.544325, -103.3749162),
('Cortina CEDIS 1', 'CORTINA CEDIS 1', 7, 25.544325, -103.3749162),
('Cortina CEDIS 2', 'CORTINA CEDIS 2', 8, 25.544325, -103.3749162),
('Cortina CEDIS 3', 'CORTINA CEDIS 3', 9, 25.544325, -103.3749162),
('Cortina CEDIS 4', 'CORTINA CEDIS 4', 10, 25.544325, -103.3749162),
('Cortina CEDIS 5', 'CORTINA CEDIS 5', 11, 25.544325, -103.3749162),
('Cortina CEDIS 6', 'CORTINA CEDIS 6', 12, 25.544325, -103.3749162),
('Cortina CEDIS 7', 'CORTINA CEDIS 7', 13, 25.544325, -103.3749162),
('Cortina CEDIS 8', 'CORTINA CEDIS 8', 14, 25.544325, -103.3749162),
('Cortina CEDIS 9', 'CORTINA CEDIS 9', 15, 25.544325, -103.3749162),
('Puerta Emergencia CEDIS 2', 'PUERTA DE EMERGENCIA CEDIS 2', 16, 25.544325, -103.3749162),
('Cortina Taller', 'CORTINA TALLER', 17, 25.544325, -103.3749162),
('Puerta Taller', 'PUERTA TALLER', 18, 25.544325, -103.3749162),
('Puerta Estancia', 'PUERTA ESTANCIA', 19, 25.544325, -103.3749162),
('Patio CEDIS', 'PATIO CEDIS', 20, 25.544325, -103.3749162)
GO


---- =============================================
---- 1. Eliminar PROCEDIMIENTOS
---- =============================================
IF OBJECT_ID('sp_GenerarRondinesTurno', 'P') IS NOT NULL
    DROP PROCEDURE sp_GenerarRondinesTurno;
GO

---- =============================================
---- 2. Eliminar VISTAS
---- =============================================
IF OBJECT_ID('v_HistorialRondines', 'V') IS NOT NULL
    DROP VIEW v_HistorialRondines;
GO

IF OBJECT_ID('v_IncidenciasAbiertas', 'V') IS NOT NULL
    DROP VIEW v_IncidenciasAbiertas;
GO

---- =============================================
---- 3. Eliminar TABLAS (ordenando por dependencias)
---- Primero eliminar tablas que dependen de otras
---- =============================================
IF OBJECT_ID('TBL_ROCLAND_SECURITY_INCIDENCIAS', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_INCIDENCIAS;
GO

IF OBJECT_ID('TBL_ROCLAND_SECURITY_RONDINESPUNTOS', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_RONDINESPUNTOS;
GO

IF OBJECT_ID('TBL_ROCLAND_SECURITY_RONDINES', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_RONDINES;
GO

IF OBJECT_ID('TBL_ROCLAND_SECURITY_PUNTOSCONTROL', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_PUNTOSCONTROL;
GO

IF OBJECT_ID('TBL_ROCLAND_SECURITY_TURNOS', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_TURNOS;
GO

IF OBJECT_ID('TBL_ROCLAND_SECURITY_USUARIOS', 'U') IS NOT NULL
    DROP TABLE TBL_ROCLAND_SECURITY_USUARIOS;
GO