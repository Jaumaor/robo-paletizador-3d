using UnityEngine;

namespace RoboPaletizadorUnity
{
    /// <summary>
    /// ScriptableObject que armazena TODAS as configurações do projeto.
    /// Funciona como o "caminhão de mudança" entre a Scene_Setup e a Scene_Simulacao.
    /// Para criar um novo preset: Assets > Create > Robo Paletizador > Configuração do Projeto
    /// </summary>
    [CreateAssetMenu(fileName = "NovaConfiguracao", menuName = "Robo Paletizador/Configuração do Projeto")]
    public class ProjectConfig : ScriptableObject
    {
        public bool simulacaoIniciada = false;
        // ==========================================
        // IDENTIFICAÇÃO
        // ==========================================
        [Header("Identificação")]
        public string nomeDoProjeto = "Projeto X";

        // ==========================================
        // MEDIDAS DA CAIXA (mm)
        // ==========================================
        [Header("Medidas da Caixa (mm)")]
        public float larguraDaCaixa = 320f;
        public float alturaDaCaixa = 300f;
        public float comprimentoDaCaixa = 240f;

        // ==========================================
        // VELOCIDADES DOS EIXOS
        // ==========================================
        [Header("Velocidades dos Eixos")]
        public float velocidadeX = 0f;
        public float velocidadeY = 0f;

        // ==========================================
        // POSIÇÃO MANUAL DOS EIXOS
        // ==========================================
        [Header("Posição Manual dos Eixos")]
        public float moverX = 100f;
        public float moverY = 100f;

        // ==========================================
        // FATORES DE CONVERSÃO
        // ==========================================
        [Header("Fatores de Conversão")]
        public float fatorX = 4.17f;
        public float fatorY = 2.80f;

        // ==========================================
        // DESLOCAMENTOS (OFFSETS INICIAIS)
        // ==========================================
        [Header("Deslocamentos (Offsets Iniciais)")]
        public float deslocamentoInicioVertical = -65f;
        public float deslocamentoInicioHorizontal = -55f;

        // ==========================================
        // INCREMENTOS — CAIXA VERTICAL
        // ==========================================
        [Header("Incrementos — Caixa Vertical")]
        public float incrementaYCaixaVertical = -140f;
        public float incrementaXCaixaVertical = -250f;

        // ==========================================
        // INCREMENTOS — CAIXA HORIZONTAL
        // ==========================================
        [Header("Incrementos — Caixa Horizontal")]
        public float incrementaYCaixaHorizontal = -140f;
        public float incrementaXCaixaHorizontal = 0f;

        // ==========================================
        // MODO DE OPERAÇÃO
        // ==========================================
        [Header("Modo de Operação")]
        public ModoOperacao modoOperacao = ModoOperacao.CriarComandos;

        // ==========================================
        // DADOS DA SIMULAÇÃO (PERSISTÊNCIA)
        // ==========================================
        [Header("Dados da Simulação (Não edite manualmente)")]
        // Usamos uma lista de BoxData para salvar as caixas
        public System.Collections.Generic.List<BoxData> caixasSalvas = new System.Collections.Generic.List<BoxData>();
        public int lastroAtualSalvo = 0;

        // Uma flag para sabermos se o usuário só foi ali nas configurações e voltou, 
        // ou se é a primeira vez que ele abre o programa.
        public bool temDadosSalvos = false;

        [HideInInspector]
        public bool retornarParaSimulacao = false;
    }

    public enum ModoOperacao
    {
        CriarComandos,
        ConectarMaquina
    }
}
