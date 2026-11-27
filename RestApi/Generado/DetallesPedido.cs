using System;
using System.Collections.Generic;
using RestApi.Entidades; // Importa la clase Plato definida en RestApi.Entidades

namespace RestApi.Generado;

public partial class DetallesPedido
{
    public int Id { get; set; }

    public int PedidoId { get; set; }

    public int PlatoId { get; set; }

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public virtual Pedido Pedido { get; set; } = null!;

    public virtual Plato Plato { get; set; } = null!;
}
