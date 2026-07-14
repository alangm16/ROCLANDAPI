-- ============================================================
-- ROCLAND — Sistema de Administración y Catálogo Maestro
-- Flujo completo: Alta > Compra > Recepción > Inventario > Venta > Combos
-- ============================================================

-- 1. CREACIÓN DE LA BASE DE DATOS (Ejecutar primero si es necesario)
-- CREATE DATABASE Rocland;
-- GO
-- USE Rocland;
-- GO

-- ============================================================
-- 2. CATÁLOGOS DE SOPORTE
-- ============================================================

-- Roles de empleado
CREATE TABLE Roles (
    IdRol           INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(30) NOT NULL UNIQUE,
    Activo          BIT NOT NULL DEFAULT 1
);

-- Tipos de sucursal (CEDIS, Sucursal, Almacén)
CREATE TABLE TiposSucursal (
    IdTipoSucursal  INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          NVARCHAR(20) NOT NULL UNIQUE,
    Activo          BIT NOT NULL DEFAULT 1
);

-- Sucursales: incluye CEDIS y las 5 sucursales
CREATE TABLE Sucursales (
    IdSucursal      INT IDENTITY(1,1) PRIMARY KEY,
    Clave           VARCHAR(20) NOT NULL UNIQUE,
    Nombre          NVARCHAR(50) NOT NULL UNIQUE,
    IdTipoSucursal  INT NOT NULL,
    Activo          BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_Sucursal_Tipo FOREIGN KEY (IdTipoSucursal) REFERENCES TiposSucursal(IdTipoSucursal)
);

CREATE INDEX IX_Sucursales_Tipo ON Sucursales (IdTipoSucursal);

-- Empleados
CREATE TABLE Empleados (
    IdEmpleado          INT IDENTITY(1,1) PRIMARY KEY,
    Nombre              VARCHAR(120) NOT NULL,
    Puesto              VARCHAR(60) NOT NULL,
    IdRol               INT NOT NULL,
    IdSucursal          INT NOT NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    CONSTRAINT FK_Rol_Empleado FOREIGN KEY (IdRol) REFERENCES Roles(IdRol),
    CONSTRAINT FK_Sucursal_Empleado FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal)
);

