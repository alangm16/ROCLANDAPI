/* =====================================================================
   ROCLAND — BASE SUPERADMIN v3.0
   Orquestador maestro de todos los proyectos Rocland.

   Cambios respecto a v2.0:
   ─ Roles viven en SA, catalogados POR proyecto.
   ─ Roles internos de SA con jerarquía (SuperAdmin > Admin > Auditor).
   ─ PROYECTO_USUARIO_ROL: tabla puente central (quién, en qué proyecto, qué rol).
   ─ USUARIO_VISTAS_ACCESO: visibilidad on/off por usuario (reemplaza permisos CRUD).
   ─ TOKENS_DISPOSITIVO: FCM/device tokens separados por usuario+proyecto+plataforma.
   ─ DeviceToken / FcmToken eliminados de USUARIOS.
   ─ Delegación: CreadoPor en PROYECTO_USUARIO_ROL permite saber quién asignó a quién.
   ─ Auditoría completa: CreadoPor, ModificadoPor, FechaCreacion, FechaModificacion.
   ─ Plataforma de proyecto: Web | Desktop | Mobile | Web+Mobile | Todos.
   ─ Eliminado lógico estándar: campo Activo en todas las tablas entidad.
   ===================================================================== */

/* =====================================================================
   1. USUARIOS
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_USUARIOS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_USUARIOS (
        Id                  INT            IDENTITY PRIMARY KEY,
        NombreCompleto      NVARCHAR(150)  NOT NULL,
        Username            NVARCHAR(60)   NOT NULL UNIQUE,
        Email               NVARCHAR(150)  NULL,
        PasswordHash        NVARCHAR(256)  NOT NULL,
        QRCode              NVARCHAR(200)  NULL,

        -- Bloqueo de cuenta
        IntentosFallidos    INT            NOT NULL DEFAULT 0,
        BloqueadoHasta      DATETIME2      NULL,
        UltimoAcceso        DATETIME2      NULL,

        -- Auditoría
        Activo              BIT            NOT NULL DEFAULT 1,
        FechaCreacion       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
        FechaModificacion   DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
        CreadoPor           INT            NULL,     -- UsuarioId de quien lo creó
        ModificadoPor       INT            NULL,

        -- CreadoPor/ModificadoPor: FK diferida para permitir seed del primer usuario
    );
    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_USUARIOS creada.';
END
GO

-- Índice único filtrado para QRCode (permite múltiples NULL)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_USUARIOS') AND name = N'UX_SA_USUARIOS_QRCode')
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_SA_USUARIOS_QRCode
    ON TBL_ROCLAND_SUPERADMIN_USUARIOS(QRCode)
    WHERE QRCode IS NOT NULL;
    PRINT 'Índice UX_SA_USUARIOS_QRCode creado.';
END
GO

/* =====================================================================
   2. PROYECTOS
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_PROYECTOS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_PROYECTOS (
        Id          INT            IDENTITY PRIMARY KEY,
        Codigo      NVARCHAR(60)   NOT NULL UNIQUE,
        Nombre      NVARCHAR(150)  NOT NULL,
        -- Plataforma: define en qué superficie vive el proyecto
        -- 'Web' | 'Desktop' | 'Mobile' | 'Web+Mobile' | 'Web+Desktop' | 'Todos'
        Plataforma  NVARCHAR(30)   NOT NULL
                    CHECK (Plataforma IN ('Web','Desktop','Mobile','Web+Mobile','Web+Desktop','Todos')),
        IconoCss    NVARCHAR(100)  NULL DEFAULT 'bi-box',
        UrlBase     NVARCHAR(200)  NULL,
        Version     NVARCHAR(20)   NULL DEFAULT '1.0.0',
        Estado      NVARCHAR(20)   NOT NULL DEFAULT 'Produccion'
                    CHECK (Estado IN ('Produccion','Mantenimiento','Desarrollo')),
        Descripcion NVARCHAR(500)  NULL,
        Orden       INT            NOT NULL DEFAULT 0,
        Activo      BIT            NOT NULL DEFAULT 1,

        -- Auditoría
        FechaCreacion       DATETIME2  NOT NULL DEFAULT SYSUTCDATETIME(),
        FechaModificacion   DATETIME2  NOT NULL DEFAULT SYSUTCDATETIME(),
        CreadoPor           INT        NULL,
        ModificadoPor       INT        NULL,

        FOREIGN KEY (CreadoPor)    REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ModificadoPor) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );
    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_PROYECTOS creada.';
END
GO

/* =====================================================================
   3. ROLES POR PROYECTO
      Cada proyecto tiene su propio catálogo de roles.
      SuperAdmin los define al crear/configurar el proyecto.
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_ROLES') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_ROLES (
        Id          INT            IDENTITY PRIMARY KEY,
        ProyectoId  INT            NOT NULL,
        Nombre      NVARCHAR(60)   NOT NULL,
        Nivel       INT            NOT NULL DEFAULT 99,  -- jerarquía interna del proyecto (1=más alto)
        Descripcion NVARCHAR(255)  NULL,
        Activo      BIT            NOT NULL DEFAULT 1,

        CONSTRAINT UQ_SA_ROLES_ProyectoNombre UNIQUE (ProyectoId, Nombre),
        FOREIGN KEY (ProyectoId) REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id)
    );
    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_ROLES creada.';
END
GO

/* =====================================================================
   4. VISTAS (módulos/páginas de cada proyecto)
   ===================================================================== */

