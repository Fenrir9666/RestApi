-- =============================================================================
-- MIGRACIÓN CONSOLIDADA E IDEMPOTENTE (SQL Server / MonsterASP)
-- Ejecutar directamente sobre la base de datos conectada (p. ej. db87018 o RestauranteITQ).
-- Corrige brechas de esquema, agrega Platos.ImagenUrl y protege historial de pedidos.
-- =============================================================================

SET NOCOUNT ON;
GO

-- =============================================================================
-- 1. TABLA Categorias: Longitud fija + UNIQUE(Nombre)
-- =============================================================================
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Categorias')
      AND name = N'Nombre'
      AND max_length = -1 -- nvarchar(max)
)
BEGIN
    ALTER TABLE dbo.Categorias ALTER COLUMN Nombre NVARCHAR(100) NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Categorias')
      AND type = N'UQ'
      AND name = N'UQ_Categorias_Nombre'
)
AND NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Categorias')
      AND i.is_unique = 1
      AND c.name = N'Nombre'
)
BEGIN
    ALTER TABLE dbo.Categorias ADD CONSTRAINT UQ_Categorias_Nombre UNIQUE (Nombre);
END
GO

-- =============================================================================
-- 2. TABLA Mesas: UNIQUE(Numero) + CHECK(Capacidad)
-- =============================================================================
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Mesas')
      AND i.is_unique = 1
      AND c.name = N'Numero'
)
BEGIN
    ALTER TABLE dbo.Mesas ADD CONSTRAINT UQ_Mesas_Numero UNIQUE (Numero);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Mesas')
      AND name = N'CK_Mesas_Capacidad'
)
BEGIN
    ALTER TABLE dbo.Mesas ADD CONSTRAINT CK_Mesas_Capacidad CHECK (Capacidad BETWEEN 1 AND 20);
END
GO

-- =============================================================================
-- 3. TABLA Platos: ImagenUrl, Stock, DEFAULT(1) en Disponible, FK a Categorias y CHECKs
-- =============================================================================
IF COL_LENGTH(N'dbo.Platos', N'ImagenUrl') IS NULL
BEGIN
    ALTER TABLE dbo.Platos ADD ImagenUrl NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH(N'dbo.Platos', N'Stock') IS NULL
BEGIN
    ALTER TABLE dbo.Platos
    ADD Stock INT NOT NULL
        CONSTRAINT DF_Platos_Stock DEFAULT (50);
END
ELSE IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Platos')
      AND c.name = N'Stock'
)
BEGIN
    UPDATE dbo.Platos SET Stock = 50 WHERE Stock IS NULL;
    ALTER TABLE dbo.Platos ADD CONSTRAINT DF_Platos_Stock DEFAULT (50) FOR Stock;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Platos')
      AND name = N'CK_Platos_Stock'
)
BEGIN
    ALTER TABLE dbo.Platos ADD CONSTRAINT CK_Platos_Stock CHECK (Stock >= 0);
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Platos')
      AND c.name = N'Disponible'
)
BEGIN
    UPDATE dbo.Platos SET Disponible = 1 WHERE Disponible IS NULL;
    ALTER TABLE dbo.Platos ADD CONSTRAINT DF_Platos_Disponible DEFAULT (1) FOR Disponible;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
    INNER JOIN sys.columns c ON fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'dbo.Platos')
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.Categorias')
      AND c.name = N'CategoriaId'
)
BEGIN
    ALTER TABLE dbo.Platos
    ADD CONSTRAINT FK_Platos_Categorias_CategoriaId
    FOREIGN KEY (CategoriaId) REFERENCES dbo.Categorias (Id) ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Platos')
      AND name = N'IX_Platos_CategoriaId'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Platos_CategoriaId ON dbo.Platos (CategoriaId);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Platos')
      AND name = N'CK_Platos_Precio'
)
BEGIN
    ALTER TABLE dbo.Platos ADD CONSTRAINT CK_Platos_Precio CHECK (Precio > 0);