-- Departamentos
CREATE TABLE Departamentos (
    IdDepartamento      INT IDENTITY(1,1) PRIMARY KEY,
    Codigo              VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL UNIQUE,
    Descripcion         NVARCHAR(100) NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Categorías
CREATE TABLE Categorias (
    IdCategoria         INT IDENTITY(1,1) PRIMARY KEY,
    IdDepartamento      INT NOT NULL,
    Codigo              VARCHAR(20) NOT NULL,
    Nombre              NVARCHAR(50) NOT NULL,
    Descripcion         NVARCHAR(100) NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    CONSTRAINT FK_Departamento_Categoria FOREIGN KEY (IdDepartamento) REFERENCES Departamentos(IdDepartamento),
    CONSTRAINT UQ_Categoria_Departamento UNIQUE (IdDepartamento, Nombre),
    CONSTRAINT UQ_Categoria_Codigo UNIQUE (IdDepartamento, Codigo)
);
CREATE INDEX IX_Categorias_Departamento ON Categorias (IdDepartamento);

-- Familias
CREATE TABLE Familias (
    IdFamilia           INT IDENTITY(1,1) PRIMARY KEY,
    IdCategoria         INT NOT NULL,
    Codigo              VARCHAR(20) NOT NULL,
    Nombre              NVARCHAR(50) NOT NULL,
    Descripcion         NVARCHAR(100) NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    CONSTRAINT FK_Familia_Categoria FOREIGN KEY (IdCategoria) REFERENCES Categorias(IdCategoria),
    CONSTRAINT UQ_Familia_Categoria UNIQUE (IdCategoria, Nombre),
    CONSTRAINT UQ_Familia_Codigo UNIQUE (IdCategoria, Codigo)
);
CREATE INDEX IX_Familias_Categoria ON Familias (IdCategoria);

-- Marcas
CREATE TABLE Marcas (
    IdMarca             INT IDENTITY(1,1) PRIMARY KEY,
    Codigo              VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL UNIQUE,
    AutorizadoPor       INT NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Tipos de Producto (Atún, Arroz, etc.)
CREATE TABLE TiposProducto (
    IdTipoProducto      INT IDENTITY(1,1) PRIMARY KEY,
    Codigo              VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL UNIQUE,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Tipos de Variante (Agua, Aceite, Chipotle...)
CREATE TABLE TiposVariante (
    IdTipoVariante      INT IDENTITY(1,1) PRIMARY KEY,
    Codigo              VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL UNIQUE,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Variantes concretas dentro del tipo
CREATE TABLE Variantes (
    IdVariante          INT IDENTITY(1,1) PRIMARY KEY,
    IdTipoVariante      INT NOT NULL,
    Codigo              VARCHAR(20) NOT NULL,
    Nombre              NVARCHAR(50) NOT NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    CONSTRAINT FK_Variantes_Tipo FOREIGN KEY (IdTipoVariante) REFERENCES TiposVariante(IdTipoVariante),
    CONSTRAINT UQ_Variante_Tipo_Codigo UNIQUE (IdTipoVariante, Codigo),
    CONSTRAINT UQ_Variante_Tipo_Nombre UNIQUE (IdTipoVariante, Nombre)
);

-- Clasificaciones de medida (Peso, Volumen, Unidad)
CREATE TABLE ClasificacionesMedida (
    IdClasificacionMedida INT IDENTITY(1,1) PRIMARY KEY,
    Codigo                VARCHAR(20) NOT NULL UNIQUE,
    Nombre                NVARCHAR(50) NOT NULL UNIQUE,
    Activo                BIT NOT NULL DEFAULT 1
);

-- Unidades de medida
CREATE TABLE UnidadesMedida (
    IdUnidadMedida      INT IDENTITY(1,1) PRIMARY KEY,
    IdClasificacionMedida INT NOT NULL,
    Codigo              VARCHAR(10) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL,
    Simbolo             NVARCHAR(10) NOT NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_UOM_Clasificacion FOREIGN KEY (IdClasificacionMedida) REFERENCES ClasificacionesMedida(IdClasificacionMedida)
);

-- Impuestos
CREATE TABLE Impuestos (
    IdImpuesto          INT IDENTITY(1,1) PRIMARY KEY,
    Clave               VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(50) NOT NULL,
    TipoCalculo         CHAR(1) NOT NULL CHECK (TipoCalculo IN ('P','F','E')),
    Tasa                DECIMAL(10,4) NOT NULL,
    IncluidoEnPrecio    BIT NOT NULL DEFAULT 0,
    FechaInicioVigencia DATE NOT NULL,
    FechaFinVigencia    DATE NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

-- Proveedores
CREATE TABLE Proveedores (
    IdProveedor         INT IDENTITY(1,1) PRIMARY KEY,
    Codigo              VARCHAR(20) NOT NULL UNIQUE,
    Nombre              NVARCHAR(80) NOT NULL,
    RFC                 VARCHAR(15) NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    CONSTRAINT UQ_Proveedor_Codigo UNIQUE (Codigo)
);
CREATE UNIQUE INDEX UQ_Proveedor_RFC ON Proveedores (RFC) WHERE RFC IS NOT NULL;

-- Claves SAT
CREATE TABLE ClaveSat (
    IdClaveSat          INT IDENTITY(1,1) PRIMARY KEY,
    Clave               VARCHAR(20) NOT NULL UNIQUE,
    Descripcion         NVARCHAR(150) NULL,
    PalabraSimilar      NVARCHAR(25) NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);
CREATE INDEX IX_ClaveSat_Descripcion ON ClaveSat (Descripcion);
CREATE INDEX IX_ClaveSat_PalabraSimilar ON ClaveSat (PalabraSimilar);

-- ============================================================
-- 3. MAESTRO DE ARTÍCULOS
-- ============================================================
CREATE TABLE Articulos (
    IdArticulo              INT IDENTITY(1,1) PRIMARY KEY,
    CodBarras               VARCHAR(30) NOT NULL UNIQUE,
    DescripcionLarga        VARCHAR(160) NOT NULL,
    DescripcionCorta        VARCHAR(30) NOT NULL,
    -- Taxonomía
    IdDepartamento          INT NOT NULL,
    IdCategoria             INT NOT NULL,
    IdFamilia               INT NOT NULL,
    IdMarca                 INT NOT NULL,
    -- Constructor
    IdTipo                  INT NOT NULL,
    IdVariante              INT NULL,
    Cantidad                DECIMAL(10,3) NOT NULL,
    IdUnidadMedida          INT NOT NULL,
    -- Financiero
    CostoCompra             DECIMAL(12,4) NOT NULL DEFAULT 0,
    PrecioVenta             DECIMAL(12,4) NOT NULL DEFAULT 0,
    IdImpuesto              INT NOT NULL,
    IdClaveSat              INT NULL,
    -- Logístico
    EsPesable               BIT NOT NULL DEFAULT 0,
    -- Presentaciones por defecto (se llenan vía trigger)
    IdPresentacionEntrada   INT NULL,
    IdPresentacionSalida    INT NULL,
    -- Auditoría
    Activo                  BIT NOT NULL DEFAULT 1,
    FechaCreacion           DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion      DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion         INT NULL,
    UsuarioActualizacion    INT NULL,

    FOREIGN KEY (IdDepartamento) REFERENCES Departamentos(IdDepartamento),
    FOREIGN KEY (IdCategoria)    REFERENCES Categorias(IdCategoria),
    FOREIGN KEY (IdFamilia)      REFERENCES Familias(IdFamilia),
    FOREIGN KEY (IdMarca)        REFERENCES Marcas(IdMarca),
    FOREIGN KEY (IdTipo)         REFERENCES TiposProducto(IdTipoProducto),
    FOREIGN KEY (IdVariante)     REFERENCES Variantes(IdVariante),
    FOREIGN KEY (IdUnidadMedida) REFERENCES UnidadesMedida(IdUnidadMedida),
    FOREIGN KEY (IdImpuesto)     REFERENCES Impuestos(IdImpuesto),
    FOREIGN KEY (IdClaveSat)     REFERENCES ClaveSat(IdClaveSat)
);

-- Índices de búsqueda
CREATE INDEX IX_Articulos_CodBarras ON Articulos (CodBarras);
CREATE INDEX IX_Articulos_DescripcionLarga ON Articulos (DescripcionLarga);

-- ============================================================
-- 4. PRESENTACIONES Y EMPAQUES
-- ============================================================
CREATE TABLE TiposEmpaque (
    IdTipoEmpaque       INT IDENTITY(1,1) PRIMARY KEY,
    Nombre              VARCHAR(30) NOT NULL UNIQUE,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Permisos de uso (POS, Recepción CEDIS, Venta Mayoreo, etc.)
CREATE TABLE PermisosUso (
    IdPermisoUso        INT IDENTITY(1,1) PRIMARY KEY,
    Nombre              VARCHAR(20) NOT NULL UNIQUE,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- Relación Presentaciones (el motor de conversión)
CREATE TABLE RelacionPresentaciones (
    IdPresentacion          INT IDENTITY(1,1) PRIMARY KEY,
    IdArticulo              INT NOT NULL,
    CodigoBarrasEscaneado   VARCHAR(30) NOT NULL UNIQUE,
    IdTipoEmpaque           INT NOT NULL,
    FactorConversionPz      INT NOT NULL CHECK (FactorConversionPz >= 1),
    IdPermisoUso            INT NOT NULL,   -- Este diseño usa un solo permiso; si se requieren múltiples, se podría añadir una tabla de cruce
    LargoCm                 DECIMAL(8,2) NULL,
    AnchoCm                 DECIMAL(8,2) NULL,
    AltoCm                  DECIMAL(8,2) NULL,
    PesoKg                  DECIMAL(8,3) NULL,
    Activo                  BIT NOT NULL DEFAULT 1,
    FechaAlta               DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (IdArticulo)    REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdTipoEmpaque) REFERENCES TiposEmpaque(IdTipoEmpaque),
    FOREIGN KEY (IdPermisoUso)  REFERENCES PermisosUso(IdPermisoUso)
);

CREATE INDEX IX_RelPres_CodBarras ON RelacionPresentaciones (CodigoBarrasEscaneado);
CREATE INDEX IX_RelPres_Articulo ON RelacionPresentaciones (IdArticulo);

-- FK diferidas del Maestro hacia Presentaciones (se agregan después de existir ambas tablas)
ALTER TABLE Articulos
    ADD CONSTRAINT FK_Articulo_PresentacionEntrada FOREIGN KEY (IdPresentacionEntrada) REFERENCES RelacionPresentaciones(IdPresentacion);
ALTER TABLE Articulos
    ADD CONSTRAINT FK_Articulo_PresentacionSalida  FOREIGN KEY (IdPresentacionSalida)  REFERENCES RelacionPresentaciones(IdPresentacion);

-- ============================================================
-- 5. COSTOS POR PROVEEDOR
-- ============================================================
CREATE TABLE CostosProveedor (
    IdCostoProveedor    INT IDENTITY(1,1) PRIMARY KEY,
    IdArticulo          INT NOT NULL,
    IdProveedor         INT NOT NULL,
    IdPresentacion      INT NOT NULL,
    CostoUnitarioPieza  DECIMAL(12,4) NOT NULL,
    VigenteDesde        DATE NOT NULL,
    VigenteHasta        DATE NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL,
    FOREIGN KEY (IdArticulo)    REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdProveedor)   REFERENCES Proveedores(IdProveedor),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion)
);

-- ============================================================
-- 6. STOCK ACTUAL (por artículo y sucursal, siempre en piezas)
-- ============================================================
CREATE TABLE StockActual (
    IdArticulo              INT NOT NULL,
    IdSucursal              INT NOT NULL,
    ExistenciaPiezas        DECIMAL(12,3) NOT NULL DEFAULT 0,
    CostoPromedioUnitario   DECIMAL(12,4) NOT NULL DEFAULT 0,
    UltimaActualizacion     DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_StockActual PRIMARY KEY (IdArticulo, IdSucursal),
    FOREIGN KEY (IdArticulo) REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal)
);

-- ============================================================
-- 7. TIPOS DE MOVIMIENTO (catálogo separado, sin ENUM)
-- ============================================================
CREATE TABLE TipoMovimiento (
    IdTipoMovimiento    INT IDENTITY(1,1) PRIMARY KEY,
    Nombre              VARCHAR(30) NOT NULL UNIQUE,
    Activo              BIT NOT NULL DEFAULT 1,
    FechaCreacion       DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaActualizacion  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    UsuarioCreacion     INT NULL,
    UsuarioActualizacion INT NULL
);

-- ============================================================
-- 8. KARDEX DE INVENTARIO
-- ============================================================
CREATE TABLE KardexInventario (
    IdKardex                    INT IDENTITY(1,1) PRIMARY KEY,
    IdArticulo                  INT NOT NULL,
    IdSucursal                  INT NOT NULL,
    IdTipoMovimiento            INT NOT NULL,
    CantidadPiezas              DECIMAL(12,3) NOT NULL CHECK (CantidadPiezas > 0),
    SaldoPiezasResultante       DECIMAL(12,3) NOT NULL,
    FolioReferencia             VARCHAR(30) NULL,
    IdPresentacionEscaneada     INT NULL,
    CostoUnitarioMovimiento     DECIMAL(12,4) NULL,
    FechaMovimiento             DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    IdEmpleado                  INT NOT NULL,
    FOREIGN KEY (IdArticulo)       REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdSucursal)       REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdTipoMovimiento) REFERENCES TipoMovimiento(IdTipoMovimiento),
    FOREIGN KEY (IdPresentacionEscaneada) REFERENCES RelacionPresentaciones(IdPresentacion),
    FOREIGN KEY (IdEmpleado)       REFERENCES Empleados(IdEmpleado)
);

CREATE INDEX IX_Kardex_ArticuloSucursal ON KardexInventario (IdArticulo, IdSucursal);
CREATE INDEX IX_Kardex_Fecha ON KardexInventario (FechaMovimiento);
CREATE INDEX IX_Kardex_Tipo ON KardexInventario (IdTipoMovimiento);
CREATE INDEX IX_Kardex_Folio ON KardexInventario (FolioReferencia);

-- ============================================================
-- 9. KITS / BREAK-PACKS (cajas con productos diferentes)
-- ============================================================
CREATE TABLE KitsComponentes (
    IdKit                   INT IDENTITY(1,1) PRIMARY KEY,
    IdPresentacionPadre     INT NOT NULL,
    IdArticuloHijo          INT NOT NULL,
    CantidadAportada        INT NOT NULL CHECK (CantidadAportada > 0),
    AplicaEn                VARCHAR(15) NOT NULL DEFAULT 'Venta' CHECK (AplicaEn IN ('Recepcion','Venta','Ambos')),
    PctCosto                DECIMAL(5,4) NOT NULL DEFAULT 0.0000,
    FOREIGN KEY (IdPresentacionPadre) REFERENCES RelacionPresentaciones(IdPresentacion),
    FOREIGN KEY (IdArticuloHijo)      REFERENCES Articulos(IdArticulo),
    CONSTRAINT UQ_Kit_Hijo UNIQUE (IdPresentacionPadre, IdArticuloHijo)
);

-- ============================================================
-- 10. PROMOCIONES POR PRESENTACIÓN (mismo EAN, factor extra por temporada)
-- ============================================================
CREATE TABLE PromocionesPresentacion (
    IdPromo                 INT IDENTITY(1,1) PRIMARY KEY,
    IdPresentacion          INT NOT NULL,
    Descripcion             NVARCHAR(120) NOT NULL,
    FactorPromo             INT NOT NULL CHECK (FactorPromo > 1),
    VigenteDesde            DATE NOT NULL,
    VigenteHasta            DATE NOT NULL,
    Activo                  BIT NOT NULL DEFAULT 1,
    IdEmpleadoAutorizo      INT NOT NULL,
    FechaAlta               DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion),
    FOREIGN KEY (IdEmpleadoAutorizo) REFERENCES Empleados(IdEmpleado),
    CONSTRAINT UQ_Promo_Presentacion_Fecha UNIQUE (IdPresentacion, VigenteDesde)
);
CREATE INDEX IX_Promo_Fecha ON PromocionesPresentacion (IdPresentacion, VigenteDesde, VigenteHasta);