IF NOT EXISTS (
    SELECT * 
    FROM sys.objects 
    WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_VISTAS') 
      AND type = N'U'
)
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_VISTAS (
        Id              INT            IDENTITY PRIMARY KEY,
        ProyectoId      INT            NOT NULL,
        Codigo          NVARCHAR(60)   NOT NULL,
        Nombre          NVARCHAR(150)  NOT NULL,
        Ruta            NVARCHAR(200)  NOT NULL,
        Icono           NVARCHAR(100)  NULL,
        VistaPadreId    INT            NULL,  -- NULL = vista raíz
        EsContenedor    BIT            NOT NULL DEFAULT 0, -- 1 = solo agrupa, no navega
        Descripcion     NVARCHAR(255)  NULL,
        Orden           INT            NOT NULL DEFAULT 0,
        Activo          BIT            NOT NULL DEFAULT 1,
        -- Restricciones
        CONSTRAINT UQ_SA_VISTAS_ProyectoCodigo 
            UNIQUE (ProyectoId, Codigo),

        CONSTRAINT FK_SA_VISTAS_Proyecto
            FOREIGN KEY (ProyectoId)
            REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id),

        CONSTRAINT FK_SA_VISTAS_VistaPadre
            FOREIGN KEY (VistaPadreId)
            REFERENCES TBL_ROCLAND_SUPERADMIN_VISTAS(Id)
    );

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_VISTAS creada (con soporte de sub-vistas).';
END
GO

