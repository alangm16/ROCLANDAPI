/* ============================================================
   ROCLAND RELEVO – Script completo con hora local (GETDATE())
   Ejecutar para reiniciar el módulo desde cero.
   ============================================================ */

-- ========== ELIMINAR OBJETOS EXISTENTES ==========
-- Procedimientos
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SP_ROCLAND_RELEVO_GUARDAR_CHECKLIST') AND type = N'P') DROP PROCEDURE SP_ROCLAND_RELEVO_GUARDAR_CHECKLIST;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SP_ROCLAND_RELEVO_RESOLVER_INCIDENCIA') AND type = N'P') DROP PROCEDURE SP_ROCLAND_RELEVO_RESOLVER_INCIDENCIA;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SP_ROCLAND_RELEVO_ESTADO_DIA') AND type = N'P') DROP PROCEDURE SP_ROCLAND_RELEVO_ESTADO_DIA;

-- Vistas
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VW_ROCLAND_RELEVO_CHECKLIST') AND type = N'V') DROP VIEW VW_ROCLAND_RELEVO_CHECKLIST;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VW_ROCLAND_RELEVO_INCIDENCIAS') AND type = N'V') DROP VIEW VW_ROCLAND_RELEVO_INCIDENCIAS;

-- Tablas (orden inverso por dependencias)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_RELEVO_FOTOS') AND type = N'U') DROP TABLE TBL_ROCLAND_RELEVO_FOTOS;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_RELEVO_INCIDENCIAS') AND type = N'U') DROP TABLE TBL_ROCLAND_RELEVO_INCIDENCIAS;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS') AND type = N'U') DROP TABLE TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_RELEVO_CHECKLIST') AND type = N'U') DROP TABLE TBL_ROCLAND_RELEVO_CHECKLIST;
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_RELEVO_PUNTOS') AND type = N'U') DROP TABLE TBL_ROCLAND_RELEVO_PUNTOS;

-- ========== CREAR TABLAS ==========
-- 1. PUNTOS
CREATE TABLE TBL_ROCLAND_RELEVO_PUNTOS (
    Id                INT           IDENTITY(1,1) PRIMARY KEY,
    Categoria         NVARCHAR(100) NOT NULL,
    Nombre            NVARCHAR(150) NOT NULL,
    Descripcion       NVARCHAR(300) NULL,
    Orden             INT           NOT NULL DEFAULT 0,
    Activo            BIT           NOT NULL DEFAULT 1,
    FechaCreacion     DATETIME2     NOT NULL DEFAULT GETDATE(),
    FechaModificacion DATETIME2     NULL,
    CreadoPor         INT           NULL,
    ModificadoPor     INT           NULL
);

-- 2. CHECKLIST (uso de GETDATE() para hora local)
CREATE TABLE TBL_ROCLAND_RELEVO_CHECKLIST (
    Id              INT            IDENTITY(1,1) PRIMARY KEY,
    IdGuardia       INT            NOT NULL,
    FechaHora       DATETIME2      NOT NULL DEFAULT GETDATE(),
    TipoRondin      NVARCHAR(3)    NOT NULL,
    Observacion     NVARCHAR(500)  NULL,
    Firma           VARBINARY(MAX) NULL,
    CONSTRAINT CK_RELEVO_CHECKLIST_TipoRondin CHECK (TipoRondin IN ('AMS', 'BME', 'AVS', 'BVE')),
    CONSTRAINT FK_RELEVO_CHECKLIST_Guardia FOREIGN KEY (IdGuardia) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
);

