using prueba.Models;

namespace prueba.ViewModels
{
    public class vmCamion
    {
        public List<Camion> ListaCamiones { get; set; }
        public string busqModelo { get; set; }
        public string busqMatricula { get; set; }
        public Paginador paginadorVM { get; set; }
    }
}