/* =====================================================================
   5. PROYECTO_USUARIO_ROL
      Tabla puente central. Controla:
      ─ Qué usuarios tienen acceso a qué proyecto.
      ─ Qué rol tienen en ese proyecto.
      ─ Quién les otorgó el acceso (delegación).
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL (
        Id          INT       IDENTITY PRIMARY KEY,
        ProyectoId  INT       NOT NULL,
        UsuarioId   INT       NOT NULL,
        RolId       INT       NOT NULL,

        -- Quién otorgó este acceso (trazabilidad de delegación)
        CreadoPor           INT       NULL,
        FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ModificadoPor       INT       NULL,
        FechaModificacion   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        Activo              BIT       NOT NULL DEFAULT 1,

        CONSTRAINT UQ_SA_PUR_UsuarioProyecto UNIQUE (UsuarioId, ProyectoId),
        FOREIGN KEY (ProyectoId)    REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id),
        FOREIGN KEY (UsuarioId)     REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (RolId)         REFERENCES TBL_ROCLAND_SUPERADMIN_ROLES(Id),
        FOREIGN KEY (CreadoPor)     REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ModificadoPor) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );

    CREATE INDEX IX_SA_PUR_ProyectoId ON TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL(ProyectoId);
    CREATE INDEX IX_SA_PUR_UsuarioId  ON TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL(UsuarioId);

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL creada.';
END
GO

/* =====================================================================
   6. USUARIO_VISTAS_ACCESO
      Controla qué vistas aparecen en el sidebar de cada usuario,
      dentro de cada proyecto. ON/OFF. Sin permisos CRUD (eso va en el
      proyecto, basado en rol).
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO (
        Id          INT  IDENTITY PRIMARY KEY,
        UsuarioId   INT  NOT NULL,
        ProyectoId  INT  NOT NULL,
        VistaId     INT  NOT NULL,
        TieneAcceso BIT  NOT NULL DEFAULT 1,   -- 1=visible en sidebar, 0=oculta

        -- Auditoría
        Activo 			    BIT       NOT NULL DEFAULT 1,   
        CreadoPor           INT       NULL,
        FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        ModificadoPor       INT       NULL,
        FechaModificacion   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT UQ_SA_UVA_UsuarioVista UNIQUE (UsuarioId, VistaId),
        FOREIGN KEY (UsuarioId)     REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ProyectoId)    REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id),
        FOREIGN KEY (VistaId)       REFERENCES TBL_ROCLAND_SUPERADMIN_VISTAS(Id),
        FOREIGN KEY (CreadoPor)     REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ModificadoPor) REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id)
    );

    CREATE INDEX IX_SA_UVA_UsuarioProyecto
    ON TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO(UsuarioId, ProyectoId);

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO creada.';
END
GO

/* =====================================================================
   7. TOKENS DE DISPOSITIVO
      FCM / device tokens separados por usuario + proyecto + plataforma.
      Un mismo usuario puede tener tokens distintos en Mobile Acceso
      Control vs otra app móvil futura.
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_TOKENS_DISPOSITIVO') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_TOKENS_DISPOSITIVO (
        Id           INT            IDENTITY PRIMARY KEY,
        UsuarioId    INT            NOT NULL,
        ProyectoId   INT            NOT NULL,
        Plataforma   NVARCHAR(20)   NOT NULL
                     CHECK (Plataforma IN ('Web','Desktop','Mobile')),
        DeviceToken  NVARCHAR(500)  NULL,
        FcmToken     NVARCHAR(500)  NULL,
        DispositivoInfo NVARCHAR(255) NULL,   -- modelo, OS, versión app
        Activo       BIT            NOT NULL DEFAULT 1,
        FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        FechaModificacion   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT UQ_SA_TD_UsuarioProyectoPlatforma UNIQUE (UsuarioId, ProyectoId, Plataforma),
        FOREIGN KEY (UsuarioId)  REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ProyectoId) REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id)
    );

    CREATE INDEX IX_SA_TD_UsuarioId  ON TBL_ROCLAND_SUPERADMIN_TOKENS_DISPOSITIVO(UsuarioId);
    CREATE INDEX IX_SA_TD_ProyectoId ON TBL_ROCLAND_SUPERADMIN_TOKENS_DISPOSITIVO(ProyectoId);

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_TOKENS_DISPOSITIVO creada.';
END
GO


/* =====================================================================
   8. REFRESH TOKENS (con contexto de proyecto y plataforma)
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_REFRESH_TOKENS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_REFRESH_TOKENS (
        Id               INT            IDENTITY PRIMARY KEY,
        UsuarioId        INT            NOT NULL,
        ProyectoId       INT            NULL,      -- NULL = sesión del panel SA
        Plataforma       NVARCHAR(20)   NOT NULL DEFAULT 'Web'
                         CHECK (Plataforma IN ('Web','Desktop','Mobile')),
        Token            NVARCHAR(200)  NOT NULL UNIQUE,
        FechaExpiracion  DATETIME2      NOT NULL,
        Revocado         BIT            NOT NULL DEFAULT 0,
        IpCreacion       NVARCHAR(50)   NULL,
        DispositivoInfo  NVARCHAR(255)  NULL,
        FechaCreacion    DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),

        FOREIGN KEY (UsuarioId)  REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ProyectoId) REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id)
    );

    CREATE INDEX IX_SA_RT_Token
    ON TBL_ROCLAND_SUPERADMIN_REFRESH_TOKENS(Token);

    CREATE INDEX IX_SA_RT_UsuarioProyecto
    ON TBL_ROCLAND_SUPERADMIN_REFRESH_TOKENS(UsuarioId, ProyectoId);

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_REFRESH_TOKENS creada.';
END
GO

/* =====================================================================
   9. LOGS DE ACCESO
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_LOGS_ACCESO') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_LOGS_ACCESO (
        Id            INT            IDENTITY PRIMARY KEY,
        UsuarioId     INT            NULL,
        ProyectoId    INT            NULL,
        UsernameUsado NVARCHAR(60)   NOT NULL,
        Exitoso       BIT            NOT NULL,
        IpAddress     NVARCHAR(50)   NULL,
        Plataforma    NVARCHAR(50)   NULL,
        Detalle       NVARCHAR(255)  NULL,
        Fecha         DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),

        FOREIGN KEY (UsuarioId)  REFERENCES TBL_ROCLAND_SUPERADMIN_USUARIOS(Id),
        FOREIGN KEY (ProyectoId) REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id)
    );

    CREATE INDEX IX_SA_LA_UsuarioFecha
    ON TBL_ROCLAND_SUPERADMIN_LOGS_ACCESO(UsuarioId, Fecha);

    CREATE INDEX IX_SA_LA_ProyectoFecha
    ON TBL_ROCLAND_SUPERADMIN_LOGS_ACCESO(ProyectoId, Fecha);

    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_LOGS_ACCESO creada.';
END
GO

/* =====================================================================
   10. ALERTAS DEL SISTEMA
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_ALERTAS') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_ALERTAS (
        Id          INT            IDENTITY PRIMARY KEY,
        ProyectoId  INT            NULL,     -- NULL = alerta global del SA
        Tipo        NVARCHAR(20)   NOT NULL
                    CHECK (Tipo IN ('warning','error','info','critical')),
        Titulo      NVARCHAR(150)  NOT NULL,
        Mensaje     NVARCHAR(500)  NOT NULL,
        Fecha       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
        Resuelta    BIT            NOT NULL DEFAULT 0,
        AccionUrl   NVARCHAR(255)  NULL,

        FOREIGN KEY (ProyectoId) REFERENCES TBL_ROCLAND_SUPERADMIN_PROYECTOS(Id)
    );
    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_ALERTAS creada.';
END
GO

/* =====================================================================
   10.1. CONFIGURACIÓN DEL SISTEMA
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'TBL_ROCLAND_SUPERADMIN_CONFIGURACION') AND type = N'U')
BEGIN
    CREATE TABLE TBL_ROCLAND_SUPERADMIN_CONFIGURACION (
        Id                          INT            NOT NULL PRIMARY KEY,  -- Siempre 1 (single row)
        MaxIntentosFallidos         INT            NOT NULL DEFAULT 5,
        MinutosBloqueo              INT            NOT NULL DEFAULT 15,
        ExpiracionRefreshTokenHoras INT            NOT NULL DEFAULT 72,
        ExpiracionAccessTokenMinutos INT           NOT NULL DEFAULT 60,
        RequiereQRParaMobile        BIT            NOT NULL DEFAULT 0  -- 0 = no, 1 = sí
    );
    PRINT 'Tabla TBL_ROCLAND_SUPERADMIN_CONFIGURACION creada.';
END
GO

/* =====================================================================
   12. SEED — USUARIO SUPERADMIN INICIAL
        PasswordHash de ejemplo (reemplazar en producción con bcrypt real)
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_USUARIOS)
BEGIN

    INSERT INTO TBL_ROCLAND_SUPERADMIN_USUARIOS
        (NombreCompleto, Username, Email, PasswordHash)
    VALUES
        ('Administrador Sistema', 'Rocland_SA', 'admin@rocland.mx',
         '$2a$12$fmmb7jEo1wFPyIriXcELGel.RoZRCz7TqK1qf8c.8jfLeTHWFUfve');

    PRINT 'Usuario SuperAdmin inicial insertado.';
END
GO

/* =====================================================================
   13. SEED — PROYECTOS
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS)
BEGIN
    DECLARE @SAUserId INT = (SELECT TOP 1 Id FROM TBL_ROCLAND_SUPERADMIN_USUARIOS WHERE Username = 'superadmin');

    INSERT INTO TBL_ROCLAND_SUPERADMIN_PROYECTOS
        (Codigo, Nombre, Plataforma, IconoCss, UrlBase, Version, Estado, Orden, CreadoPor)
    VALUES
        ('super-admin',        'Super Panel',          'Web',          'bi-speedometer2', '/super-admin',    '3.0.0', 'Produccion', 0, @SAUserId),
        ('acceso-control',     'Acceso Control',       'Web+Mobile',   'bi-shield-check', '/acceso-control', '5.0.0', 'Produccion', 1, @SAUserId);

    PRINT 'Proyectos semilla insertados.';
END
GO

/* =====================================================================
   14. SEED — ROLES POR PROYECTO
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_ROLES)
BEGIN
    DECLARE @ProjSAId  INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS WHERE Codigo = 'super-admin');
    DECLARE @ProjACId  INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS WHERE Codigo = 'acceso-control');

    -- Roles del panel SuperAdmin (por si en un futuro hay colaboradores parciales)
    INSERT INTO TBL_ROCLAND_SUPERADMIN_ROLES (ProyectoId, Nombre, Nivel, Descripcion)
    VALUES
        (@ProjSAId, 'SuperAdmin', 1, 'Control total del panel'),
        (@ProjSAId, 'Admin',      2, 'Administrador delegado'),
        (@ProjSAId, 'Auditor',    3, 'Solo lectura');

    -- Roles de Acceso Control
    INSERT INTO TBL_ROCLAND_SUPERADMIN_ROLES (ProyectoId, Nombre, Nivel, Descripcion)
    VALUES
        (@ProjACId, 'Gerente',    1, 'Acceso total al módulo'),
        (@ProjACId, 'Supervisor', 2, 'Gestión operativa, reportes'),
        (@ProjACId, 'Guardia',    3, 'Operación básica: registro de visitantes/proveedores');

    PRINT 'Roles por proyecto insertados.';
END
GO

/* =====================================================================
   15. SEED — VISTAS DEL PANEL SUPERADMIN
   ===================================================================== */

