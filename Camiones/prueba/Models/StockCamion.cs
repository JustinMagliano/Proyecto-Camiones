namespace prueba.Models
{
    public class StockCamion
    {
        public int Id { get; set; }
        public int CamionId { get; set; }
        public string Fecha { get; set; }
        public string Conductor { get; set; }
        public string Destino { get; set; }
        public string Descripcion { get; set; }
        public Camion? camion { get; set; }
    }
}