-- 3. CHECKLIST_PUNTOS
CREATE TABLE TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS (
    Id          INT  IDENTITY(1,1) PRIMARY KEY,
    IdChecklist INT  NOT NULL,
    IdPunto     INT  NOT NULL,
    Estado      BIT  NOT NULL,
    CONSTRAINT FK_RELEVO_CKL_PUNTOS_Checklist FOREIGN KEY (IdChecklist) REFERENCES TBL_ROCLAND_RELEVO_CHECKLIST(Id) ON DELETE CASCADE,
    CONSTRAINT FK_RELEVO_CKL_PUNTOS_Punto FOREIGN KEY (IdPunto) REFERENCES TBL_ROCLAND_RELEVO_PUNTOS(Id),
    CONSTRAINT UQ_RELEVO_CKL_PUNTOS UNIQUE (IdChecklist, IdPunto)
);

-- 4. FOTOS
CREATE TABLE TBL_ROCLAND_RELEVO_FOTOS (
    Id            INT            IDENTITY(1,1) PRIMARY KEY,
    IdChecklist   INT            NOT NULL,
    Foto          VARBINARY(MAX) NOT NULL,
    MimeType      NVARCHAR(20)   NOT NULL DEFAULT 'image/jpeg',
    FechaCreacion DATETIME2      NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_RELEVO_FOTOS_Checklist FOREIGN KEY (IdChecklist) REFERENCES TBL_ROCLAND_RELEVO_CHECKLIST(Id) ON DELETE CASCADE
);

-- 5. INCIDENCIAS
CREATE TABLE TBL_ROCLAND_RELEVO_INCIDENCIAS (
    Id                  INT       IDENTITY(1,1) PRIMARY KEY,
    IdChecklistSaliente INT       NOT NULL,
    IdChecklistEntrante INT       NOT NULL,
    IdPunto             INT       NOT NULL,
    FechaDeteccion      DATETIME2 NOT NULL DEFAULT GETDATE(),
    Resuelta            BIT       NOT NULL DEFAULT 0,
    FechaResolucion     DATETIME2 NULL,
    CONSTRAINT FK_RELEVO_INCIDENCIAS_Saliente FOREIGN KEY (IdChecklistSaliente) REFERENCES TBL_ROCLAND_RELEVO_CHECKLIST(Id),
    CONSTRAINT FK_RELEVO_INCIDENCIAS_Entrante FOREIGN KEY (IdChecklistEntrante) REFERENCES TBL_ROCLAND_RELEVO_CHECKLIST(Id),
    CONSTRAINT FK_RELEVO_INCIDENCIAS_Punto FOREIGN KEY (IdPunto) REFERENCES TBL_ROCLAND_RELEVO_PUNTOS(Id)
);

-- ========== ÍNDICES ==========
CREATE NONCLUSTERED INDEX IX_RELEVO_CHECKLIST_IdGuardia ON TBL_ROCLAND_RELEVO_CHECKLIST (IdGuardia);
CREATE NONCLUSTERED INDEX IX_RELEVO_CHECKLIST_TipoFecha ON TBL_ROCLAND_RELEVO_CHECKLIST (TipoRondin, FechaHora DESC);
CREATE NONCLUSTERED INDEX IX_RELEVO_CKL_PUNTOS_IdChecklist ON TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS (IdChecklist) INCLUDE (IdPunto, Estado);
CREATE NONCLUSTERED INDEX IX_RELEVO_INCIDENCIAS_Entrante_Resuelta ON TBL_ROCLAND_RELEVO_INCIDENCIAS (IdChecklistEntrante, Resuelta);