DECLARE @ProjSAId INT =
(
    SELECT Id
    FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS
    WHERE Codigo = 'super-admin'
);

-- ─────────────────────────────────────────────
-- NIVEL 0 — Vistas raíz ACTIVAS
-- ─────────────────────────────────────────────
INSERT INTO TBL_ROCLAND_SUPERADMIN_VISTAS
    (ProyectoId, Codigo, Nombre, Ruta, Icono, EsContenedor, Orden, Activo)
VALUES
    (@ProjSAId, 'SA_DASH',        'Dashboard',          '/dashboard',        'bi-speedometer2',    0, 1, 1),
    (@ProjSAId, 'SA_USUARIOS',    'Usuarios',           '/usuarios',         'bi-people',          1, 1, 1),
    (@ProjSAId, 'SA_PROYECTOS',   'Proyectos',          '/proyectos',        'bi-building-gear',   1, 3, 1),
    (@ProjSAId, 'SA_CTRL_ACCESO', 'Control de Accesos', '/control-accesos',  'bi-lock',            1, 4, 1),
    (@ProjSAId, 'SA_SEGURIDAD',   'Seguridad',          '/seguridad',        'bi-shield-lock',     1, 6, 1);

PRINT 'Vistas raíz activas insertadas.';

-- ─────────────────────────────────────────────
-- IDs de padres
-- ─────────────────────────────────────────────
DECLARE @IdUsuarios   INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_VISTAS WHERE Codigo = 'SA_USUARIOS'    AND ProyectoId = @ProjSAId);
DECLARE @IdProyectos  INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_VISTAS WHERE Codigo = 'SA_PROYECTOS'   AND ProyectoId = @ProjSAId);
DECLARE @IdCtrlAcceso INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_VISTAS WHERE Codigo = 'SA_CTRL_ACCESO' AND ProyectoId = @ProjSAId);
DECLARE @IdSeguridad  INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_VISTAS WHERE Codigo = 'SA_SEGURIDAD'   AND ProyectoId = @ProjSAId);

