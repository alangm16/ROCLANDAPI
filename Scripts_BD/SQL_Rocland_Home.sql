CREATE TABLE dbo.TBL_ROCLAND_HOME_IMAGENES
(
    Id                 INT IDENTITY(1,1)   NOT NULL,

    -- Archivo físico
    NombreArchivo      NVARCHAR(260)       NOT NULL,   -- nombre en disco (GUID.jpg), evita colisiones/overwrites
    NombreOriginal     NVARCHAR(260)       NULL,       -- nombre original que subió la marketer, solo referencia

    -- Metadata de presentación
    Titulo             NVARCHAR(150)       NULL,       -- alt text / tooltip opcional
    EnlaceDestino      NVARCHAR(500)       NULL,       -- URL opcional a la que navega al hacer clic
    Orden              INT                 NOT NULL DEFAULT 0,

    -- Dónde se muestra
    MostrarEnCarrusel  BIT                 NOT NULL DEFAULT 1,
    MostrarEnSeccion   BIT                 NOT NULL DEFAULT 1,

    -- Estado
    Activo             BIT                 NOT NULL DEFAULT 1,  -- soft toggle, sin borrar el registro

    -- Auditoría (se llena con los claims del token, igual que AuthController)
    FechaCreacion      DATETIME2           NOT NULL DEFAULT SYSUTCDATETIME(),
    CreadoPorId        INT                 NOT NULL,            -- SuperAdminUsuarioId
    FechaModificacion  DATETIME2           NULL,
    ModificadoPorId    INT                 NULL,

    CONSTRAINT PK_TBL_ROCLAND_HOME_IMAGENES PRIMARY KEY CLUSTERED (Id ASC)
);
GO

CREATE INDEX IX_TBL_ROCLAND_HOME_IMAGENES_Activo_Orden
    ON dbo.TBL_ROCLAND_HOME_IMAGENES (Activo, Orden);
GO

select * from TBL_ROCLAND_HOME_IMAGENES
