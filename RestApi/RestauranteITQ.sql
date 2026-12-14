CREATE TABLE [Categorias] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Mesas] (
    [Id] int NOT NULL IDENTITY,
    [Numero] int NOT NULL,
    [Capacidad] int NOT NULL,
    CONSTRAINT [PK_Mesas] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Platos] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(max) NOT NULL,
    [Descripcion] nvarchar(max) NULL,
    [Precio] decimal(10,2) NOT NULL,
    [CategoriaId] int NOT NULL,
    [Disponible] bit NOT NULL,
    CONSTRAINT [PK_Platos] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Usuarios] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(max) NOT NULL,
    [Correo] nvarchar(max) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [Rol] nvarchar(max) NOT NULL,
    [Activo] bit NOT NULL,
    [Telefono] nvarchar(25) NULL,
    [Direccion] nvarchar(250) NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Pedidos] (
    [Id] int NOT NULL IDENTITY,
    [MesaId] int NULL,
    [UsuarioId] int NULL,
    [Fecha] datetime2 NOT NULL,
    [Estado] nvarchar(max) NOT NULL,
    [TipoPedido] nvarchar(20) NOT NULL DEFAULT N'Local',
    [TelefonoContacto] nvarchar(25) NULL,
    [DireccionEntrega] nvarchar(250) NULL,
    [Notas] nvarchar(300) NULL,
    CONSTRAINT [PK_Pedidos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Pedidos_Mesas_MesaId] FOREIGN KEY ([MesaId]) REFERENCES [Mesas] ([Id]),
    CONSTRAINT [FK_Pedidos_Usuarios_UsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Usuarios] ([Id])
);
GO


CREATE TABLE [DetallesPedido] (
    [Id] int NOT NULL IDENTITY,
    [PedidoId] int NOT NULL,
    [PlatoId] int NOT NULL,
    [Cantidad] int NOT NULL,
    [PrecioUnitario] decimal(10,2) NOT NULL,
    CONSTRAINT [PK_DetallesPedido] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DetallesPedido_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_DetallesPedido_Platos_PlatoId] FOREIGN KEY ([PlatoId]) REFERENCES [Platos] ([Id]) ON DELETE CASCADE
);
GO


CREATE INDEX [IX_DetallesPedido_PedidoId] ON [DetallesPedido] ([PedidoId]);
GO


CREATE INDEX [IX_DetallesPedido_PlatoId] ON [DetallesPedido] ([PlatoId]);
GO


CREATE INDEX [IX_Pedidos_MesaId] ON [Pedidos] ([MesaId]);
GO


CREATE INDEX [IX_Pedidos_UsuarioId] ON [Pedidos] ([UsuarioId]);
GO


