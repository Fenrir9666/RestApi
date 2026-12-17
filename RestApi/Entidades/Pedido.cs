namespace RestApi.Entidades
{
    public class Pedido
    {
        public int Id { get; set; }
        public int? MesaId { get; set; }
        public int? UsuarioId { get; set; }
        public DateTime Fecha { get; set; }
        public string Estado { get; set; } = "Pendiente";
        public string TipoPedido { get; set; } = TiposPedido.Local;
        public string? TelefonoContacto { get; set; }
        public string? DireccionEntrega { get; set; }
        public string? Notas { get; set; }
        public bool EsPedidoQr { get; set; }

        public Mesa? Mesa { get; set; }
        public Usuario? Usuario { get; set; }
        public List<DetallesPedido> Detalles { get; set; } = [];
    }
}