-- ─────────────────────────────────────────────
-- USUARIOS (ninguno activo → NO SE INSERTAN)
-- ─────────────────────────────────────────────
-- Todos sus hijos tienen Activo = 0

-- ─────────────────────────────────────────────
-- PROYECTOS — Nivel 1
-- ─────────────────────────────────────────────
INSERT INTO TBL_ROCLAND_SUPERADMIN_VISTAS
    (ProyectoId, Codigo, Nombre, Ruta, Icono, VistaPadreId, EsContenedor, Orden, Activo)
VALUES
    (@ProjSAId, 'SA_PROY_LISTADO',      'Listado',               '/proyectos/listado',       'bi-list-ul',        @IdProyectos, 1, 1, 1),
    (@ProjSAId, 'SA_PROY_USUARIOS',     'Usuarios del Proyecto', '/proyectos/usuarios/:id', 'bi-people-fill',    @IdProyectos, 1, 3, 1),
    (@ProjSAId, 'SA_PROY_DELEGACIONES', 'Delegaciones',          '/proyectos/delegaciones', 'bi-file-earmark',   @IdProyectos, 1, 4, 1);

-- Configuración NO se inserta (Activo = 0)
PRINT 'Vistas de Proyectos insertadas.';

-- ─────────────────────────────────────────────
-- CONTROL DE ACCESOS
-- ─────────────────────────────────────────────
INSERT INTO TBL_ROCLAND_SUPERADMIN_VISTAS
    (ProyectoId, Codigo, Nombre, Ruta, Icono, VistaPadreId, EsContenedor, Orden, Activo)
