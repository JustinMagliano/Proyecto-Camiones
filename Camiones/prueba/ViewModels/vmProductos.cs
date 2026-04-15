using prueba.Models;

namespace prueba.ViewModels
{
    public class vmProductos
    {
        public List<Producto> ListaProductos { get; set; }
        public string busqNombre { get; set; }
        public Paginador paginadorVM { get; set; }
    }
}
