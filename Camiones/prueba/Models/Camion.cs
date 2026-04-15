namespace prueba.Models
{
    public class Camion
    {
        public int Id { get; set; }
        public string Matricula { get; set; }
        public string Modelo { get; set; }
        public string? Foto { get; set; }

        public List<StockCamion>? traslados { get; set; }
    }
}
