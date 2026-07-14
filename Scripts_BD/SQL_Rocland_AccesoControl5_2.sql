/* =====================================================================
   ROCLAND — ACCESO CONTROL
   ===================================================================== */

/* =====================================================================
   TABLAS CATÁLOGO
   ===================================================================== */

-- Tipos de identificación
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_TIPODEIDENTIFICACION') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_TIPODEIDENTIFICACION (
        Id     INT           IDENTITY PRIMARY KEY,
        Nombre NVARCHAR(60)  NOT NULL UNIQUE,
        Activo BIT           NOT NULL DEFAULT 1
    );
    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_TIPODEIDENTIFICACION (Nombre)
    VALUES ('INE / IFE'),('Pasaporte'),('Licencia de Conducir'),
           ('Credencial de Trabajo'),('Otro');
    PRINT 'TBL_ROCLAND_ACCESOCONTROL_TIPODEIDENTIFICACION creada.';
END
GO

-- Áreas
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_AREAS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_AREAS (
        Id                INT           IDENTITY PRIMARY KEY,
        Nombre            NVARCHAR(100) NOT NULL UNIQUE,
        Activo            BIT           NOT NULL DEFAULT 1,
        FechaCreacion     DATETIME2     NOT NULL DEFAULT GETDATE(),
        FechaModificacion DATETIME2     NULL,
        CreadoPor         INT           NULL,   -- SuperAdminUsuarioId
        ModificadoPor     INT           NULL
    );
    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_AREAS (Nombre)
    VALUES ('Gerencia de almacén'),('Gerencia de compras'),('Contabilidad'),
           ('Cuentas por pagar'),('Recursos humanos'),('Compras'),
           ('Contraloría'),('TI / Sistemas'),('Dirección'),('Ventas'),('Almacén');
    PRINT 'TBL_ROCLAND_ACCESOCONTROL_AREAS creada.';
END
GO

-- Motivos de visita
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA (
        Id     INT           IDENTITY PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL UNIQUE,
        Activo BIT           NOT NULL DEFAULT 1
    );
    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA (Nombre)
    VALUES ('Cita programada'),('Cliente entrega de mercancía'),
           ('Proveedor entrega de mercancía'),('Entrevista RH'),
           ('Visita Personal'),('Servicio / Mantenimiento'),
           ('Reunión de trabajo'),('Otro');
    PRINT 'TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA creada.';
END
GO

