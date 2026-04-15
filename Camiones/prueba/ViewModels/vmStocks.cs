using prueba.Models;

namespace prueba.ViewModels
{
    public class vmStocks
    {
        public List<Stock> ListaStock { get; set; }
        public string busqNombre { get; set; }
        public Paginador paginadorVM { get; set; }
    }
}
