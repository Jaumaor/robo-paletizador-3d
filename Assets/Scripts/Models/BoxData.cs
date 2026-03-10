namespace RoboPaletizadorUnity
{
    // Estrutura de dados de uma caixa em milimetros, vinda da logica de paletizacao.
    public class BoxData
    {
        public int Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Largura { get; set; }
        public double Altura { get; set; }
        public string Orientacao { get; set; }
    }
}
