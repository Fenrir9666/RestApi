-- =============================================================================
-- SCRIPT SEMILLA (SEED) IDEMPOTENTE - RESTAURANTE ITQ
-- Ejecutar después de RestauranteITQ.sql o SQL_Migracion_Consolidada.sql
-- directamente en la base de datos destino (MonsterASP o SQL Server local).
-- =============================================================================

SET NOCOUNT ON;
GO

-- =============================================================================
-- 1. CATEGORÍAS INICIALES
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Sopas')
    INSERT INTO dbo.Categorias (Nombre) VALUES (N'Sopas');

IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Platos fuertes')
    INSERT INTO dbo.Categorias (Nombre) VALUES (N'Platos fuertes');

IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Bebidas')
    INSERT INTO dbo.Categorias (Nombre) VALUES (N'Bebidas');

IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE Nombre = N'Postres')
    INSERT INTO dbo.Categorias (Nombre) VALUES (N'Postres');
GO

-- =============================================================================
-- 2. PLATOS INICIALES CON IMAGEN
-- =============================================================================
DECLARE @CatSopas INT = (SELECT TOP 1 Id FROM dbo.Categorias WHERE Nombre = N'Sopas');
DECLARE @CatFuertes INT = (SELECT TOP 1 Id FROM dbo.Categorias WHERE Nombre = N'Platos fuertes');
DECLARE @CatBebidas INT = (SELECT TOP 1 Id FROM dbo.Categorias WHERE Nombre = N'Bebidas');
DECLARE @CatPostres INT = (SELECT TOP 1 Id FROM dbo.Categorias WHERE Nombre = N'Postres');

IF @CatSopas IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Platos WHERE Nombre = N'Encebollado')
BEGIN
    INSERT INTO dbo.Platos (Nombre, Descripcion, Precio, CategoriaId, ImagenUrl, Stock, Disponible)
    VALUES (N'Encebollado', N'Sopa tradicional de albacora con yuca y cebolla curtida', 6.50, @CatSopas, N'https://placehold.co/600x400?text=Encebollado', 25, 1);
END

IF @CatFuertes IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Platos WHERE Nombre = N'Seco de pollo')
BEGIN
    INSERT INTO dbo.Platos (Nombre, Descripcion, Precio, CategoriaId, ImagenUrl, Stock, Disponible)
    VALUES (N'Seco de pollo', N'Con arroz amarillo, maduro frito y aguacate', 7.00, @CatFuertes, N'https://placehold.co/600x400?text=Seco+de+Pollo', 20, 1);
END

IF @CatBebidas IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Platos WHERE Nombre = N'Limonada')
BEGIN
    INSERT INTO dbo.Platos (Nombre, Descripcion, Precio, CategoriaId, ImagenUrl, Stock, Disponible)
    VALUES (N'Limonada', N'Limonada natural recién exprimida', 1.50, @CatBebidas, N'https://placehold.co/600x400?text=Limonada', 40, 1);
END

IF @CatPostres IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Platos WHERE Nombre = N'Tres leches')
BEGIN
    INSERT INTO dbo.Platos (Nombre, Descripcion, Precio, CategoriaId, ImagenUrl, Stock, Disponible)
    VALUES (N'Tres leches', N'Bizcocho húmedo con crema de tres leches y canela', 3.50, @CatPostres, N'https://placehold.co/600x400?text=Tres+Leches', 15, 1);
END
GO

-- =============================================================================
-- 3. MESAS INICIALES
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Mesas WHERE Numero = 1)
    INSERT INTO dbo.Mesas (Numero, Capacidad) VALUES (1, 4);

IF NOT EXISTS (SELECT 1 FROM dbo.Mesas WHERE Numero = 2)
    INSERT INTO dbo.Mesas (Numero, Capacidad) VALUES (2, 2);

IF NOT EXISTS (SELECT 1 FROM dbo.Mesas WHERE Numero = 3)
    INSERT INTO dbo.Mesas (Numero, Capacidad) VALUES (3, 6);
GO

-- =============================================================================
-- 4. USUARIO ADMINISTRADOR INICIAL (SIN CREDENCIALES REALES EN CÓDIGO)
-- Instrucciones:
--   1. Genera un hash BCrypt para tu contraseña inicial (por ejemplo con
--      BCrypt.Net.BCrypt.HashPassword("TuClaveSegura!")).
--   2. Reemplaza el valor de @AdminPasswordHash antes de ejecutar este bloque.
-- =============================================================================
DECLARE @AdminNombre NVARCHAR(100) = N'Administrador Inicial';
DECLARE @AdminCorreo NVARCHAR(150) = N'admin@restaurante.local';
DECLARE @AdminPasswordHash NVARCHAR(200) = N'__REEMPLAZAR_CON_HASH_BCRYPT__';

IF @AdminPasswordHash LIKE N'$2[aby]$%'
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE LOWER(Correo) = LOWER(@AdminCorreo))
    BEGIN
        INSERT INTO dbo.Usuarios (Nombre, Correo, PasswordHash, Rol, Activo)
        VALUES (@AdminNombre, LOWER(@AdminCorreo), @AdminPasswordHash, N'Administrador', 1);
    END
END
ELSE
BEGIN
    PRINT N'AVISO SEED: @AdminPasswordHash no configurado. Reemplázalo con un hash BCrypt ($2a$/$2b$/$2y$) para crear el administrador inicial.';
END
GO
