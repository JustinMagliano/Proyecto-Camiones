namespace prueba.Models
{
    public class Stock
    {
        public int Id { get; set; }
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public string Fecha { get; set; }
        public string Descripcion { get; set; }
        public Producto? producto { get; set; }
    }
}