-- ========== VISTAS (sin conversión horaria) ==========
CREATE VIEW VW_ROCLAND_RELEVO_CHECKLIST AS
SELECT
    cl.Id,
    cl.FechaHora AS FechaHoraLocal,
    cl.TipoRondin,
    CASE cl.TipoRondin
        WHEN 'AMS' THEN 'Matutino Saliente'
        WHEN 'BME' THEN 'Matutino Entrante'
        WHEN 'AVS' THEN 'Vespertino Saliente'
        WHEN 'BVE' THEN 'Vespertino Entrante'
    END AS DescripcionRondin,
    u.Id AS IdGuardia,
    u.NombreCompleto AS Guardia,
    CAST(CASE WHEN EXISTS (SELECT 1 FROM TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS cp WHERE cp.IdChecklist = cl.Id AND cp.Estado = 0) THEN 0 ELSE 1 END AS BIT) AS TodoOK,
    cl.Observacion,
    CAST(CASE WHEN cl.Firma IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS TieneFirma,
    cl.Firma,
    cl.FechaHora
FROM TBL_ROCLAND_RELEVO_CHECKLIST cl
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u ON cl.IdGuardia = u.Id;

CREATE VIEW VW_ROCLAND_RELEVO_INCIDENCIAS AS
SELECT
    i.Id,
    i.FechaDeteccion AS FechaDeteccionLocal,
    cls.Id AS IdChecklistSaliente,
    cls.TipoRondin AS TipoRondinSaliente,
    us.NombreCompleto AS GuardiaSaliente,
    cls.FechaHora AS FechaSaliente,
    cle.Id AS IdChecklistEntrante,
    cle.TipoRondin AS TipoRondinEntrante,
    ue.NombreCompleto AS GuardiaEntrante,
    cle.FechaHora AS FechaEntrante,
    p.Id AS IdPunto,
    p.Categoria,
    p.Nombre AS Punto,
    p.Descripcion AS DescripcionPunto,
    i.Resuelta,
    i.FechaResolucion AS FechaResolucionLocal
FROM TBL_ROCLAND_RELEVO_INCIDENCIAS i
INNER JOIN TBL_ROCLAND_RELEVO_CHECKLIST    cls ON i.IdChecklistSaliente = cls.Id
INNER JOIN TBL_ROCLAND_RELEVO_CHECKLIST    cle ON i.IdChecklistEntrante = cle.Id
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS us  ON cls.IdGuardia = us.Id
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS ue  ON cle.IdGuardia = ue.Id
INNER JOIN TBL_ROCLAND_RELEVO_PUNTOS       p   ON i.IdPunto = p.Id;

-- ========== STORED PROCEDURES ==========
CREATE PROCEDURE SP_ROCLAND_RELEVO_GUARDAR_CHECKLIST
    @IdGuardia      INT,
    @TipoRondin     NVARCHAR(3),
    @Observacion    NVARCHAR(500) = NULL,
    @Firma          VARBINARY(MAX) = NULL,
    @PuntosJSON     NVARCHAR(MAX),
    @IdChecklist    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        -- 1. Insertar checklist
        INSERT INTO TBL_ROCLAND_RELEVO_CHECKLIST (IdGuardia, TipoRondin, Observacion, Firma)
        VALUES (@IdGuardia, @TipoRondin, @Observacion, @Firma);
        SET @IdChecklist = SCOPE_IDENTITY();

        -- 2. Insertar puntos
        INSERT INTO TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS (IdChecklist, IdPunto, Estado)
        SELECT @IdChecklist, IdPunto, Estado
        FROM OPENJSON(@PuntosJSON)
        WITH (IdPunto INT 'strict $.IdPunto', Estado BIT 'strict $.Estado');

        -- 3. Generar incidencias solo si es rondín entrante (BME o BVE)
        IF @TipoRondin IN ('BME', 'BVE')
        BEGIN
            DECLARE @TipoSaliente NVARCHAR(3) = CASE @TipoRondin WHEN 'BME' THEN 'AMS' WHEN 'BVE' THEN 'AVS' END;
            DECLARE @IdSaliente INT;

            -- Buscar el rondín saliente más reciente del mismo día (fecha local)
            SELECT TOP 1 @IdSaliente = Id
            FROM TBL_ROCLAND_RELEVO_CHECKLIST
            WHERE TipoRondin = @TipoSaliente
              AND CAST(FechaHora AS DATE) = CAST(GETDATE() AS DATE)
            ORDER BY FechaHora DESC;

            -- Si existe el saliente, comparar punto a punto y crear incidencias
            IF @IdSaliente IS NOT NULL
            BEGIN
                INSERT INTO TBL_ROCLAND_RELEVO_INCIDENCIAS (IdChecklistSaliente, IdChecklistEntrante, IdPunto)
                SELECT @IdSaliente, @IdChecklist, cps.IdPunto
                FROM TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS cps
                INNER JOIN TBL_ROCLAND_RELEVO_CHECKLIST_PUNTOS cpe
                    ON cps.IdPunto = cpe.IdPunto
                WHERE cps.IdChecklist = @IdSaliente
                  AND cpe.IdChecklist = @IdChecklist
                  AND cps.Estado = 1   -- saliente reportó OK
                  AND cpe.Estado = 0;  -- entrante reportó problema
            END
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;

-- Resolver incidencia
CREATE PROCEDURE SP_ROCLAND_RELEVO_RESOLVER_INCIDENCIA
    @IdIncidencia INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE TBL_ROCLAND_RELEVO_INCIDENCIAS
    SET Resuelta = 1, FechaResolucion = GETDATE()
    WHERE Id = @IdIncidencia AND Resuelta = 0;
    IF @@ROWCOUNT = 0
        RAISERROR('Incidencia no encontrada o ya resuelta.', 16, 1);
END;

-- Estado del día (comparación directa con fecha local)
CREATE PROCEDURE SP_ROCLAND_RELEVO_ESTADO_DIA
    @IdGuardia   INT,
    @FechaLocal  DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        tipos.TipoRondin,
        CASE WHEN c.Id IS NOT NULL THEN 1 ELSE 0 END AS Existe,
        c.Id AS IdChecklist,
        c.IdGuardia AS IdGuardiaQueLo,
        CASE WHEN c.IdGuardia = @IdGuardia THEN 1 ELSE 0 END AS YoLoHice
    FROM (VALUES ('AMS'), ('BME'), ('AVS'), ('BVE')) AS tipos(TipoRondin)
    LEFT JOIN (
        SELECT Id, TipoRondin, IdGuardia,
               ROW_NUMBER() OVER (PARTITION BY TipoRondin ORDER BY FechaHora DESC) AS rn
        FROM TBL_ROCLAND_RELEVO_CHECKLIST
        WHERE CAST(FechaHora AS DATE) = @FechaLocal
    ) c ON c.TipoRondin = tipos.TipoRondin AND c.rn = 1
    ORDER BY CASE tipos.TipoRondin WHEN 'AMS' THEN 1 WHEN 'BME' THEN 2 WHEN 'AVS' THEN 3 WHEN 'BVE' THEN 4 END;
END;

-- ========== SEED: PUNTOS INICIALES ==========
IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_RELEVO_PUNTOS)
BEGIN
    INSERT INTO TBL_ROCLAND_RELEVO_PUNTOS (Categoria, Nombre, Descripcion, Orden)
    VALUES
        ('Limpieza y Áreas',    'Caseta',                 'Piso, escritorio y vidrios limpios',  1),
        ('Limpieza y Áreas',    'Estacionamiento',        'Libre de basura y residuos',           2),
        ('Limpieza y Áreas',    'Áreas Verdes',           'Regado completo según horario',        3),
        ('Limpieza y Áreas',    'Videoportero',           'Panel externo y lente limpio',         4),
        ('Cuidado del Canino',  'Alimentación',           'Ración servida y plato limpio',        5),
        ('Cuidado del Canino',  'Hidratación',            'Agua fresca y bebedero limpio',        6),
        ('Cuidado del Canino',  'Can',                    'Área limpia y sin desechos',           7),
        ('Equipo de Seguridad', 'Equipo de Comunicación', 'Cargado y funcional',                  8),
        ('Equipo de Seguridad', 'Llaves y Controles',     'Inventario completo',                  9),
        ('Equipo de Seguridad', 'Cámaras y Monitores',    'Operación activa',                    10);
END;
