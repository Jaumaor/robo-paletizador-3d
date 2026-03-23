using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoboPaletizadorUnity
{
    public class Navigation : MonoBehaviour
    {
        public ProjectConfig config;

        [SerializeField] private string nomeCenaConfiguracoes = "SettingsScene";

        public void IrParaConfiguracoes()
        {
            if (config != null)
            {
                SimulationManager manager = UnityEngine.Object.FindFirstObjectByType<SimulationManager>();
                if (manager != null)
                {
                    manager.IrParaTelaConfiguracoes(preservarEstadoAtual: true);
                }

                config.retornarParaSimulacao = true;
            }

            SceneManager.LoadScene(nomeCenaConfiguracoes);
        }

        /// <summary>
        /// Reseta o estado do projeto e volta para a tela de formulário.
        /// </summary>
        public void RecarregarPagina()
        {
            if (config != null)
            {
                config.simulacaoIniciada = false;
                config.retornarParaSimulacao = false;
                config.temDadosSalvos = false;
                config.lastroAtualSalvo = 0;
                config.caixasSalvas.Clear();

                SceneManager.LoadScene(nomeCenaConfiguracoes);
            }
            else
            {
                Debug.LogError("[Navigation] O asset ProjectConfig não foi atribuído no Inspector!");
            }
        }
    }
}