-- ============================================================
-- 11. ESTADOS / TIPOS DE CATÁLOGO (reemplazan ENUM)
-- ============================================================
CREATE TABLE EstatusOC (
    IdEstatusOC     INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE EstatusRecepcion (
    IdEstatusRecepcion INT IDENTITY(1,1) PRIMARY KEY,
    Nombre              VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE EstatusTraspaso (
    IdEstatusTraspaso INT IDENTITY(1,1) PRIMARY KEY,
    Nombre            VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE EstatusVenta (
    IdEstatusVenta  INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE CanalVenta (
    IdCanalVenta    INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE TipoDevolucion (
    IdTipoDevolucion INT IDENTITY(1,1) PRIMARY KEY,
    Nombre           VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE TipoAjuste (
    IdTipoAjuste    INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(20) NOT NULL UNIQUE
);

CREATE TABLE EstatusCombo (
    IdEstatusCombo  INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(15) NOT NULL UNIQUE
);

CREATE TABLE TipoTransformacion (
    IdTipoTransformacion INT IDENTITY(1,1) PRIMARY KEY,
    Nombre               VARCHAR(50) NOT NULL UNIQUE
);

-- ============================================================
-- 12. ÓRDENES DE COMPRA
-- ============================================================
CREATE TABLE OrdenesCompra (
    IdOC                    INT IDENTITY(1,1) PRIMARY KEY,
    IdProveedor             INT NOT NULL,
    IdSucursalDestino       INT NOT NULL,
    FolioOC                 VARCHAR(30) NOT NULL UNIQUE,
    FechaEmision            DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaEntregaEsperada    DATE NULL,
    IdEstatusOC             INT NOT NULL DEFAULT 1,   -- 1 = 'Borrador'
    Observaciones           NVARCHAR(MAX) NULL,
    IdEmpleadoGenera        INT NOT NULL,
    FOREIGN KEY (IdProveedor)       REFERENCES Proveedores(IdProveedor),
    FOREIGN KEY (IdSucursalDestino) REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEstatusOC)       REFERENCES EstatusOC(IdEstatusOC),
    FOREIGN KEY (IdEmpleadoGenera)  REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE OrdenesCompraDetalle (
    IdDetalle           INT IDENTITY(1,1) PRIMARY KEY,
    IdOC                INT NOT NULL,
    IdPresentacion      INT NOT NULL,
    CantidadEmpaques    INT NOT NULL CHECK (CantidadEmpaques > 0),
    CostoUnitarioPieza  DECIMAL(12,4) NOT NULL,
    PiezasEsperadas     AS (CantidadEmpaques),   -- se actualizará en recepción
    FOREIGN KEY (IdOC)           REFERENCES OrdenesCompra(IdOC),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion),
    CONSTRAINT UQ_OC_Detalle UNIQUE (IdOC, IdPresentacion)
);

-- ============================================================
-- 13. RECEPCIONES
-- ============================================================
CREATE TABLE OrdenesRecepcion (
    IdRecepcion             INT IDENTITY(1,1) PRIMARY KEY,
    IdOC                    INT NULL,
    IdProveedor             INT NOT NULL,
    IdSucursal              INT NOT NULL,
    FolioFacturaProveedor   VARCHAR(40) NULL,
    FolioRecepcion          VARCHAR(30) NOT NULL UNIQUE,
    IdEstatusRecepcion      INT NOT NULL DEFAULT 1,
    FechaRecepcion          DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    RequerioAutorizacion    BIT NOT NULL DEFAULT 0,
    IdGerenteAutorizo       INT NULL,
    Observaciones           NVARCHAR(MAX) NULL,
    IdEmpleadoRecepcion     INT NOT NULL,
    FOREIGN KEY (IdOC)               REFERENCES OrdenesCompra(IdOC),
    FOREIGN KEY (IdProveedor)        REFERENCES Proveedores(IdProveedor),
    FOREIGN KEY (IdSucursal)         REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEstatusRecepcion) REFERENCES EstatusRecepcion(IdEstatusRecepcion),
    FOREIGN KEY (IdGerenteAutorizo)  REFERENCES Empleados(IdEmpleado),
    FOREIGN KEY (IdEmpleadoRecepcion) REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE OrdenesRecepcionDetalle (
    IdDetalle               INT IDENTITY(1,1) PRIMARY KEY,
    IdRecepcion             INT NOT NULL,
    IdPresentacion          INT NOT NULL,
    IdPromoAplicada         INT NULL,
    CantidadEmpaques        INT NOT NULL CHECK (CantidadEmpaques > 0),
    FactorUsado             INT NOT NULL CHECK (FactorUsado >= 1),
    PiezasCalculadas        AS (CantidadEmpaques * FactorUsado) PERSISTED,
    CostoUnitarioFactura    DECIMAL(12,4) NOT NULL,
    EsKit                   BIT NOT NULL DEFAULT 0,
    FOREIGN KEY (IdRecepcion)    REFERENCES OrdenesRecepcion(IdRecepcion),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion),
    FOREIGN KEY (IdPromoAplicada) REFERENCES PromocionesPresentacion(IdPromo)
);

-- ============================================================
-- 14. TRASPASOS ENTRE SUCURSALES
-- ============================================================
CREATE TABLE Traspasos (
    IdTraspaso              INT IDENTITY(1,1) PRIMARY KEY,
    FolioTraspaso           VARCHAR(30) NOT NULL UNIQUE,
    IdSucursalOrigen        INT NOT NULL,
    IdSucursalDestino       INT NOT NULL,
    FechaSolicitud          DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaDespacho           DATETIME2 NULL,
    FechaRecepcion          DATETIME2 NULL,
    IdEstatusTraspaso       INT NOT NULL DEFAULT 1,
    IdEmpleadoSolicita      INT NOT NULL,
    IdEmpleadoDespacha      INT NULL,
    IdEmpleadoRecibe        INT NULL,
    Observaciones           NVARCHAR(MAX) NULL,
    FOREIGN KEY (IdSucursalOrigen)   REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdSucursalDestino)  REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEstatusTraspaso)  REFERENCES EstatusTraspaso(IdEstatusTraspaso),
    FOREIGN KEY (IdEmpleadoSolicita) REFERENCES Empleados(IdEmpleado),
    FOREIGN KEY (IdEmpleadoDespacha) REFERENCES Empleados(IdEmpleado),
    FOREIGN KEY (IdEmpleadoRecibe)   REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE TraspasosDetalle (
    IdDetalle           INT IDENTITY(1,1) PRIMARY KEY,
    IdTraspaso          INT NOT NULL,
    IdArticulo          INT NOT NULL,
    IdPresentacion      INT NOT NULL,
    CantidadEmpaques    INT NOT NULL CHECK (CantidadEmpaques > 0),
    FactorUsado         INT NOT NULL,
    PiezasCalculadas    AS (CantidadEmpaques * FactorUsado) PERSISTED,
    PiezasRecibidas     INT NULL,
    FOREIGN KEY (IdTraspaso)     REFERENCES Traspasos(IdTraspaso),
    FOREIGN KEY (IdArticulo)     REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion)
);

-- ============================================================
-- 15. VENTAS
-- ============================================================
CREATE TABLE Ventas (
    IdVenta             BIGINT IDENTITY(1,1) PRIMARY KEY,
    IdSucursal          INT NOT NULL,
    FolioVenta          VARCHAR(30) NOT NULL UNIQUE,
    IdCanalVenta        INT NOT NULL,
    FechaVenta          DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Subtotal            DECIMAL(12,4) NOT NULL DEFAULT 0,
    Impuestos           DECIMAL(12,4) NOT NULL DEFAULT 0,
    Total               DECIMAL(12,4) NOT NULL DEFAULT 0,
    IdEstatusVenta      INT NOT NULL DEFAULT 1,
    IdEmpleadoCajero    INT NOT NULL,
    FOREIGN KEY (IdSucursal)     REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdCanalVenta)   REFERENCES CanalVenta(IdCanalVenta),
    FOREIGN KEY (IdEstatusVenta) REFERENCES EstatusVenta(IdEstatusVenta),
    FOREIGN KEY (IdEmpleadoCajero) REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE VentasDetalle (
    IdDetalle           BIGINT IDENTITY(1,1) PRIMARY KEY,
    IdVenta             BIGINT NOT NULL,
    IdArticulo          INT NULL,
    IdCombo             INT NULL,
    IdPresentacion      INT NULL,
    Cantidad            DECIMAL(12,3) NOT NULL CHECK (Cantidad > 0),
    FactorConversion    INT NOT NULL DEFAULT 1,
    PiezasAfectadas     AS (Cantidad * FactorConversion) PERSISTED,
    PrecioUnitario      DECIMAL(12,4) NOT NULL,
    CostoUnitario       DECIMAL(12,4) NOT NULL,
    Descuento           DECIMAL(12,4) NOT NULL DEFAULT 0,
    ImpuestoAplicado    DECIMAL(12,4) NOT NULL DEFAULT 0,
    TotalLinea          AS ((Cantidad * PrecioUnitario) - Descuento + ImpuestoAplicado) PERSISTED,
    FOREIGN KEY (IdVenta)        REFERENCES Ventas(IdVenta),
    FOREIGN KEY (IdArticulo)     REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdCombo)        REFERENCES CombosArmados(IdCombo),   -- ver abajo
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion),
    CONSTRAINT CK_DetalleVenta_ArticuloCombo CHECK (
        (IdArticulo IS NOT NULL AND IdCombo IS NULL) OR
        (IdArticulo IS NULL     AND IdCombo IS NOT NULL)
    )
);

