using UnityEngine;

namespace RoboPaletizadorUnity
{
    /// <summary>
    /// Utilitário estático para isolar a conversão entre o Sistema Inteligente (milímetros)
    /// e a engine da Unity (metros/unidades).
    /// </summary>
    public static class UnitConverter
    {
        private const float MmToMetersFactor = 1000f;

        // Converte do Cérebro para a Unity
        public static float MmToUnity(double milimetros)
        {
            return (float)(milimetros / MmToMetersFactor);
        }

        // Converte da Unity para o Cérebro (caso você arraste uma caixa com o mouse no futuro)
        public static double UnityToMm(float unityUnits)
        {
            return unityUnits * MmToMetersFactor;
        }

        // Método utilitário para converter as dimensões de uma Caixa em escala 3D
        public static Vector3 ObterEscalaUnity(double larguraMm, double alturaMm, double comprimentoMm)
        {
            // Na Unity: 
            // X = Largura
            // Y = Altura (Para cima)
            // Z = Comprimento / Profundidade
            return new Vector3(
                MmToUnity(larguraMm),
                MmToUnity(alturaMm),
                MmToUnity(comprimentoMm)
            );
        }
    }
}