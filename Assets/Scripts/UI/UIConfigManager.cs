using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace RoboPaletizadorUnity
{
    /// <summary>
    /// Gerencia o formulário de configuração na Scene_Setup.
    /// Lê os campos da UI, grava no ScriptableObject e carrega a cena de simulação.
    /// Anexe este script a um GameObject vazio chamado "ConfigManager" no Canvas.
    /// </summary>
    public class UIConfigManager : MonoBehaviour
    {
        // ==========================================
        // REFERÊNCIA AO ARQUIVO DE CONFIGURAÇÃO
        // ==========================================
        [Header("Arquivo de Configuração")]
        [Tooltip("Arraste aqui o asset ProjectConfig criado em Assets/Data.")]
        public ProjectConfig config;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — IDENTIFICAÇÃO
        // ==========================================
        [Header("Identificação")]
        public TMP_InputField inputNomeDoProjeto;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — MEDIDAS DA CAIXA
        // ==========================================
        [Header("Medidas da Caixa")]
        public TMP_InputField inputLarguraCaixa;
        public TMP_InputField inputAlturaCaixa;
        public TMP_InputField inputComprimentoCaixa;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — VELOCIDADES
        // ==========================================
        [Header("Velocidades dos Eixos")]
        public TMP_InputField inputVelocidadeX;
        public TMP_InputField inputVelocidadeY;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — POSIÇÃO MANUAL
        // ==========================================
        [Header("Posição Manual dos Eixos")]
        public TMP_InputField inputMoverX;
        public TMP_InputField inputMoverY;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — FATORES
        // ==========================================
        [Header("Fatores de Conversão")]
        public TMP_InputField inputFatorX;
        public TMP_InputField inputFatorY;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — DESLOCAMENTOS
        // ==========================================
        [Header("Deslocamentos (Offsets Iniciais)")]
        public TMP_InputField inputDeslocamentoVertical;
        public TMP_InputField inputDeslocamentoHorizontal;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — INCREMENTOS VERTICAL
        // ==========================================
        [Header("Incrementos — Caixa Vertical")]
        public TMP_InputField inputIncrementaYVertical;
        public TMP_InputField inputIncrementaXVertical;

        // ==========================================
        // CAMPOS DO FORMULÁRIO — INCREMENTOS HORIZONTAL
        // ==========================================
        [Header("Incrementos — Caixa Horizontal")]
        public TMP_InputField inputIncrementaYHorizontal;
        public TMP_InputField inputIncrementaXHorizontal;

        // ==========================================
        // NOME DA CENA DE SIMULAÇÃO
        // ==========================================
        [Header("Navegação")]
        [Tooltip("Nome exato da Scene de simulação no Build Settings.")]
        public string nomeSceneSimulacao = "Scene_Simulacao";

        // ==========================================
        // INICIALIZAÇÃO — POPULA O FORMULÁRIO COM OS VALORES ATUAIS
        // ==========================================
        private void Start()
        {
            if (config == null)
            {
                Debug.LogError("[UIConfig] Nenhum ProjectConfig atribuído! Arraste o asset no Inspector.");
                return;
            }

            PreencherFormulario();

            if (config.simulacaoIniciada)
            {
                BloquearCamposEstruturais();
            }
        }

        /// <summary>
        /// Popula todos os campos do formulário com os valores salvos no ScriptableObject.
        /// Útil para quando o usuário voltar à tela de configuração.
        /// </summary>
        private void PreencherFormulario()
        {
            // Identificação
            SetarCampo(inputNomeDoProjeto, config.nomeDoProjeto);

            // Medidas da Caixa
            SetarCampo(inputLarguraCaixa, config.larguraDaCaixa);
            SetarCampo(inputAlturaCaixa, config.alturaDaCaixa);
            SetarCampo(inputComprimentoCaixa, config.comprimentoDaCaixa);

            // Velocidades
            SetarCampo(inputVelocidadeX, config.velocidadeX);
            SetarCampo(inputVelocidadeY, config.velocidadeY);

            // Posição Manual
            SetarCampo(inputMoverX, config.moverX);
            SetarCampo(inputMoverY, config.moverY);

            // Fatores
            SetarCampo(inputFatorX, config.fatorX);
            SetarCampo(inputFatorY, config.fatorY);

            // Deslocamentos
            SetarCampo(inputDeslocamentoVertical, config.deslocamentoInicioVertical);
            SetarCampo(inputDeslocamentoHorizontal, config.deslocamentoInicioHorizontal);

            // Incrementos Vertical
            SetarCampo(inputIncrementaYVertical, config.incrementaYCaixaVertical);
            SetarCampo(inputIncrementaXVertical, config.incrementaXCaixaVertical);

            // Incrementos Horizontal
            SetarCampo(inputIncrementaYHorizontal, config.incrementaYCaixaHorizontal);
            SetarCampo(inputIncrementaXHorizontal, config.incrementaXCaixaHorizontal);
        }

        // ==========================================
        // BOTÃO CONFIRMAR — Salva e muda de cena
        // ==========================================

        /// <summary>
        /// Chamado pelo OnClick() do botão CONFIRMAR.
        /// Lê todos os campos, grava no ScriptableObject e carrega a simulação.
        /// </summary>
        public void AoClicarConfirmar()
        {
            if (config == null)
            {
                Debug.LogError("[UIConfig] Config nula. Não é possível salvar.");
                return;
            }

            if (!ValidarCamposObrigatorios())
            {
                Debug.LogError("[UIConfig] Preencha ao menos as medidas da caixa com valores válidos.");
                return;
            }

            SalvarFormulario();

            if (!config.retornarParaSimulacao)
            {
                config.temDadosSalvos = false;
                config.lastroAtualSalvo = 0;
                config.caixasSalvas.Clear();
            }

            Debug.Log($"[UIConfig] Configuração '{config.nomeDoProjeto}' salva. Carregando simulação...");

            config.simulacaoIniciada = true;
            SceneManager.LoadScene(nomeSceneSimulacao);
        }

        /// <summary>
        /// Grava os valores de todos os campos no ScriptableObject.
        /// </summary>
        private void SalvarFormulario()
        {
            // Identificação
            config.nomeDoProjeto = inputNomeDoProjeto != null ? inputNomeDoProjeto.text : config.nomeDoProjeto;

            // Medidas da Caixa
            config.larguraDaCaixa = LerFloat(inputLarguraCaixa, config.larguraDaCaixa);
            config.alturaDaCaixa = LerFloat(inputAlturaCaixa, config.alturaDaCaixa);
            config.comprimentoDaCaixa = LerFloat(inputComprimentoCaixa, config.comprimentoDaCaixa);

            // Velocidades
            config.velocidadeX = LerFloat(inputVelocidadeX, config.velocidadeX);
            config.velocidadeY = LerFloat(inputVelocidadeY, config.velocidadeY);

            // Posição Manual
            config.moverX = LerFloat(inputMoverX, config.moverX);
            config.moverY = LerFloat(inputMoverY, config.moverY);

            // Fatores
            config.fatorX = LerFloat(inputFatorX, config.fatorX);
            config.fatorY = LerFloat(inputFatorY, config.fatorY);

            // Deslocamentos
            config.deslocamentoInicioVertical = LerFloat(inputDeslocamentoVertical, config.deslocamentoInicioVertical);
            config.deslocamentoInicioHorizontal = LerFloat(inputDeslocamentoHorizontal, config.deslocamentoInicioHorizontal);

            // Incrementos Vertical
            config.incrementaYCaixaVertical = LerFloat(inputIncrementaYVertical, config.incrementaYCaixaVertical);
            config.incrementaXCaixaVertical = LerFloat(inputIncrementaXVertical, config.incrementaXCaixaVertical);

            // Incrementos Horizontal
            config.incrementaYCaixaHorizontal = LerFloat(inputIncrementaYHorizontal, config.incrementaYCaixaHorizontal);
            config.incrementaXCaixaHorizontal = LerFloat(inputIncrementaXHorizontal, config.incrementaXCaixaHorizontal);
        }

        // ==========================================
        // BOTÕES "ENVIAR" — Mover eixo manualmente
        // ==========================================

        /// <summary>
        /// Chamado pelo OnClick() do botão ENVIAR ao lado de "Mover o (X)".
        /// Por enquanto só registra no log — a lógica real virá quando conectarmos à máquina.
        /// </summary>
        public void AoClicarEnviarX()
        {
            float valor = LerFloat(inputMoverX, 0f);
            Debug.Log($"[UIConfig] Comando: Mover eixo X para {valor}");
        }

        /// <summary>
        /// Chamado pelo OnClick() do botão ENVIAR ao lado de "Mover o (Y)".
        /// </summary>
        public void AoClicarEnviarY()
        {
            float valor = LerFloat(inputMoverY, 0f);
            Debug.Log($"[UIConfig] Comando: Mover eixo Y para {valor}");
        }

        /// <summary>
        /// Configura o estado dos campos bloqueados  
        /// </summary>
        private void ConfigurarEstadoCampo(TMP_InputField campo, bool editavel)
        {
            if (campo == null) return;

            campo.interactable = editavel;

            Transform lockIcon = campo.transform.Find("Icon Lock");

            if (lockIcon != null)
            {
                // Se NÃO for editável, mostra o cadeado. Se for editável, esconde.
                lockIcon.gameObject.SetActive(!editavel);
            }

            Color cor = campo.image.color;
            cor.a = editavel ? 1.0f : 0.5f;
            campo.image.color = cor;
        }

        private void BloquearCamposEstruturais()
        {
            // False indica que NÃO é editavel.
            ConfigurarEstadoCampo(inputNomeDoProjeto, false);
            ConfigurarEstadoCampo(inputLarguraCaixa, false);
            ConfigurarEstadoCampo(inputAlturaCaixa, false);
            ConfigurarEstadoCampo(inputComprimentoCaixa, false);
            ConfigurarEstadoCampo(inputVelocidadeX, false);
            ConfigurarEstadoCampo(inputVelocidadeY, false);
            ConfigurarEstadoCampo(inputMoverX, false);
            ConfigurarEstadoCampo(inputMoverY, false);
        }

        // ==========================================
        // UTILITÁRIOS
        // ==========================================

        private bool ValidarCamposObrigatorios()
        {
            return float.TryParse(inputLarguraCaixa?.text, out _)
                && float.TryParse(inputAlturaCaixa?.text, out _)
                && float.TryParse(inputComprimentoCaixa?.text, out _);
        }

        private float LerFloat(TMP_InputField campo, float fallback)
        {
            if (campo != null && float.TryParse(campo.text, out float valor))
                return valor;
            return fallback;
        }

        private void SetarCampo(TMP_InputField campo, float valor)
        {
            if (campo != null) campo.text = valor.ToString("F2");
        }

        private void SetarCampo(TMP_InputField campo, string valor)
        {
            if (campo != null) campo.text = valor;
        }
    }
}
