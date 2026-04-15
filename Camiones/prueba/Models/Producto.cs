namespace prueba.Models
{
    public class Producto
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string? Foto { get; set; }

        public List<Stock>? movimientos { get; set; }
    }
}