VALUES
    (@ProjSAId, 'SA_CA_VISTAS_USR', 'Vistas por Usuario', '/control-accesos/vistas-usuario', 'bi-eye', @IdCtrlAcceso, 1, 1, 1);

PRINT 'Vistas de Control de Accesos insertadas.';

-- ─────────────────────────────────────────────
-- SEGURIDAD
-- ─────────────────────────────────────────────
INSERT INTO TBL_ROCLAND_SUPERADMIN_VISTAS
    (ProyectoId, Codigo, Nombre, Ruta, Icono, VistaPadreId, EsContenedor, Orden, Activo)
VALUES
    (@ProjSAId, 'SA_SEG_LOGS',     'Logs',     '/seguridad/logs',     'bi-journal-code', @IdSeguridad, 1, 1, 1),
    (@ProjSAId, 'SA_SEG_SESIONES', 'Sesiones', '/seguridad/sesiones', 'bi-key',          @IdSeguridad, 1, 2, 1);

PRINT 'Vistas de Seguridad insertadas.';
GO

select * from tbl_rocland_superadmin_vistas
/* =====================================================================
   Asignar superadmin al proyecto 'super-admin' con rol SuperAdmin
            (idempotente: solo inserta si no existe)
   ===================================================================== */

IF NOT EXISTS (
    SELECT 1
    FROM TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur
    INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u  ON pur.UsuarioId  = u.Id
    INNER JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS p ON pur.ProyectoId = p.Id
    WHERE u.Username = 'Rocland_SA' AND p.Codigo = 'super-admin'
)
BEGIN
    INSERT INTO TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL
        (ProyectoId, UsuarioId, RolId, CreadoPor, FechaCreacion, FechaModificacion, Activo)
    SELECT p.Id, u.Id, r.Id, u.Id, SYSUTCDATETIME(), SYSUTCDATETIME(), 1
    FROM TBL_ROCLAND_SUPERADMIN_USUARIOS u
    CROSS JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS p
    INNER JOIN TBL_ROCLAND_SUPERADMIN_ROLES r
        ON r.ProyectoId = p.Id AND r.Nombre = 'SuperAdmin'
    WHERE u.Username = 'Rocland_SA' AND p.Codigo = 'super-admin';

    PRINT 'Asignación superadmin → proyecto super-admin → rol SuperAdmin creada.';
END
ELSE
    PRINT 'La asignación superadmin → super-admin ya existía.';
GO

/* =====================================================================
   Otorgar acceso total al usuario 'superadmin'
            en TODAS las vistas del proyecto 'super-admin'
   ===================================================================== */

DECLARE @SuperAdminUsrId INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_USUARIOS WHERE Username = 'Rocland_SA');
DECLARE @ProjSAId        INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS WHERE Codigo  = 'super-admin');

-- Insertar acceso para cada vista que aún no tenga registro
INSERT INTO TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO
    (UsuarioId, ProyectoId, VistaId, TieneAcceso, FechaCreacion, FechaModificacion)
SELECT
    @SuperAdminUsrId,
    @ProjSAId,
    v.Id,
    1,
    SYSUTCDATETIME(),
    SYSUTCDATETIME()