END
GO

-- =============================================================================
-- 4. TABLA Usuarios: Telefono, Direccion, DEFAULT(1) en Activo, UNIQUE(Correo) y CK_Usuarios_Rol
-- =============================================================================
IF COL_LENGTH(N'dbo.Usuarios', N'Telefono') IS NULL
BEGIN
    ALTER TABLE dbo.Usuarios ADD Telefono NVARCHAR(25) NULL;
END
GO

IF COL_LENGTH(N'dbo.Usuarios', N'Direccion') IS NULL
BEGIN
    ALTER TABLE dbo.Usuarios ADD Direccion NVARCHAR(250) NULL;
END
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Usuarios')
      AND name = N'Correo'
      AND max_length = -1 -- nvarchar(max)
)
BEGIN
    ALTER TABLE dbo.Usuarios ALTER COLUMN Correo NVARCHAR(150) NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Usuarios')
      AND c.name = N'Activo'
)
BEGIN
    UPDATE dbo.Usuarios SET Activo = 1 WHERE Activo IS NULL;
    ALTER TABLE dbo.Usuarios ADD CONSTRAINT DF_Usuarios_Activo DEFAULT (1) FOR Activo;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Usuarios')
      AND i.is_unique = 1
      AND c.name = N'Correo'
)
BEGIN
    ALTER TABLE dbo.Usuarios ADD CONSTRAINT UQ_Usuarios_Correo UNIQUE (Correo);
END
GO

DECLARE @ConstraintRol SYSNAME;
SELECT TOP 1 @ConstraintRol = cc.name
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.Usuarios')
  AND cc.definition LIKE N'%Rol%'
  AND cc.name <> N'CK_Usuarios_Rol';

IF @ConstraintRol IS NOT NULL
BEGIN
    DECLARE @DropRolSql NVARCHAR(MAX) = N'ALTER TABLE dbo.Usuarios DROP CONSTRAINT ' + QUOTENAME(@ConstraintRol) + N';';
    EXEC sp_executesql @DropRolSql;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_Usuarios_Rol'
      AND parent_object_id = OBJECT_ID(N'dbo.Usuarios')
)
BEGIN
    ALTER TABLE dbo.Usuarios
    ADD CONSTRAINT CK_Usuarios_Rol
    CHECK (Rol IN (N'Administrador', N'Mesero', N'Cocina', N'Cliente'));
END
GO

-- =============================================================================
-- 5. TABLA Pedidos: MesaId nullable, campos de entrega, defaults, checks e índice
-- =============================================================================
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Pedidos')
      AND name = N'MesaId'
      AND is_nullable = 0
)
BEGIN
    ALTER TABLE dbo.Pedidos ALTER COLUMN MesaId INT NULL;
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'TipoPedido') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos
    ADD TipoPedido NVARCHAR(20) NOT NULL
        CONSTRAINT DF_Pedidos_TipoPedido DEFAULT (N'Local');
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'TelefonoContacto') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos ADD TelefonoContacto NVARCHAR(25) NULL;
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'DireccionEntrega') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos ADD DireccionEntrega NVARCHAR(250) NULL;
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'Notas') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos ADD Notas NVARCHAR(300) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_Pedidos_TipoPedido'
      AND parent_object_id = OBJECT_ID(N'dbo.Pedidos')
)
BEGIN
    ALTER TABLE dbo.Pedidos
    ADD CONSTRAINT CK_Pedidos_TipoPedido
    CHECK (TipoPedido IN (N'Local', N'Domicilio', N'ParaLlevar'));
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_Pedidos_Estado'
      AND parent_object_id = OBJECT_ID(N'dbo.Pedidos')
)
BEGIN
    ALTER TABLE dbo.Pedidos
    ADD CONSTRAINT CK_Pedidos_Estado
    CHECK (Estado IN (N'Pendiente', N'Confirmado', N'EnPreparacion', N'Listo', N'Entregado', N'Pagado', N'Cancelado'));
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Pedidos_UsuarioId_Fecha'
      AND object_id = OBJECT_ID(N'dbo.Pedidos')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Pedidos_UsuarioId_Fecha
    ON dbo.Pedidos (UsuarioId, Fecha DESC);