/* =====================================================================
   GAFETES
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_GAFETES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_GAFETES (
        Id                INT           IDENTITY PRIMARY KEY,
        Codigo            NVARCHAR(20)  NOT NULL UNIQUE,
        Estado            NVARCHAR(20)  NOT NULL DEFAULT 'Libre'
                          CHECK (Estado IN ('Libre','En uso','Bloqueado')),
        Activo            BIT           NOT NULL DEFAULT 1,
        FechaCreacion     DATETIME2     NOT NULL DEFAULT GETDATE(),
        FechaModificacion DATETIME2     NULL,
        CreadoPor         INT           NULL,
        ModificadoPor     INT           NULL
    );

    CREATE INDEX IX_AC_GAFETES_ESTADO
    ON TBL_ROCLAND_ACCESOCONTROL_GAFETES (Estado) WHERE Activo = 1;

    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_GAFETES (Codigo)
    VALUES ('G001'),('G002'),('G003'),('G004'),('G005'),('G006'),
    ('G007'),('G008'),('G009'),('G010'),('G011'),('G012'),
    ('G013'),('G014'),('G015'),('G016'),('G017'),('G018'),('G019'),('G020');

    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_GAFETES (Codigo)
    VALUES ('M001'), ('M002'), ('M003'), ('M004'), ('M005'),  ('M006'),
           ('M007'), ('M008');

    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_GAFETES (Codigo)
    VALUES ('E001'), ('E002'), ('E003'), ('E004'), ('E005'),  ('E006'),
           ('E007'), ('E008');

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_GAFETES creada.';
END
GO

/* =====================================================================
   PERSONAS (visitantes y proveedores)
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_PERSONAS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_PERSONAS (
        Id                   INT           IDENTITY PRIMARY KEY,
        Nombre               NVARCHAR(150) NOT NULL,
        TipoIdentificacionId INT           NOT NULL,
        NumeroIdentificacion NVARCHAR(60)  NOT NULL,
        Empresa              NVARCHAR(150) NULL,
        Telefono             NVARCHAR(20)  NULL,
        Email                NVARCHAR(100) NULL,
        FechaRegistro        DATETIME2     NOT NULL DEFAULT GETDATE(),
        FechaUltimaVisita    DATETIME2     NULL,
        TotalVisitas         INT           NOT NULL DEFAULT 0,
        Activo               BIT           NOT NULL DEFAULT 1,
        FechaCreacion        DATETIME2     NOT NULL DEFAULT GETDATE(),
        FechaModificacion    DATETIME2     NULL,
        CreadoPor            INT           NULL,
        ModificadoPor        INT           NULL,
        CONSTRAINT UQ_AC_PERSONA_TIPO_NUMERO UNIQUE (TipoIdentificacionId, NumeroIdentificacion),
        FOREIGN KEY (TipoIdentificacionId)
            REFERENCES TBL_ROCLAND_ACCESOCONTROL_TIPODEIDENTIFICACION(Id)
    );

    CREATE INDEX IX_AC_PERSONAS_NUMID
    ON TBL_ROCLAND_ACCESOCONTROL_PERSONAS (NumeroIdentificacion);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_PERSONAS creada.';
END
GO

ALTER TABLE TBL_ROCLAND_ACCESOCONTROL_PERSONAS
ADD FechaCreacion DATETIME2 NOT NULL DEFAULT GETDATE();

/* =====================================================================
   PERFILES (extiende datos operativos del usuario en este proyecto)
   ─ SuperAdminUsuarioId: referencia al usuario en SA.
   ─ DeviceToken / FcmToken eliminados → viven en SA_TOKENS_DISPOSITIVO.
   ─ El rol del usuario (Guardia, Supervisor…) vive en SA_PROYECTO_USUARIO_ROL.
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_PERFILES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_PERFILES (
        Id                  INT           IDENTITY PRIMARY KEY,
        SuperAdminUsuarioId INT           NOT NULL UNIQUE,   -- FK lógica a SA_USUARIOS
        NombreCompleto      NVARCHAR(150) NOT NULL,
        NumeroEmpleado      NVARCHAR(30)  NULL,
        Turno               NVARCHAR(20)  NULL
                            CHECK (Turno IS NULL OR Turno IN ('Matutino','Vespertino','Nocturno','Mixto')),
        Activo              BIT           NOT NULL DEFAULT 1,
        FechaCreacion       DATETIME2     NOT NULL DEFAULT GETDATE(),
        FechaModificacion   DATETIME2     NULL,
        CreadoPor           INT           NULL,
        ModificadoPor       INT           NULL
        -- FK a SA_USUARIOS se mantiene como referencia lógica:
        -- la integridad real la garantiza la aplicación, ya que ambas
        -- tablas pueden estar en BDs distintas. Si están en la misma
        -- instancia descomenta la siguiente línea:
         FOREIGN KEY (SuperAdminUsuarioId) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );

    CREATE INDEX IX_AC_PERFILES_SUPERADMIN
    ON TBL_ROCLAND_ACCESOCONTROL_PERFILES (SuperAdminUsuarioId);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_PERFILES creada.';
END
GO

Insert into TBL_ROCLAND_ACCESOCONTROL_PERFILES (SuperAdminUsuarioId, NombreCompleto, NumeroEmpleado, Turno, Activo, CreadoPor)
values (1, 'Administrador Sistema', null, null, 1, 1);

/* =====================================================================
   TRIGGER — Sincronización de NombreCompleto desde SuperAdmin
   (aplica solo si ambas tablas están en la misma instancia)
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TRG_SUPERADMIN_SYNC_NOMBRECOMPLETO_PERFIL') AND type = N'TR')
EXEC('
CREATE TRIGGER TRG_SUPERADMIN_SYNC_NOMBRECOMPLETO_PERFIL
ON TBL_ROCLAND_SUPERADMIN_USUARIOS
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(NombreCompleto)
    BEGIN
        UPDATE p
        SET p.NombreCompleto    = i.NombreCompleto,
            p.FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_PERFILES p
        INNER JOIN inserted i ON p.SuperAdminUsuarioId = i.Id;
    END
END;
');
GO

/* =====================================================================
   REGISTRO DE VISITANTES
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES (
        Id                    INT           IDENTITY PRIMARY KEY,
        PersonaId             INT           NOT NULL,
        AreaId                INT           NOT NULL,
        MotivoId              INT           NOT NULL,
        FechaEntrada          DATETIME2     NOT NULL,
        HoraEntrada           AS CAST(FechaEntrada AS TIME) PERSISTED,
        FechaSalida           DATETIME2     NULL,
        HoraSalida            AS CAST(FechaSalida  AS TIME) PERSISTED,
        MinutosEstancia       AS DATEDIFF(MINUTE, FechaEntrada, FechaSalida) PERSISTED,
        GafeteId              INT           NULL,
        PerfilEntradaId       INT           NOT NULL,
        PerfilSalidaId        INT           NULL,
        EstadoAcceso          NVARCHAR(20)  NOT NULL DEFAULT 'Pendiente'
                              CHECK (EstadoAcceso IN ('Pendiente','Aprobado','Rechazado','Finalizado')),
        ConsentimientoFirmado BIT           NOT NULL DEFAULT 0,
        Observaciones         NVARCHAR(500) NULL,
        IPSolicitud           NVARCHAR(50)  NULL,
        FechaCreacion         DATETIME2     NOT NULL DEFAULT GETDATE(),
        CreadoPor             INT           NULL,    -- PerfilId del guardia

        FOREIGN KEY (PersonaId)       REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERSONAS(Id),
        FOREIGN KEY (AreaId)          REFERENCES TBL_ROCLAND_ACCESOCONTROL_AREAS(Id),
        FOREIGN KEY (MotivoId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA(Id),
        FOREIGN KEY (PerfilEntradaId) REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        FOREIGN KEY (PerfilSalidaId)  REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        FOREIGN KEY (GafeteId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_GAFETES(Id)
    );

    CREATE INDEX IX_AC_VISITANTES_FECHA   ON TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES (FechaEntrada);
    CREATE INDEX IX_AC_VISITANTES_PERSONA ON TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES (PersonaId);
    CREATE INDEX IX_AC_VISITANTES_ESTADO  ON TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES (EstadoAcceso);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES creada.';
END
GO

/* =====================================================================
   REGISTRO DE PROVEEDORES
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES (
        Id              INT           IDENTITY PRIMARY KEY,
        PersonaId       INT           NOT NULL,
        MotivoId        INT           NOT NULL,
        FechaEntrada    DATETIME2     NOT NULL,
        HoraEntrada     AS CAST(FechaEntrada AS TIME) PERSISTED,
        FechaSalida     DATETIME2     NULL,
        HoraSalida      AS CAST(FechaSalida  AS TIME) PERSISTED,
        MinutosEstancia AS DATEDIFF(MINUTE, FechaEntrada, FechaSalida) PERSISTED,
        UnidadPlacas          NVARCHAR(30)  NULL,          
        FacturaRemision       NVARCHAR(100) NULL,          
        GafeteId        INT           NULL,
        PerfilEntradaId INT           NOT NULL,
        PerfilSalidaId  INT           NULL,
        EstadoAcceso    NVARCHAR(20)  NOT NULL DEFAULT 'Pendiente'
                        CHECK (EstadoAcceso IN ('Pendiente','Aprobado','Rechazado','Finalizado')),
        ConsentimientoFirmado BIT           NOT NULL DEFAULT 0,
        Observaciones   NVARCHAR(500) NULL,
        IPSolicitud     NVARCHAR(50)  NULL,
        FechaCreacion   DATETIME2     NOT NULL DEFAULT GETDATE(),
        CreadoPor       INT           NULL,

        FOREIGN KEY (PersonaId)       REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERSONAS(Id),
        FOREIGN KEY (MotivoId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA(Id),
        FOREIGN KEY (PerfilEntradaId) REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        FOREIGN KEY (PerfilSalidaId)  REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        FOREIGN KEY (GafeteId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_GAFETES(Id)
    );

    CREATE INDEX IX_AC_PROVEEDORES_FECHA   ON TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES (FechaEntrada);
    CREATE INDEX IX_AC_PROVEEDORES_PERSONA ON TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES (PersonaId);
    CREATE INDEX IX_AC_PROVEEDORES_ESTADO  ON TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES (EstadoAcceso);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES creada.';
END
GO

/* =====================================================================
   TRIGGERS — Gestión de gafetes
   ===================================================================== */

