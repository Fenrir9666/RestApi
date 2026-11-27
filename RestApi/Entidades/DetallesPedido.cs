namespace RestApi.Entidades
{
    public class DetallesPedido
    {
        public int Id { get; set; }
        public int PedidoId { get; set; }
        public int PlatoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }

        public Plato? Plato { get; set; }
    }
}