-- ============================================================
-- 16. COMBOS ARMADOS EN SUCURSAL
-- ============================================================
CREATE TABLE CombosArmados (
    IdCombo                 INT IDENTITY(1,1) PRIMARY KEY,
    IdSucursal              INT NOT NULL,
    Nombre                  NVARCHAR(120) NOT NULL,
    Descripcion             NVARCHAR(MAX) NULL,
    PrecioVenta             DECIMAL(12,4) NOT NULL,
    CostoCalculado          DECIMAL(12,4) NULL,
    MargenCalculado         AS (CASE WHEN PrecioVenta > 0 THEN (PrecioVenta - CostoCalculado) / PrecioVenta ELSE NULL END) PERSISTED,
    FechaArmado             DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FechaVigenciaHasta      DATE NULL,
    CantidadArmada          INT NOT NULL CHECK (CantidadArmada > 0),
    CantidadVendida         INT NOT NULL DEFAULT 0,
    IdEstatusCombo          INT NOT NULL DEFAULT 1,
    CodigoCombo             VARCHAR(30) NOT NULL UNIQUE,
    IdEmpleadoArma          INT NOT NULL,
    IdEmpleadoDesarma       INT NULL,
    FechaDesarmado          DATETIME2 NULL,
    MotivoDesarmado         NVARCHAR(200) NULL,
    FOREIGN KEY (IdSucursal)     REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEstatusCombo) REFERENCES EstatusCombo(IdEstatusCombo),
    FOREIGN KEY (IdEmpleadoArma) REFERENCES Empleados(IdEmpleado),
    FOREIGN KEY (IdEmpleadoDesarma) REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE CombosArmadosDetalle (
    IdDetalle               INT IDENTITY(1,1) PRIMARY KEY,
    IdCombo                 INT NOT NULL,
    IdArticulo              INT NOT NULL,
    CantidadPorCombo        INT NOT NULL CHECK (CantidadPorCombo > 0),
    CostoUnitarioAlArmar    DECIMAL(12,4) NOT NULL,
    FOREIGN KEY (IdCombo)    REFERENCES CombosArmados(IdCombo),
    FOREIGN KEY (IdArticulo) REFERENCES Articulos(IdArticulo),
    CONSTRAINT UQ_Combo_Articulo UNIQUE (IdCombo, IdArticulo)
);
-- FK diferida para VentasDetalle hacia CombosArmados
ALTER TABLE VentasDetalle
    ADD CONSTRAINT FK_VentasDetalle_Combo FOREIGN KEY (IdCombo) REFERENCES CombosArmados(IdCombo);

-- ============================================================
-- 17. DEVOLUCIONES
-- ============================================================
CREATE TABLE Devoluciones (
    IdDevolucion        INT IDENTITY(1,1) PRIMARY KEY,
    IdVenta             BIGINT NULL,
    IdRecepcion         INT NULL,
    IdTipoDevolucion    INT NOT NULL,
    IdSucursal          INT NOT NULL,
    FolioDevolucion     VARCHAR(30) NOT NULL UNIQUE,
    Fecha               DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Motivo              NVARCHAR(200) NOT NULL,
    IdEmpleado          INT NOT NULL,
    FOREIGN KEY (IdVenta)          REFERENCES Ventas(IdVenta),
    FOREIGN KEY (IdRecepcion)      REFERENCES OrdenesRecepcion(IdRecepcion),
    FOREIGN KEY (IdTipoDevolucion) REFERENCES TipoDevolucion(IdTipoDevolucion),
    FOREIGN KEY (IdSucursal)       REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEmpleado)       REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE DevolucionesDetalle (
    IdDetalle           INT IDENTITY(1,1) PRIMARY KEY,
    IdDevolucion        INT NOT NULL,
    IdArticulo          INT NOT NULL,
    IdPresentacion      INT NOT NULL,
    CantidadEmpaques    INT NOT NULL CHECK (CantidadEmpaques > 0),
    FactorUsado         INT NOT NULL,
    PiezasCalculadas    AS (CantidadEmpaques * FactorUsado) PERSISTED,
    CostoUnitario       DECIMAL(12,4) NOT NULL,
    FOREIGN KEY (IdDevolucion)  REFERENCES Devoluciones(IdDevolucion),
    FOREIGN KEY (IdArticulo)    REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdPresentacion) REFERENCES RelacionPresentaciones(IdPresentacion)
);