-- Asignar gafete al insertar visitante
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROVISITANTES_ASIGNAR_GAFETE') AND type = N'TR')
EXEC('
CREATE TRIGGER TRG_AC_REGISTROVISITANTES_ASIGNAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE GafeteId IS NOT NULL)
    BEGIN
        IF EXISTS (
            SELECT 1 FROM inserted i
            INNER JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES g ON i.GafeteId = g.Id
            WHERE g.Estado <> ''Libre'' OR g.Activo = 0
        )
        BEGIN
            RAISERROR(''No se puede asignar un gafete que no está libre o está inactivo.'', 16, 1);
            ROLLBACK TRANSACTION; RETURN;
        END
        UPDATE g SET Estado = ''En uso'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id = i.GafeteId;
    END
END;
');
GO

-- Liberar gafete al registrar salida de visitante
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROVISITANTES_LIBERAR_GAFETE') AND type = N'TR')
EXEC('
CREATE TRIGGER TRG_AC_REGISTROVISITANTES_LIBERAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(FechaSalida)
    BEGIN
        UPDATE g SET Estado = ''Libre'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id = i.GafeteId
        INNER JOIN deleted   d ON i.Id = d.Id
        WHERE i.GafeteId IS NOT NULL
          AND d.FechaSalida IS NULL
          AND i.FechaSalida IS NOT NULL;
    END
END;
');
GO

-- Asignar gafete al insertar proveedor
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROPROVEEDORES_ASIGNAR_GAFETE') AND type = N'TR')
EXEC('
CREATE TRIGGER TRG_AC_REGISTROPROVEEDORES_ASIGNAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE GafeteId IS NOT NULL)
    BEGIN
        IF EXISTS (
            SELECT 1 FROM inserted i
            INNER JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES g ON i.GafeteId = g.Id
            WHERE g.Estado <> ''Libre'' OR g.Activo = 0
        )
        BEGIN
            RAISERROR(''No se puede asignar un gafete que no está libre o está inactivo.'', 16, 1);
            ROLLBACK TRANSACTION; RETURN;
        END
        UPDATE g SET Estado = ''En uso'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id = i.GafeteId;
    END
END;
');
GO

-- Liberar gafete al registrar salida de proveedor
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROPROVEEDORES_LIBERAR_GAFETE') AND type = N'TR')
EXEC('
CREATE TRIGGER TRG_AC_REGISTROPROVEEDORES_LIBERAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(FechaSalida)
    BEGIN
        UPDATE g SET Estado = ''Libre'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id = i.GafeteId
        INNER JOIN deleted   d ON i.Id = d.Id
        WHERE i.GafeteId IS NOT NULL
          AND d.FechaSalida IS NULL
          AND i.FechaSalida IS NOT NULL;
    END
END;
');
GO

/* =====================================================================
   SOLICITUDES PENDIENTES (SignalR / notificaciones en tiempo real)
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES (
        Id             INT          IDENTITY PRIMARY KEY,
        TipoRegistro   NVARCHAR(20) NOT NULL
                       CHECK (TipoRegistro IN ('Visitante','Proveedor')),
        RegistroId     INT          NOT NULL,
        PersonaId      INT          NOT NULL,
        FechaSolicitud DATETIME2    NOT NULL DEFAULT GETDATE(),
        Estado         NVARCHAR(20) NOT NULL DEFAULT 'Pendiente'
                       CHECK (Estado IN ('Pendiente','Aprobado','Rechazado')),
        PerfilId       INT          NULL,       -- Perfil que resolvió la solicitud

        FOREIGN KEY (PersonaId) REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERSONAS(Id),
        FOREIGN KEY (PerfilId)  REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id)
    );

    CREATE INDEX IX_AC_SOLICITUDES_ESTADO
    ON TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES (Estado);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES creada.';
END
GO

/* =====================================================================
   VISTAS DE BASE DE DATOS
   ===================================================================== */

-- Gafetes disponibles
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VW_ROCLAND_ACCESOCONTROL_GAFETES_DISPONIBLES') AND type = N'V')
EXEC('
CREATE VIEW VW_ROCLAND_ACCESOCONTROL_GAFETES_DISPONIBLES AS
SELECT Id, Codigo, FechaCreacion
FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES
WHERE Estado = ''Libre'' AND Activo = 1;
');
GO

-- Accesos del día (visitantes + proveedores unificados)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VW_ROCLAND_ACCESOCONTROL_ACCESOSHOY') AND type = N'V')
EXEC('
CREATE VIEW VW_ROCLAND_ACCESOCONTROL_ACCESOSHOY AS
SELECT
    ''Visitante''            AS Tipo,
    rv.Id,
    p.Nombre                 AS Visitante,
    p.NumeroIdentificacion,
    a.Nombre                 AS Area,
    m.Nombre                 AS Motivo,
    rv.FechaEntrada,
    rv.FechaSalida,
    rv.MinutosEstancia,
    rv.EstadoAcceso,
    gaf.Codigo               AS NumeroGafete,
    perf.NombreCompleto      AS Guardia,
    perf.SuperAdminUsuarioId AS GuardiaSuperAdminId
FROM TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES rv
JOIN TBL_ROCLAND_ACCESOCONTROL_PERSONAS     p    ON rv.PersonaId       = p.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_AREAS        a    ON rv.AreaId          = a.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA m    ON rv.MotivoId        = m.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_PERFILES     perf ON rv.PerfilEntradaId = perf.Id
LEFT JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES gaf  ON rv.GafeteId        = gaf.Id
WHERE CAST(rv.FechaEntrada AS DATE) = CAST(GETDATE() AS DATE)

UNION ALL

SELECT
    ''Proveedor'',
    rp.Id,
    p.Nombre,
    p.NumeroIdentificacion,
    p.Empresa,
    m.Nombre,
    rp.FechaEntrada,
    rp.FechaSalida,
    rp.MinutosEstancia,
    rp.EstadoAcceso,
    gaf.Codigo,
    perf.NombreCompleto,
    perf.SuperAdminUsuarioId
FROM TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES rp
JOIN TBL_ROCLAND_ACCESOCONTROL_PERSONAS     p    ON rp.PersonaId       = p.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA m    ON rp.MotivoId        = m.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_PERFILES     perf ON rp.PerfilEntradaId = perf.Id
LEFT JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES gaf  ON rp.GafeteId        = gaf.Id
WHERE CAST(rp.FechaEntrada AS DATE) = CAST(GETDATE() AS DATE);
');
GO

PRINT '=== Acceso Control v5.2 ejecutado correctamente. ===';

-- Agregado el 11 de marzo de 2026 unicamente en dev y prod el 17

ALTER TABLE TBL_ROCLAND_ACCESOCONTROL_PERSONAS
ADD
    FotoINE VARBINARY(MAX) NULL,
    FotoINEContentType NVARCHAR(50) NULL;

/* =====================================================================
   ROCLAND — ACCESO CONTROL YA AGREGADO EN DEV Y EN PROD
   Parche v5.3 — Incorporación de tipo "Colaborador"
   (Estibadores + Servicio / Mantenimiento)

   Orden de ejecución:
     1. MOTIVOVISITA     — columna TipoPersona + clasificación de datos
     2. REGISTROCOLABORADORES — tabla nueva + índices
     3. Triggers gafetes — Colaboradores
     4. SOLICITUDESPENDIENTES — ampliar CHECK a 'Colaborador'
     5. VW_ACCESOSHOY    — recrear con tercer UNION ALL
   ===================================================================== */


/* =====================================================================
   1. MOTIVOVISITA — Columna TipoPersona
   ===================================================================== */

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA')
      AND name      = N'TipoPersona'
)
BEGIN
    ALTER TABLE TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA
    ADD TipoPersona NVARCHAR(20) NULL
        CONSTRAINT CK_AC_MOTIVOVISITA_TIPOPERSONA
        CHECK (TipoPersona IN ('Visitante','Proveedor','Colaborador'));

    PRINT 'MOTIVOVISITA — columna TipoPersona agregada.';
END
GO

-- Clasificar registros ya existentes
UPDATE TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA
SET TipoPersona = CASE Nombre
    WHEN 'Cita programada'                THEN 'Visitante'
    WHEN 'Entrevista RH'                  THEN 'Visitante'
    WHEN 'Visita Personal'                THEN 'Visitante'
    WHEN 'Reunión de trabajo'             THEN 'Visitante'
    WHEN 'Otro'                           THEN 'Visitante'
    WHEN 'Cliente entrega de mercancía'   THEN 'Proveedor'
    WHEN 'Proveedor entrega de mercancía' THEN 'Proveedor'
    WHEN 'Servicio / Mantenimiento'       THEN 'Colaborador'
    WHEN 'Estibadores'                    THEN 'Colaborador'
END
WHERE TipoPersona IS NULL;
GO

-- Agregar "Otro" para Proveedor y Colaborador
-- (el "Otro" original queda exclusivo para Visitante)
IF NOT EXISTS (
    SELECT 1 FROM TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA
    WHERE Nombre = 'Otro - Proveedor'
)
    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA (Nombre, TipoPersona)
    VALUES ('Otro - Proveedor', 'Proveedor');
GO

IF NOT EXISTS (
    SELECT 1 FROM TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA
    WHERE Nombre = 'Otro - Colaborador'
)
    INSERT INTO TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA (Nombre, TipoPersona)
    VALUES ('Otro - Colaborador', 'Colaborador');
GO

PRINT 'MOTIVOVISITA — motivos clasificados y catálogo completado.';
GO


/* =====================================================================
   2. REGISTRO DE COLABORADORES
   (Estibadores y personal de Servicio / Mantenimiento)

   Diferencias respecto a REGISTROPROVEEDORES:
     - Sin FacturaRemision  (no traen documentos de mercancía)
     - Con UnidadPlacas     (mantenimiento suele llegar en vehículo)
     - Con EmpresaContratista (identifica al outsourcing o proveedor de servicio)
   ===================================================================== */

IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES')
      AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES (
        Id                    INT           IDENTITY PRIMARY KEY,
        PersonaId             INT           NOT NULL,
        MotivoId              INT           NOT NULL,
        EmpresaContratista    NVARCHAR(150) NULL,     -- empresa de outsourcing / contratista
        UnidadPlacas          NVARCHAR(30)  NULL,     -- vehículo si aplica
        FechaEntrada          DATETIME2     NOT NULL,
        HoraEntrada           AS CAST(FechaEntrada AS TIME) PERSISTED,
        FechaSalida           DATETIME2     NULL,
        HoraSalida            AS CAST(FechaSalida  AS TIME) PERSISTED,
        MinutosEstancia       AS DATEDIFF(MINUTE, FechaEntrada, FechaSalida) PERSISTED,
        GafeteId              INT           NULL,
        PerfilEntradaId       INT           NOT NULL,
        PerfilSalidaId        INT           NULL,
        EstadoAcceso          NVARCHAR(20)  NOT NULL DEFAULT 'Pendiente'
                              CHECK (EstadoAcceso IN ('Pendiente','Aprobado','Rechazado','Finalizado')),
        ConsentimientoFirmado BIT           NOT NULL DEFAULT 0,
        Observaciones         NVARCHAR(500) NULL,
        IPSolicitud           NVARCHAR(50)  NULL,
        FechaCreacion         DATETIME2     NOT NULL DEFAULT GETDATE(),
        CreadoPor             INT           NULL,     -- PerfilId del guardia

        CONSTRAINT FK_AC_COLAB_PERSONA
            FOREIGN KEY (PersonaId)       REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERSONAS(Id),
        CONSTRAINT FK_AC_COLAB_MOTIVO
            FOREIGN KEY (MotivoId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA(Id),
        CONSTRAINT FK_AC_COLAB_PERFILENTRADA
            FOREIGN KEY (PerfilEntradaId) REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        CONSTRAINT FK_AC_COLAB_PERFILSALIDA
            FOREIGN KEY (PerfilSalidaId)  REFERENCES TBL_ROCLAND_ACCESOCONTROL_PERFILES(Id),
        CONSTRAINT FK_AC_COLAB_GAFETE
            FOREIGN KEY (GafeteId)        REFERENCES TBL_ROCLAND_ACCESOCONTROL_GAFETES(Id)
    );

    CREATE INDEX IX_AC_COLABORADORES_FECHA
        ON TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES (FechaEntrada);
    CREATE INDEX IX_AC_COLABORADORES_PERSONA
        ON TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES (PersonaId);
    CREATE INDEX IX_AC_COLABORADORES_ESTADO
        ON TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES (EstadoAcceso);

    PRINT 'TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES creada.';
END
GO


/* =====================================================================
   3. TRIGGERS — Gestión de gafetes para Colaboradores
   ===================================================================== */

-- Asignar gafete al registrar entrada de colaborador
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROCOLABORADORES_ASIGNAR_GAFETE')
      AND type = N'TR'
)
EXEC('
CREATE TRIGGER TRG_AC_REGISTROCOLABORADORES_ASIGNAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted WHERE GafeteId IS NOT NULL)
    BEGIN
        IF EXISTS (
            SELECT 1 FROM inserted i
            INNER JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES g ON i.GafeteId = g.Id
            WHERE g.Estado <> ''Libre'' OR g.Activo = 0
        )
        BEGIN
            RAISERROR(''No se puede asignar un gafete que no está libre o está inactivo.'', 16, 1);
            ROLLBACK TRANSACTION; RETURN;
        END
        UPDATE g
        SET Estado = ''En uso'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id = i.GafeteId;
    END
END;
');
GO

-- Liberar gafete al registrar salida de colaborador
IF NOT EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'TRG_AC_REGISTROCOLABORADORES_LIBERAR_GAFETE')
      AND type = N'TR'
)
EXEC('
CREATE TRIGGER TRG_AC_REGISTROCOLABORADORES_LIBERAR_GAFETE
ON TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(FechaSalida)
    BEGIN
        UPDATE g
        SET Estado = ''Libre'', FechaModificacion = GETDATE()
        FROM TBL_ROCLAND_ACCESOCONTROL_GAFETES g
        INNER JOIN inserted i ON g.Id  = i.GafeteId
        INNER JOIN deleted   d ON i.Id = d.Id
        WHERE i.GafeteId    IS NOT NULL
          AND d.FechaSalida  IS NULL
          AND i.FechaSalida  IS NOT NULL;
    END
END;
');
GO


/* =====================================================================
   4. SOLICITUDESPENDIENTES — Ampliar CHECK a 'Colaborador'

   SQL Server no permite modificar un CHECK directamente;
   hay que eliminar el constraint existente y recrearlo.
   El bloque dinámico busca el nombre real del constraint
   para que funcione aunque el nombre sea generado por el sistema.
   ===================================================================== */

DECLARE @constraintName NVARCHAR(200);

SELECT @constraintName = cc.name
FROM sys.check_constraints cc
JOIN sys.columns           col ON cc.parent_object_id = col.object_id
                              AND cc.parent_column_id  = col.column_id
WHERE cc.parent_object_id = OBJECT_ID(N'TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES')
  AND col.name            = N'TipoRegistro';

IF @constraintName IS NOT NULL
BEGIN
    EXEC('ALTER TABLE TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES DROP CONSTRAINT ' + @constraintName);
    PRINT 'SOLICITUDESPENDIENTES — constraint TipoRegistro eliminado: ' + @constraintName;
END

ALTER TABLE TBL_ROCLAND_ACCESOCONTROL_SOLICITUDESPENDIENTES
ADD CONSTRAINT CK_AC_SOLICITUDES_TIPOREGISTRO
    CHECK (TipoRegistro IN ('Visitante','Proveedor','Colaborador'));

PRINT 'SOLICITUDESPENDIENTES — constraint TipoRegistro recreado con ''Colaborador''.';
GO


/* =====================================================================
   5. VW_ACCESOSHOY — Recrear incluyendo Colaboradores
   ===================================================================== */

IF EXISTS (
    SELECT * FROM sys.objects
    WHERE object_id = OBJECT_ID(N'VW_ROCLAND_ACCESOCONTROL_ACCESOSHOY')
      AND type = N'V'
)
    DROP VIEW VW_ROCLAND_ACCESOCONTROL_ACCESOSHOY;
GO

CREATE VIEW VW_ROCLAND_ACCESOCONTROL_ACCESOSHOY AS

-- Visitantes
SELECT
    'Visitante'              AS Tipo,
    rv.Id,
    p.Nombre                 AS Visitante,
    p.Empresa                AS Empresa,
    p.NumeroIdentificacion,
    a.Nombre                 AS Area,
    m.Nombre                 AS Motivo,
    rv.FechaEntrada,
    rv.FechaSalida,
    rv.MinutosEstancia,
    rv.EstadoAcceso,
    gaf.Codigo               AS NumeroGafete,
    perf.NombreCompleto      AS Guardia,
    perf.SuperAdminUsuarioId AS GuardiaSuperAdminId
FROM TBL_ROCLAND_ACCESOCONTROL_REGISTROVISITANTES rv
JOIN TBL_ROCLAND_ACCESOCONTROL_PERSONAS      p    ON rv.PersonaId       = p.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_AREAS         a    ON rv.AreaId          = a.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA  m    ON rv.MotivoId        = m.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_PERFILES      perf ON rv.PerfilEntradaId = perf.Id
LEFT JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES  gaf  ON rv.GafeteId        = gaf.Id
WHERE CAST(rv.FechaEntrada AS DATE) = CAST(GETDATE() AS DATE)

UNION ALL

-- Proveedores / Clientes
SELECT
    'Proveedor',
    rp.Id,
    p.Nombre,
    p.Empresa,
    p.NumeroIdentificacion,
    NULL                     AS Area,      -- proveedores no seleccionan área
    m.Nombre,
    rp.FechaEntrada,
    rp.FechaSalida,
    rp.MinutosEstancia,
    rp.EstadoAcceso,
    gaf.Codigo,
    perf.NombreCompleto,
    perf.SuperAdminUsuarioId
FROM TBL_ROCLAND_ACCESOCONTROL_REGISTROPROVEEDORES rp
JOIN TBL_ROCLAND_ACCESOCONTROL_PERSONAS      p    ON rp.PersonaId       = p.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA  m    ON rp.MotivoId        = m.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_PERFILES      perf ON rp.PerfilEntradaId = perf.Id
LEFT JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES  gaf  ON rp.GafeteId        = gaf.Id
WHERE CAST(rp.FechaEntrada AS DATE) = CAST(GETDATE() AS DATE)

UNION ALL

-- Colaboradores (Estibadores + Servicio / Mantenimiento)
SELECT
    'Colaborador',
    rc.Id,
    p.Nombre,
    rc.EmpresaContratista    AS Empresa,   -- la empresa del contratista, no la de la persona
    p.NumeroIdentificacion,
    NULL                     AS Area,      -- colaboradores trabajan en Almacén implícitamente
    m.Nombre,
    rc.FechaEntrada,
    rc.FechaSalida,
    rc.MinutosEstancia,
    rc.EstadoAcceso,
    gaf.Codigo,
    perf.NombreCompleto,
    perf.SuperAdminUsuarioId
FROM TBL_ROCLAND_ACCESOCONTROL_REGISTROCOLABORADORES rc
JOIN TBL_ROCLAND_ACCESOCONTROL_PERSONAS      p    ON rc.PersonaId       = p.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_MOTIVOVISITA  m    ON rc.MotivoId        = m.Id
JOIN TBL_ROCLAND_ACCESOCONTROL_PERFILES      perf ON rc.PerfilEntradaId = perf.Id
LEFT JOIN TBL_ROCLAND_ACCESOCONTROL_GAFETES  gaf  ON rc.GafeteId        = gaf.Id
WHERE CAST(rc.FechaEntrada AS DATE) = CAST(GETDATE() AS DATE);
GO

PRINT '=== Parche v5.3 ejecutado correctamente — Colaboradores incorporados. ===';

