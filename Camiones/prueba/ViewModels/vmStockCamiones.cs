using prueba.Models;

namespace prueba.ViewModels
{
    public class vmStockCamiones
    {
        public List<StockCamion> ListaStockCamiones { get; set; }
        public string busqNombre { get; set; }
        public string busqConductor { get; set; }
        public Paginador paginadorVM { get; set; }
    }
}