FROM TBL_ROCLAND_SUPERADMIN_VISTAS v
WHERE v.ProyectoId = @ProjSAId
  AND NOT EXISTS (
      SELECT 1
      FROM TBL_ROCLAND_SUPERADMIN_USUARIO_VISTAS_ACCESO uva
      WHERE uva.UsuarioId = @SuperAdminUsrId
        AND uva.VistaId   = v.Id
  );

PRINT 'Acceso total otorgado a superadmin en todas las vistas.';
GO

/* =====================================================================
   16. SEED — VISTAS DE ACCESO CONTROL
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_VISTAS
               WHERE ProyectoId = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS WHERE Codigo = 'acceso-control'))
BEGIN
    DECLARE @ProjACId INT = (SELECT Id FROM TBL_ROCLAND_SUPERADMIN_PROYECTOS WHERE Codigo = 'acceso-control');

    INSERT INTO TBL_ROCLAND_SUPERADMIN_VISTAS (ProyectoId, Codigo, Nombre, Ruta, Icono, Orden)
    VALUES
        (@ProjACId, 'AC_DASH',  'Dashboard',   'dashboard',  'bi-grid-1x2',      1),
        (@ProjACId, 'AC_PERS',  'Personas',    'personas',   'bi-person-badge',  2),
        (@ProjACId, 'AC_HIST',  'Historial',   'historial',  'bi-clock-history', 3),
        (@ProjACId, 'AC_USER',  'Usuarios',    'usuarios',   'bi-shield-check',  4),
        (@ProjACId, 'AC_CAT',   'Catálogos',   'catalogos',  'bi-folder',        5),
        (@ProjACId, 'AC_REP',   'Reportes',    'reportes',   'bi-bar-chart',     6);

    PRINT 'Vistas de Acceso Control insertadas.';
END
GO

/* =====================================================================
   17. SEED — ALERTAS DE PRUEBA
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_ALERTAS)
BEGIN
    INSERT INTO TBL_ROCLAND_SUPERADMIN_ALERTAS (Tipo, Titulo, Mensaje, Resuelta)
    VALUES
        ('warning',  'Intentos de acceso fallidos',
         'Se detectaron 5 intentos fallidos desde la IP 192.168.1.45', 0),
        ('info',     'Bienvenido a SuperAdmin v3.0',
         'El orquestador maestro está listo. Configura tus proyectos.', 0);

    PRINT 'Alertas de prueba insertadas.';
END
GO

/* =====================================================================
   18. VISTA ÚTIL — Dashboard de usuarios por proyecto
       Retorna: usuario, proyecto, rol, plataforma, activo
   ===================================================================== */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VW_ROCLAND_SA_USUARIOS_PROYECTOS') AND type = N'V')
EXEC('
CREATE VIEW VW_ROCLAND_SA_USUARIOS_PROYECTOS AS
SELECT
    u.Id              AS UsuarioId,
    u.NombreCompleto,
    u.Username,
    u.Email,
    p.Id              AS ProyectoId,
    p.Codigo          AS ProyectoCodigo,
    p.Nombre          AS ProyectoNombre,
    p.Plataforma,
    r.Nombre          AS Rol,
    r.Nivel           AS NivelRol,
    pur.Activo        AS AccesoActivo,
    pur.FechaCreacion AS FechaAcceso,
    cr.Username       AS AsignadoPor
FROM TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur
JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u   ON pur.UsuarioId  = u.Id
JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS p  ON pur.ProyectoId = p.Id
JOIN TBL_ROCLAND_SUPERADMIN_ROLES r      ON pur.RolId      = r.Id
LEFT JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS cr ON pur.CreadoPor = cr.Id;
');
GO

/* =====================================================================
   10.1 SEED — CONFIGURACIÓN INICIAL
   ===================================================================== */

IF NOT EXISTS (SELECT 1 FROM TBL_ROCLAND_SUPERADMIN_CONFIGURACION WHERE Id = 1)
BEGIN
    INSERT INTO TBL_ROCLAND_SUPERADMIN_CONFIGURACION
        (Id, MaxIntentosFallidos, MinutosBloqueo, ExpiracionRefreshTokenHoras, ExpiracionAccessTokenMinutos, RequiereQRParaMobile)
    VALUES
        (1, 5, 15, 72, 60, 0);
    PRINT 'Configuración inicial del sistema insertada.';
END
GO

PRINT '=== Script ROCLAND SUPERADMIN v3.0 ejecutado correctamente. ===';