-- ============================================================
-- 18. AJUSTES DE INVENTARIO
-- ============================================================
CREATE TABLE AjustesInventario (
    IdAjuste                INT IDENTITY(1,1) PRIMARY KEY,
    IdSucursal              INT NOT NULL,
    FolioAjuste             VARCHAR(30) NOT NULL UNIQUE,
    IdTipoAjuste            INT NOT NULL,
    Motivo                  NVARCHAR(200) NOT NULL,
    Fecha                   DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    RequirioAutorizacion    BIT NOT NULL DEFAULT 0,
    IdGerenteAutorizo       INT NULL,
    IdEmpleado              INT NOT NULL,
    FOREIGN KEY (IdSucursal)       REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdTipoAjuste)     REFERENCES TipoAjuste(IdTipoAjuste),
    FOREIGN KEY (IdGerenteAutorizo) REFERENCES Empleados(IdEmpleado),
    FOREIGN KEY (IdEmpleado)       REFERENCES Empleados(IdEmpleado)
);

CREATE TABLE AjustesInventarioDetalle (
    IdDetalle           INT IDENTITY(1,1) PRIMARY KEY,
    IdAjuste            INT NOT NULL,
    IdArticulo          INT NOT NULL,
    Piezas              DECIMAL(12,3) NOT NULL CHECK (Piezas > 0),
    CostoUnitario       DECIMAL(12,4) NOT NULL,
    FOREIGN KEY (IdAjuste)   REFERENCES AjustesInventario(IdAjuste),
    FOREIGN KEY (IdArticulo) REFERENCES Articulos(IdArticulo)
);

-- ============================================================
-- 19. TRANSFORMACIONES (Auditoría de armados/desarmados)
-- ============================================================
CREATE TABLE Transformaciones (
    IdTransformacion    INT IDENTITY(1,1) PRIMARY KEY,
    IdTipoTransformacion INT NOT NULL,
    IdReferencia        INT NOT NULL,   -- IdCombo, IdRecepcion, etc.
    IdSucursal          INT NOT NULL,
    FolioAjuste         VARCHAR(30) NOT NULL UNIQUE,
    Fecha               DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    IdEmpleado          INT NOT NULL,
    Observaciones       NVARCHAR(MAX) NULL,
    FOREIGN KEY (IdTipoTransformacion) REFERENCES TipoTransformacion(IdTipoTransformacion),
    FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEmpleado) REFERENCES Empleados(IdEmpleado)
);

-- ============================================================
-- 20. ETIQUETAS RC (Empaques ciegos)
-- ============================================================
CREATE TABLE EtiquetasRC (
    IdEtiquetaRC        INT IDENTITY(1,1) PRIMARY KEY,
    CodigoRC            VARCHAR(30) NOT NULL UNIQUE,
    IdArticulo          INT NOT NULL,
    CantidadPiezas      INT NOT NULL CHECK (CantidadPiezas > 1),
    IdSucursal          INT NOT NULL,
    FechaGeneracion     DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    IdEmpleado          INT NOT NULL,
    Activo              BIT NOT NULL DEFAULT 1,
    FOREIGN KEY (IdArticulo) REFERENCES Articulos(IdArticulo),
    FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal),
    FOREIGN KEY (IdEmpleado) REFERENCES Empleados(IdEmpleado)
);

-- ============================================================
-- 21. TRIGGERS
-- ============================================================

-- T1: Alerta de desviación de costo >15% al insertar detalle de recepción
CREATE TRIGGER trg_alerta_costo_desviacion
ON OrdenesRecepcionDetalle
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @costoHistorico DECIMAL(12,4);
    DECLARE @variacion       DECIMAL(10,4);
    DECLARE @costoFactura    DECIMAL(12,4);
    DECLARE @idPresentacion  INT;
    DECLARE @idRecepcion     INT;

    SELECT @costoFactura   = CostoUnitarioFactura,
           @idPresentacion = IdPresentacion,
           @idRecepcion    = IdRecepcion
    FROM inserted;

    SELECT @costoHistorico = sa.CostoPromedioUnitario
    FROM RelacionPresentaciones rp
    JOIN StockActual sa         ON sa.IdArticulo  = rp.IdArticulo
    JOIN OrdenesRecepcion ore   ON ore.IdRecepcion = @idRecepcion
    WHERE rp.IdPresentacion = @idPresentacion
      AND sa.IdSucursal     = ore.IdSucursal;

    IF @costoHistorico IS NOT NULL AND @costoHistorico > 0
    BEGIN
        SET @variacion = ABS(@costoFactura - @costoHistorico) / @costoHistorico;
        IF @variacion > 0.15
        BEGIN
            RAISERROR('ALERTA_COSTO: Desviación >15%% detectada. Requiere autorización.', 16, 1);
            RETURN;
        END
    END

    INSERT INTO OrdenesRecepcionDetalle
        (IdRecepcion, IdPresentacion, IdPromoAplicada, CantidadEmpaques,
         FactorUsado, CostoUnitarioFactura, EsKit)
    SELECT IdRecepcion, IdPresentacion, IdPromoAplicada, CantidadEmpaques,
           FactorUsado, CostoUnitarioFactura, EsKit
    FROM inserted;
END;
GO

-- T2: Asignar defaults de entrada/salida al registrar una presentación
CREATE TRIGGER trg_asignar_defaults_presentacion
ON RelacionPresentaciones
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- Default entrada: primer código con permiso "Recepcion CEDIS"
    UPDATE a
    SET a.IdPresentacionEntrada = i.IdPresentacion
    FROM Articulos a
    JOIN inserted i ON i.IdArticulo = a.IdArticulo
    WHERE EXISTS (
        SELECT 1 FROM PermisosUso pu WHERE pu.IdPermisoUso = i.IdPermisoUso AND pu.Nombre = 'Recepcion CEDIS'
    )
    AND a.IdPresentacionEntrada IS NULL;

    -- Default salida: primer código con permiso "POS"
    UPDATE a
    SET a.IdPresentacionSalida = i.IdPresentacion
    FROM Articulos a
    JOIN inserted i ON i.IdArticulo = a.IdArticulo
    WHERE EXISTS (
        SELECT 1 FROM PermisosUso pu WHERE pu.IdPermisoUso = i.IdPermisoUso AND pu.Nombre = 'POS'
    )
    AND a.IdPresentacionSalida IS NULL;
END;
GO

