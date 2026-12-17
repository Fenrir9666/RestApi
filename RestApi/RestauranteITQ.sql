-- =============================================================================
-- ESQUEMA COMPLETO RESTAURANTE ITQ (SQL Server / MonsterASP)
-- Nota: Selecciona primero la base de datos destino (p. ej. USE RestauranteITQ;
--       o ejecuta directamente en la base asignada en MonsterASP).
-- =============================================================================

CREATE TABLE [Categorias] (
    [Id] int NOT NULL IDENTITY(1,1),
    [Nombre] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Categorias_Nombre] UNIQUE ([Nombre])
);
GO

CREATE TABLE [Mesas] (
    [Id] int NOT NULL IDENTITY(1,1),
    [Numero] int NOT NULL,
    [Capacidad] int NOT NULL,
    [Activa] bit NOT NULL CONSTRAINT [DF_Mesas_Activa] DEFAULT (1),
    [TokenQr] nvarchar(64) NOT NULL CONSTRAINT [DF_Mesas_TokenQr] DEFAULT (LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N''))),
    CONSTRAINT [PK_Mesas] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Mesas_Numero] UNIQUE ([Numero]),
    CONSTRAINT [CK_Mesas_Capacidad] CHECK ([Capacidad] BETWEEN 1 AND 20)
);
GO

CREATE UNIQUE INDEX [IX_Mesas_TokenQr] ON [Mesas] ([TokenQr]);
GO

CREATE TABLE [Platos] (
    [Id] int NOT NULL IDENTITY(1,1),
    [Nombre] nvarchar(100) NOT NULL,
    [Descripcion] nvarchar(300) NULL,
    [Precio] decimal(10,2) NOT NULL,
    [CategoriaId] int NOT NULL,
    [ImagenUrl] nvarchar(500) NULL,
    [Stock] int NOT NULL CONSTRAINT [DF_Platos_Stock] DEFAULT (50),
    [Disponible] bit NOT NULL CONSTRAINT [DF_Platos_Disponible] DEFAULT (1),
    CONSTRAINT [PK_Platos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Platos_Categorias_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [Categorias] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Platos_Precio] CHECK ([Precio] > 0),
    CONSTRAINT [CK_Platos_Stock] CHECK ([Stock] >= 0)
);
GO

CREATE TABLE [Usuarios] (
    [Id] int NOT NULL IDENTITY(1,1),
    [Nombre] nvarchar(100) NOT NULL,
    [Correo] nvarchar(150) NOT NULL,
    [PasswordHash] nvarchar(200) NOT NULL,
    [Rol] nvarchar(30) NOT NULL,
    [Activo] bit NOT NULL CONSTRAINT [DF_Usuarios_Activo] DEFAULT (1),
    [Telefono] nvarchar(25) NULL,
    [Direccion] nvarchar(250) NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Usuarios_Correo] UNIQUE ([Correo]),
    CONSTRAINT [CK_Usuarios_Rol] CHECK ([Rol] IN (N'Administrador', N'Mesero', N'Cocina', N'Cliente'))
);
GO

CREATE TABLE [Pedidos] (
    [Id] int NOT NULL IDENTITY(1,1),
    [MesaId] int NULL,
    [UsuarioId] int NULL,
    [Fecha] datetime2 NOT NULL CONSTRAINT [DF_Pedidos_Fecha] DEFAULT (SYSDATETIME()),
    [Estado] nvarchar(20) NOT NULL CONSTRAINT [DF_Pedidos_Estado] DEFAULT (N'Pendiente'),
    [TipoPedido] nvarchar(20) NOT NULL CONSTRAINT [DF_Pedidos_TipoPedido] DEFAULT (N'Local'),
    [EsPedidoQr] bit NOT NULL CONSTRAINT [DF_Pedidos_EsPedidoQr] DEFAULT (0),
    [TelefonoContacto] nvarchar(25) NULL,
    [DireccionEntrega] nvarchar(250) NULL,
    [Notas] nvarchar(300) NULL,
    CONSTRAINT [PK_Pedidos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Pedidos_Mesas_MesaId] FOREIGN KEY ([MesaId]) REFERENCES [Mesas] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Pedidos_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Pedidos_TipoPedido] CHECK ([TipoPedido] IN (N'Local', N'Domicilio', N'ParaLlevar')),
    CONSTRAINT [CK_Pedidos_Estado] CHECK ([Estado] IN (N'Pendiente', N'Confirmado', N'EnPreparacion', N'Listo', N'Entregado', N'Pagado', N'Cancelado'))
);
GO

CREATE TABLE [DetallesPedido] (
    [Id] int NOT NULL IDENTITY(1,1),
    [PedidoId] int NOT NULL,
    [PlatoId] int NOT NULL,
    [Cantidad] int NOT NULL,
    [PrecioUnitario] decimal(10,2) NOT NULL,
    CONSTRAINT [PK_DetallesPedido] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DetallesPedido_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_DetallesPedido_Platos_PlatoId] FOREIGN KEY ([PlatoId]) REFERENCES [Platos] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [CK_DetallesPedido_Cantidad] CHECK ([Cantidad] > 0),
    CONSTRAINT [CK_DetallesPedido_PrecioUnitario] CHECK ([PrecioUnitario] >= 0)
);
GO

CREATE INDEX [IX_Platos_CategoriaId] ON [Platos] ([CategoriaId]);
GO

CREATE INDEX [IX_DetallesPedido_PedidoId] ON [DetallesPedido] ([PedidoId]);
GO

CREATE INDEX [IX_DetallesPedido_PlatoId] ON [DetallesPedido] ([PlatoId]);
GO

CREATE INDEX [IX_Pedidos_MesaId] ON [Pedidos] ([MesaId]);
GO

CREATE INDEX [IX_Pedidos_UsuarioId] ON [Pedidos] ([UsuarioId]);
GO

CREATE INDEX [IX_Pedidos_UsuarioId_Fecha] ON [Pedidos] ([UsuarioId], [Fecha] DESC);
GO
