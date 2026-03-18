namespace RoboPaletizadorUnity
{
    // Estrutura de dados de uma caixa em milimetros, vinda da logica de paletizacao.
    public class BoxData
    {
        public int Id { get; set; }
        public int LastroIndex { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Largura { get; set; }     // Footprint X no pallet
        public double Altura { get; set; }        // Altura física da caixa (eixo Y na Unity)
        public double Comprimento { get; set; }   // Footprint Z no pallet (profundidade)
        public string Orientacao { get; set; }
    }
}