-- T3: Al vender un combo, descarga kardex de cada componente
CREATE TRIGGER trg_venta_combo_kardex
ON VentasDetalle
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM inserted WHERE IdCombo IS NOT NULL) RETURN;

    DECLARE @idCombo        INT;
    DECLARE @cantidadCombos DECIMAL(12,3);
    DECLARE @idSucursal     INT;
    DECLARE @idVenta        BIGINT;
    DECLARE @idEmpleado     INT;

    SELECT @idCombo        = i.IdCombo,
           @cantidadCombos = i.Cantidad,
           @idVenta        = i.IdVenta
    FROM inserted i WHERE i.IdCombo IS NOT NULL;

    SELECT @idSucursal = v.IdSucursal,
           @idEmpleado  = v.IdEmpleadoCajero
    FROM Ventas v WHERE v.IdVenta = @idVenta;

    INSERT INTO KardexInventario
        (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
         SaldoPiezasResultante, FolioReferencia, IdEmpleado)
    SELECT
        cd.IdArticulo,
        @idSucursal,
        (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Venta'),
        cd.CantidadPorCombo * @cantidadCombos,
        ISNULL(sa.ExistenciaPiezas, 0) - (cd.CantidadPorCombo * @cantidadCombos),
        'VTA-' + CAST(@idVenta AS VARCHAR),
        @idEmpleado
    FROM CombosArmadosDetalle cd
    LEFT JOIN StockActual sa
        ON sa.IdArticulo  = cd.IdArticulo
       AND sa.IdSucursal  = @idSucursal
    WHERE cd.IdCombo = @idCombo;

    UPDATE sa
    SET sa.ExistenciaPiezas    = sa.ExistenciaPiezas - (cd.CantidadPorCombo * @cantidadCombos),
        sa.UltimaActualizacion = SYSDATETIME()
    FROM StockActual sa
    JOIN CombosArmadosDetalle cd
        ON cd.IdArticulo   = sa.IdArticulo
       AND sa.IdSucursal   = @idSucursal
    WHERE cd.IdCombo = @idCombo;
END;
GO

-- ============================================================
-- 22. STORED PROCEDURES CLAVE
-- ============================================================

-- SP1: Procesar una recepción (actualiza stock y kardex)
CREATE PROCEDURE sp_procesar_recepcion
    @IdRecepcion    INT,
    @IdEmpleado     INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @idArticulo      INT;
    DECLARE @idSucursal      INT;
    DECLARE @idPresentacion  INT;
    DECLARE @piezas          INT;
    DECLARE @costoUnitario   DECIMAL(12,4);
    DECLARE @esKit           BIT;
    DECLARE @folio           VARCHAR(30);
    DECLARE @saldoActual     DECIMAL(12,3);
    DECLARE @nuevoCostoProm  DECIMAL(12,4);

    SELECT @idSucursal = IdSucursal FROM OrdenesRecepcion WHERE IdRecepcion = @IdRecepcion;
    SET @folio = 'REC-' + CAST(@IdRecepcion AS VARCHAR);

    DECLARE cur CURSOR FOR
        SELECT rp.IdArticulo, d.IdPresentacion, d.PiezasCalculadas,
               d.CostoUnitarioFactura, d.EsKit
        FROM OrdenesRecepcionDetalle d
        JOIN RelacionPresentaciones rp ON rp.IdPresentacion = d.IdPresentacion
        WHERE d.IdRecepcion = @IdRecepcion;

    OPEN cur;
    FETCH NEXT FROM cur INTO @idArticulo, @idPresentacion, @piezas, @costoUnitario, @esKit;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF @esKit = 0
        BEGIN
            SELECT @saldoActual = ISNULL(ExistenciaPiezas, 0),
                   @nuevoCostoProm = CASE
                       WHEN ISNULL(ExistenciaPiezas, 0) + @piezas > 0
                       THEN (ISNULL(ExistenciaPiezas, 0) * ISNULL(CostoPromedioUnitario, 0) + @piezas * @costoUnitario)
                            / (ISNULL(ExistenciaPiezas, 0) + @piezas)
                       ELSE @costoUnitario
                   END
            FROM StockActual
            WHERE IdArticulo = @idArticulo AND IdSucursal = @idSucursal;

            IF @saldoActual IS NULL
            BEGIN
                INSERT INTO StockActual (IdArticulo, IdSucursal, ExistenciaPiezas, CostoPromedioUnitario)
                VALUES (@idArticulo, @idSucursal, @piezas, @costoUnitario);
                SET @saldoActual = 0;
                SET @nuevoCostoProm = @costoUnitario;
            END
            ELSE
            BEGIN
                UPDATE StockActual
                SET ExistenciaPiezas       = ExistenciaPiezas + @piezas,
                    CostoPromedioUnitario  = @nuevoCostoProm,
                    UltimaActualizacion    = SYSDATETIME()
                WHERE IdArticulo = @idArticulo AND IdSucursal = @idSucursal;
            END

            INSERT INTO KardexInventario
                (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
                 SaldoPiezasResultante, FolioReferencia,
                 IdPresentacionEscaneada, CostoUnitarioMovimiento, IdEmpleado)
            VALUES (
                @idArticulo, @idSucursal,
                (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Recepcion'),
                @piezas,
                @saldoActual + @piezas,
                @folio,
                @idPresentacion,
                @costoUnitario,
                @IdEmpleado
            );
        END
        ELSE
        BEGIN
            -- Kit: distribuir costo entre hijos según PctCosto
            DECLARE @costoTotal DECIMAL(12,4) = @costoUnitario * @piezas;

            DECLARE curKit CURSOR FOR
                SELECT kc.IdArticuloHijo, kc.CantidadAportada, kc.PctCosto
                FROM KitsComponentes kc
                WHERE kc.IdPresentacionPadre = @idPresentacion
                  AND kc.AplicaEn IN ('Recepcion','Ambos');

            DECLARE @hijoArt INT, @hijoCant INT, @hijoPct DECIMAL(5,4);
            DECLARE @piezasHijo INT;
            DECLARE @costoHijo DECIMAL(12,4);
            DECLARE @saldoHijo DECIMAL(12,3);

            OPEN curKit;
            FETCH NEXT FROM curKit INTO @hijoArt, @hijoCant, @hijoPct;

            WHILE @@FETCH_STATUS = 0
            BEGIN
                SELECT @piezasHijo = @hijoCant * (@piezas / (SELECT FactorConversionPz FROM RelacionPresentaciones WHERE IdPresentacion = @idPresentacion));
                SET @costoHijo  = CASE WHEN @piezasHijo > 0 THEN (@costoTotal * @hijoPct) / @piezasHijo ELSE 0 END;

                SELECT @saldoHijo = ISNULL(ExistenciaPiezas, 0)
                FROM StockActual WHERE IdArticulo = @hijoArt AND IdSucursal = @idSucursal;

                IF @saldoHijo IS NULL
                BEGIN
                    INSERT INTO StockActual (IdArticulo, IdSucursal, ExistenciaPiezas, CostoPromedioUnitario)
                    VALUES (@hijoArt, @idSucursal, @piezasHijo, @costoHijo);
                    SET @saldoHijo = 0;
                END
                ELSE
                BEGIN
                    UPDATE StockActual
                    SET ExistenciaPiezas       = ExistenciaPiezas + @piezasHijo,
                        CostoPromedioUnitario  = CASE WHEN (ExistenciaPiezas + @piezasHijo) > 0
                                                        THEN (ExistenciaPiezas * CostoPromedioUnitario + @piezasHijo * @costoHijo)
                                                             / (ExistenciaPiezas + @piezasHijo)
                                                        ELSE @costoHijo END,
                        UltimaActualizacion    = SYSDATETIME()
                    WHERE IdArticulo = @hijoArt AND IdSucursal = @idSucursal;
                END

                INSERT INTO KardexInventario
                    (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
                     SaldoPiezasResultante, FolioReferencia,
                     IdPresentacionEscaneada, CostoUnitarioMovimiento, IdEmpleado)
                VALUES (
                    @hijoArt, @idSucursal,
                    (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Recepcion'),
                    @piezasHijo,
                    ISNULL(@saldoHijo, 0) + @piezasHijo,
                    @folio,
                    @idPresentacion,
                    @costoHijo,
                    @IdEmpleado
                );

                FETCH NEXT FROM curKit INTO @hijoArt, @hijoCant, @hijoPct;
            END
            CLOSE curKit; DEALLOCATE curKit;
        END

        FETCH NEXT FROM cur INTO @idArticulo, @idPresentacion, @piezas, @costoUnitario, @esKit;
    END

    CLOSE cur; DEALLOCATE cur;

    UPDATE OrdenesRecepcion
    SET IdEstatusRecepcion = (SELECT IdEstatusRecepcion FROM EstatusRecepcion WHERE Nombre = 'Recibida')
    WHERE IdRecepcion = @IdRecepcion;

    COMMIT TRANSACTION;
END;
GO

-- SP2: Armar combo (descarga inventario y registra)
CREATE PROCEDURE sp_armar_combo
    @IdCombo        INT,
    @IdEmpleado     INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @idSucursal    INT;
    DECLARE @cantArmada    INT;
    DECLARE @folio         VARCHAR(30);
    DECLARE @costoTotal    DECIMAL(12,4) = 0;

    SELECT @idSucursal = IdSucursal, @cantArmada = CantidadArmada
    FROM CombosArmados WHERE IdCombo = @IdCombo;

    SET @folio = 'ARM-' + CAST(@IdCombo AS VARCHAR) + '-' + CAST(CAST(SYSDATETIME() AS DATE) AS VARCHAR);

    -- Validar stock suficiente
    IF EXISTS (
        SELECT 1 FROM CombosArmadosDetalle cd
        LEFT JOIN StockActual sa ON sa.IdArticulo = cd.IdArticulo AND sa.IdSucursal = @idSucursal
        WHERE cd.IdCombo = @IdCombo
          AND ISNULL(sa.ExistenciaPiezas, 0) < (cd.CantidadPorCombo * @cantArmada)
    )
    BEGIN
        RAISERROR('STOCK_INSUFICIENTE: No hay existencia para armar el combo.', 16, 1);
        ROLLBACK; RETURN;
    END

    DECLARE cur CURSOR FOR
        SELECT cd.IdArticulo, cd.CantidadPorCombo, cd.CostoUnitarioAlArmar
        FROM CombosArmadosDetalle cd WHERE cd.IdCombo = @IdCombo;

    DECLARE @art INT, @cantCombo INT, @costoArt DECIMAL(12,4);
    DECLARE @piezasTotal INT;
    DECLARE @saldo DECIMAL(12,3);

    OPEN cur;
    FETCH NEXT FROM cur INTO @art, @cantCombo, @costoArt;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @piezasTotal = @cantCombo * @cantArmada;

        SELECT @saldo = ExistenciaPiezas FROM StockActual WHERE IdArticulo = @art AND IdSucursal = @idSucursal;

        UPDATE StockActual
        SET ExistenciaPiezas = ExistenciaPiezas - @piezasTotal,
            UltimaActualizacion = SYSDATETIME()
        WHERE IdArticulo = @art AND IdSucursal = @idSucursal;

        INSERT INTO KardexInventario
            (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
             SaldoPiezasResultante, FolioReferencia, CostoUnitarioMovimiento, IdEmpleado)
        VALUES (
            @art, @idSucursal,
            (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Armado_Combo'),
            @piezasTotal,
            @saldo - @piezasTotal,
            @folio,
            @costoArt,
            @IdEmpleado
        );

        SET @costoTotal += @costoArt * @piezasTotal;
        FETCH NEXT FROM cur INTO @art, @cantCombo, @costoArt;
    END
    CLOSE cur; DEALLOCATE cur;

    UPDATE CombosArmados
    SET CostoCalculado = @costoTotal / @cantArmada,
        IdEstatusCombo = (SELECT IdEstatusCombo FROM EstatusCombo WHERE Nombre = 'Activo')
    WHERE IdCombo = @IdCombo;

    INSERT INTO Transformaciones (IdTipoTransformacion, IdReferencia, IdSucursal, FolioAjuste, IdEmpleado)
    VALUES (
        (SELECT IdTipoTransformacion FROM TipoTransformacion WHERE Nombre = 'Armado_Combo'),
        @IdCombo, @idSucursal, @folio, @IdEmpleado
    );

    COMMIT TRANSACTION;
END;
GO

-- SP3: Desarmar combo (devuelve piezas al inventario)
CREATE PROCEDURE sp_desarmar_combo
    @IdCombo        INT,
    @Motivo         NVARCHAR(200),
    @IdEmpleado     INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @idSucursal    INT;
    DECLARE @cantNoVendida INT;
    DECLARE @folio         VARCHAR(30);

    SELECT @idSucursal    = IdSucursal,
           @cantNoVendida = CantidadArmada - CantidadVendida
    FROM CombosArmados WHERE IdCombo = @IdCombo;

    IF @cantNoVendida <= 0
    BEGIN
        RAISERROR('El combo ya fue vendido completamente.', 16, 1);
        ROLLBACK; RETURN;
    END

    SET @folio = 'DESAR-' + CAST(@IdCombo AS VARCHAR) + '-' + CAST(CAST(SYSDATETIME() AS DATE) AS VARCHAR);

    DECLARE cur CURSOR FOR
        SELECT cd.IdArticulo, cd.CantidadPorCombo, cd.CostoUnitarioAlArmar
        FROM CombosArmadosDetalle cd WHERE cd.IdCombo = @IdCombo;

    DECLARE @art INT, @cant INT, @costo DECIMAL(12,4);
    DECLARE @piezasRetorno INT;
    DECLARE @saldo DECIMAL(12,3);

    OPEN cur;
    FETCH NEXT FROM cur INTO @art, @cant, @costo;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @piezasRetorno = @cant * @cantNoVendida;

        SELECT @saldo = ISNULL(ExistenciaPiezas, 0) FROM StockActual
        WHERE IdArticulo = @art AND IdSucursal = @idSucursal;

        IF @saldo IS NULL
        BEGIN
            INSERT INTO StockActual (IdArticulo, IdSucursal, ExistenciaPiezas, CostoPromedioUnitario)
            VALUES (@art, @idSucursal, @piezasRetorno, @costo);
            SET @saldo = 0;
        END
        ELSE
        BEGIN
            UPDATE StockActual
            SET ExistenciaPiezas = ExistenciaPiezas + @piezasRetorno,
                UltimaActualizacion = SYSDATETIME()
            WHERE IdArticulo = @art AND IdSucursal = @idSucursal;
        END

        INSERT INTO KardexInventario
            (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
             SaldoPiezasResultante, FolioReferencia, CostoUnitarioMovimiento, IdEmpleado)
        VALUES (
            @art, @idSucursal,
            (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Desarmado_Combo'),
            @piezasRetorno,
            @saldo + @piezasRetorno,
            @folio,
            @costo,
            @IdEmpleado
        );

        FETCH NEXT FROM cur INTO @art, @cant, @costo;
    END
    CLOSE cur; DEALLOCATE cur;

    UPDATE CombosArmados
    SET IdEstatusCombo    = (SELECT IdEstatusCombo FROM EstatusCombo WHERE Nombre = 'Desarmado'),
        IdEmpleadoDesarma = @IdEmpleado,
        FechaDesarmado    = SYSDATETIME(),
        MotivoDesarmado   = @Motivo
    WHERE IdCombo = @IdCombo;

    INSERT INTO Transformaciones (IdTipoTransformacion, IdReferencia, IdSucursal, FolioAjuste, IdEmpleado, Observaciones)
    VALUES (
        (SELECT IdTipoTransformacion FROM TipoTransformacion WHERE Nombre = 'Desarmado_Combo'),
        @IdCombo, @idSucursal, @folio, @IdEmpleado, @Motivo
    );

    COMMIT TRANSACTION;
END;
GO

-- SP4: Registrar venta simple (pieza o caja)
CREATE PROCEDURE sp_registrar_venta
    @IdVenta        BIGINT,
    @IdArticulo     INT,
    @IdPresentacion INT,
    @Cantidad       DECIMAL(12,3),
    @IdEmpleado     INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @idSucursal INT;
    DECLARE @factor     INT;
    DECLARE @piezas     DECIMAL(12,3);
    DECLARE @saldo      DECIMAL(12,3);
    DECLARE @costo      DECIMAL(12,4);

    SELECT @idSucursal = IdSucursal FROM Ventas WHERE IdVenta = @IdVenta;
    SELECT @factor = FactorConversionPz FROM RelacionPresentaciones WHERE IdPresentacion = @IdPresentacion;
    SELECT @costo = CostoPromedioUnitario, @saldo = ExistenciaPiezas
    FROM StockActual WHERE IdArticulo = @IdArticulo AND IdSucursal = @idSucursal;

    SET @piezas = @Cantidad * @factor;

    IF ISNULL(@saldo, 0) < @piezas
    BEGIN
        RAISERROR('STOCK_INSUFICIENTE: No hay suficiente inventario.', 16, 1);
        ROLLBACK; RETURN;
    END

    UPDATE StockActual
    SET ExistenciaPiezas = ExistenciaPiezas - @piezas,
        UltimaActualizacion = SYSDATETIME()
    WHERE IdArticulo = @IdArticulo AND IdSucursal = @idSucursal;

    INSERT INTO KardexInventario
        (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
         SaldoPiezasResultante, FolioReferencia,
         IdPresentacionEscaneada, CostoUnitarioMovimiento, IdEmpleado)
    VALUES (
        @IdArticulo, @idSucursal,
        (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Venta'),
        @piezas,
        @saldo - @piezas,
        'VTA-' + CAST(@IdVenta AS VARCHAR),
        @IdPresentacion,
        @costo,
        @IdEmpleado
    );

    COMMIT TRANSACTION;
END;
GO

-- SP5: Procesar traspaso (despacho/recepción)
CREATE PROCEDURE sp_procesar_traspaso
    @IdTraspaso     INT,
    @Fase           VARCHAR(10),    -- 'DESPACHO' o 'RECEPCION'
    @IdEmpleado     INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;

    DECLARE @idOrigen   INT;
    DECLARE @idDestino  INT;
    DECLARE @folio      VARCHAR(30);

    SELECT @idOrigen = IdSucursalOrigen,
           @idDestino = IdSucursalDestino,
           @folio = FolioTraspaso
    FROM Traspasos WHERE IdTraspaso = @IdTraspaso;

    DECLARE cur CURSOR FOR
        SELECT rp.IdArticulo, d.IdArticulo, d.PiezasCalculadas, d.PiezasRecibidas, d.IdPresentacion
        FROM TraspasosDetalle d
        JOIN RelacionPresentaciones rp ON rp.IdPresentacion = d.IdPresentacion
        WHERE d.IdTraspaso = @IdTraspaso;

    DECLARE @artRp INT, @art INT, @piezasCalc INT, @piezasRec INT, @pres INT;
    DECLARE @saldo DECIMAL(12,3);
    DECLARE @costo DECIMAL(12,4);

    OPEN cur;
    FETCH NEXT FROM cur INTO @artRp, @art, @piezasCalc, @piezasRec, @pres;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        IF @Fase = 'DESPACHO'
        BEGIN
            SELECT @saldo = ExistenciaPiezas, @costo = CostoPromedioUnitario
            FROM StockActual WHERE IdArticulo = @art AND IdSucursal = @idOrigen;

            UPDATE StockActual
            SET ExistenciaPiezas = ExistenciaPiezas - @piezasCalc,
                UltimaActualizacion = SYSDATETIME()
            WHERE IdArticulo = @art AND IdSucursal = @idOrigen;

            INSERT INTO KardexInventario
                (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
                 SaldoPiezasResultante, FolioReferencia,
                 IdPresentacionEscaneada, CostoUnitarioMovimiento, IdEmpleado)
            VALUES (
                @art, @idOrigen,
                (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Traspaso_Salida'),
                @piezasCalc, @saldo - @piezasCalc,
                @folio, @pres, @costo, @IdEmpleado
            );
        END

        IF @Fase = 'RECEPCION'
        BEGIN
            DECLARE @piezasEntrada INT = ISNULL(@piezasRec, @piezasCalc);

            SELECT @saldo = ISNULL(ExistenciaPiezas, 0), @costo = ISNULL(CostoPromedioUnitario, 0)
            FROM StockActual WHERE IdArticulo = @art AND IdSucursal = @idDestino;

            IF @saldo IS NULL
                INSERT INTO StockActual (IdArticulo, IdSucursal, ExistenciaPiezas, CostoPromedioUnitario)
                VALUES (@art, @idDestino, @piezasEntrada, @costo);
            ELSE
                UPDATE StockActual
                SET ExistenciaPiezas = ExistenciaPiezas + @piezasEntrada,
                    UltimaActualizacion = SYSDATETIME()
                WHERE IdArticulo = @art AND IdSucursal = @idDestino;

            INSERT INTO KardexInventario
                (IdArticulo, IdSucursal, IdTipoMovimiento, CantidadPiezas,
                 SaldoPiezasResultante, FolioReferencia,
                 IdPresentacionEscaneada, CostoUnitarioMovimiento, IdEmpleado)
            VALUES (
                @art, @idDestino,
                (SELECT IdTipoMovimiento FROM TipoMovimiento WHERE Nombre = 'Traspaso_Entrada'),
                @piezasEntrada, ISNULL(@saldo, 0) + @piezasEntrada,
                @folio, @pres, @costo, @IdEmpleado
            );
        END

        FETCH NEXT FROM cur INTO @artRp, @art, @piezasCalc, @piezasRec, @pres;
    END
    CLOSE cur; DEALLOCATE cur;

    UPDATE Traspasos
    SET IdEstatusTraspaso = CASE @Fase WHEN 'DESPACHO' THEN (SELECT IdEstatusTraspaso FROM EstatusTraspaso WHERE Nombre = 'En_Transito')
                                        ELSE (SELECT IdEstatusTraspaso FROM EstatusTraspaso WHERE Nombre = 'Recibido') END,
        FechaDespacho      = CASE @Fase WHEN 'DESPACHO'  THEN SYSDATETIME() ELSE FechaDespacho END,
        FechaRecepcion     = CASE @Fase WHEN 'RECEPCION' THEN SYSDATETIME() ELSE FechaRecepcion END,
        IdEmpleadoDespacha = CASE @Fase WHEN 'DESPACHO'  THEN @IdEmpleado ELSE IdEmpleadoDespacha END,
        IdEmpleadoRecibe   = CASE @Fase WHEN 'RECEPCION' THEN @IdEmpleado ELSE IdEmpleadoRecibe END
    WHERE IdTraspaso = @IdTraspaso;

    COMMIT TRANSACTION;
END;
GO

-- ============================================================
-- 23. DATOS SEMILLA (imprescindibles)
-- ============================================================
-- Catálogos de estados y tipos
INSERT INTO EstatusOC (Nombre) VALUES ('Borrador'),('Enviada'),('Recibida_Parcial'),('Cerrada'),('Cancelada');
INSERT INTO EstatusRecepcion (Nombre) VALUES ('Borrador'),('Recibida'),('Con_Diferencias'),('Cancelada');
INSERT INTO EstatusTraspaso (Nombre) VALUES ('Pendiente'),('En_Transito'),('Recibido'),('Cancelado');
INSERT INTO EstatusVenta (Nombre) VALUES ('Completada'),('Cancelada'),('Devuelta');
INSERT INTO CanalVenta (Nombre) VALUES ('POS'),('Mayoreo'),('Web');
INSERT INTO TipoDevolucion (Nombre) VALUES ('Cliente'),('Proveedor');
INSERT INTO TipoAjuste (Nombre) VALUES ('Positivo'),('Negativo'),('Merma');
INSERT INTO EstatusCombo (Nombre) VALUES ('Activo'),('Agotado'),('Desarmado'),('Vencido');
INSERT INTO TipoTransformacion (Nombre) VALUES ('Armado_Combo'),('Desarmado_Combo'),('Apertura_Kit_Recepcion'),('Apertura_Kit_CEDIS'),('Creacion_Etiqueta_RC');
INSERT INTO TipoMovimiento (Nombre) VALUES ('Recepcion'),('Venta'),('Ajuste_Positivo'),('Ajuste_Negativo'),('Traspaso_Salida'),('Traspaso_Entrada'),('Merma'),('Devolucion_Proveedor'),('Devolucion_Cliente'),('Transformacion_Kit'),('Armado_Combo'),('Desarmado_Combo');

-- Tipos de Sucursal
INSERT INTO TiposSucursal (Nombre) VALUES ('CEDIS'), ('Sucursal');

-- Sucursales
INSERT INTO Sucursales (Clave, Nombre, IdTipoSucursal) VALUES
('CEDIS',  'Centro de Distribución Principal', 1),
('SUC-01', 'Sucursal 1', 2),
('SUC-02', 'Sucursal 2', 2),
('SUC-03', 'Sucursal 3', 2),
('SUC-04', 'Sucursal 4', 2),
('SUC-05', 'Sucursal 5', 2);

-- Roles
INSERT INTO Roles (Nombre) VALUES ('Admin'), ('Mesa_Control'), ('Gerente_Compras'), ('Almacenista'), ('Cajero'), ('Gerente_Sucursal');

-- Empleados semilla
INSERT INTO Empleados (Nombre, Puesto, IdRol, IdSucursal) VALUES
('Admin Sistema',       'Administrador',   1, 1),   -- CEDIS
('Mesa Control 1',      'Capturista',      2, 1),
('Gerente Compras',     'Gerente',         3, 1),
('Almacenista CEDIS',   'Almacenista',     4, 1),
('Cajero SUC01',        'Cajero',          5, 2);   -- Sucursal 1

-- Impuestos
INSERT INTO Impuestos (Clave, Nombre, TipoCalculo, Tasa, IncluidoEnPrecio, FechaInicioVigencia) VALUES
('EXENTO', 'Exento',          'E', 0.0000, 0, '2020-01-01'),
('IVA_0',  'IVA 0%',          'P', 0.0000, 0, '2020-01-01'),
('IVA_16', 'IVA 16%',         'P', 0.1600, 0, '2020-01-01'),
('IEPS_8', 'IEPS Bebidas 8%', 'P', 0.0800, 0, '2020-01-01');

-- Proveedores
INSERT INTO Proveedores (Codigo, Nombre, RFC) VALUES
('PROV01', 'Distribuidora del Norte SA',  'DNO900101AAA'),
('PROV02', 'Comercializadora Central SA', 'CCS850601BBB');

-- Permisos de uso
INSERT INTO PermisosUso (Nombre) VALUES ('POS'), ('Recepcion CEDIS'), ('Venta Mayoreo');