END
GO

-- =============================================================================
-- 6. TABLA DetallesPedido: Evitar ON DELETE CASCADE desde Platos y validar Cantidad/Precio
-- =============================================================================
DECLARE @FkPlatoCascade SYSNAME;
SELECT TOP 1 @FkPlatoCascade = fk.name
FROM sys.foreign_keys fk
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.DetallesPedido')
  AND fk.referenced_object_id = OBJECT_ID(N'dbo.Platos')
  AND fk.delete_referential_action = 1; -- CASCADE

IF @FkPlatoCascade IS NOT NULL
BEGIN
    DECLARE @DropFkSql NVARCHAR(MAX) = N'ALTER TABLE dbo.DetallesPedido DROP CONSTRAINT ' + QUOTENAME(@FkPlatoCascade) + N';';
    EXEC sp_executesql @DropFkSql;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    WHERE fk.parent_object_id = OBJECT_ID(N'dbo.DetallesPedido')
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.Platos')
)
BEGIN
    ALTER TABLE dbo.DetallesPedido
    ADD CONSTRAINT FK_DetallesPedido_Platos_PlatoId
    FOREIGN KEY (PlatoId) REFERENCES dbo.Platos (Id) ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.DetallesPedido')
      AND name = N'CK_DetallesPedido_Cantidad'
)
BEGIN
    ALTER TABLE dbo.DetallesPedido ADD CONSTRAINT CK_DetallesPedido_Cantidad CHECK (Cantidad > 0);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.DetallesPedido')
      AND name = N'CK_DetallesPedido_PrecioUnitario'
)
BEGIN
    ALTER TABLE dbo.DetallesPedido ADD CONSTRAINT CK_DetallesPedido_PrecioUnitario CHECK (PrecioUnitario >= 0);
END
GO

-- =============================================================================
-- 7. Mesas QR y origen QR de pedidos (solo agrega columnas/índice; conserva datos)
-- =============================================================================
IF COL_LENGTH(N'dbo.Mesas', N'Activa') IS NULL
BEGIN
    ALTER TABLE dbo.Mesas
    ADD Activa BIT NOT NULL
        CONSTRAINT DF_Mesas_Activa DEFAULT (1);
END
GO

IF COL_LENGTH(N'dbo.Mesas', N'TokenQr') IS NULL
BEGIN
    ALTER TABLE dbo.Mesas ADD TokenQr NVARCHAR(64) NULL;
END
GO

UPDATE dbo.Mesas
SET TokenQr = LOWER(REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''))
WHERE TokenQr IS NULL OR TokenQr = N'';
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Mesas')
      AND name = N'TokenQr'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.Mesas ALTER COLUMN TokenQr NVARCHAR(64) NOT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Mesas')
      AND name = N'IX_Mesas_TokenQr'
)
BEGIN
    CREATE UNIQUE INDEX IX_Mesas_TokenQr ON dbo.Mesas (TokenQr);
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON dc.parent_object_id = c.object_id
       AND dc.parent_column_id = c.column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Mesas')
      AND c.name = N'TokenQr'
)
BEGIN
    ALTER TABLE dbo.Mesas
    ADD CONSTRAINT DF_Mesas_TokenQr
        DEFAULT (LOWER(REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''))) FOR TokenQr;
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'EsPedidoQr') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos
    ADD EsPedidoQr BIT NOT NULL
        CONSTRAINT DF_Pedidos_EsPedidoQr DEFAULT (0);
END
GO
