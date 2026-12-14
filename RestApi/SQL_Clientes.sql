USE RestauranteITQ;
GO

-- =============================================================================
-- 1. ACTUALIZACIÓN DE TABLA Usuarios (Rol 'Cliente' + Telefono + Direccion)
-- =============================================================================

IF COL_LENGTH(N'dbo.Usuarios', N'Telefono') IS NULL
BEGIN
    ALTER TABLE dbo.Usuarios ADD Telefono NVARCHAR(25) NULL;
END
ELSE
BEGIN
    ALTER TABLE dbo.Usuarios ALTER COLUMN Telefono NVARCHAR(25) NULL;
END
GO

IF COL_LENGTH(N'dbo.Usuarios', N'Direccion') IS NULL
BEGIN
    ALTER TABLE dbo.Usuarios ADD Direccion NVARCHAR(250) NULL;
END
GO

-- Reemplazar el CHECK constraint de Rol para incluir 'Cliente' de forma idempotente
DECLARE @ConstraintRol SYSNAME;
SELECT TOP 1 @ConstraintRol = cc.name
FROM sys.check_constraints cc
WHERE cc.parent_object_id = OBJECT_ID(N'dbo.Usuarios')
  AND cc.definition LIKE N'%Rol%'
  AND cc.name <> N'CK_Usuarios_Rol';

IF @ConstraintRol IS NOT NULL
BEGIN
    DECLARE @DropSql NVARCHAR(MAX) = N'ALTER TABLE dbo.Usuarios DROP CONSTRAINT ' + QUOTENAME(@ConstraintRol) + N';';
    EXEC sp_executesql @DropSql;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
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
-- 2. ACTUALIZACIÓN DE TABLA Pedidos (MesaId nullable, TipoPedido, contacto e índice)
-- =============================================================================

-- Permitir MesaId NULL manteniendo su FK hacia Mesas(Id)
IF EXISTS (
    SELECT 1
    FROM sys.columns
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
        CONSTRAINT DF_Pedidos_TipoPedido DEFAULT N'Local';
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Pedidos_TipoPedido'
      AND parent_object_id = OBJECT_ID(N'dbo.Pedidos')
)
BEGIN
    ALTER TABLE dbo.Pedidos
    ADD CONSTRAINT CK_Pedidos_TipoPedido
    CHECK (TipoPedido IN (N'Local', N'Domicilio', N'ParaLlevar'));
END
GO

IF COL_LENGTH(N'dbo.Pedidos', N'TelefonoContacto') IS NULL
BEGIN
    ALTER TABLE dbo.Pedidos ADD TelefonoContacto NVARCHAR(25) NULL;
END
ELSE
BEGIN
    ALTER TABLE dbo.Pedidos ALTER COLUMN TelefonoContacto NVARCHAR(25) NULL;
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
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Pedidos_UsuarioId_Fecha'
      AND object_id = OBJECT_ID(N'dbo.Pedidos')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Pedidos_UsuarioId_Fecha
    ON dbo.Pedidos (UsuarioId, Fecha DESC);
END
GO
