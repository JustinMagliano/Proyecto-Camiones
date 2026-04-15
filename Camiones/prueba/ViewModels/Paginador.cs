namespace prueba.ViewModels
{
    public class Paginador
    {
        public int paginaActual { get; set; }
        public int cantRegistro { get; set; }
        public int cantRegistrosPagina { get; set; }

        public int cantPaginas => (int)Math.Ceiling((decimal)cantRegistro / cantRegistrosPagina);

        public Dictionary<string, string> filtros = new Dictionary<string, string>();
    }
}
