using Microsoft.EntityFrameworkCore;

namespace RestApi.Entidades
{
    public class Mesa
    {
        public int Id { get; set; }
        public int Numero { get; set; }
        public int Capacidad { get; set; }
    }
}

