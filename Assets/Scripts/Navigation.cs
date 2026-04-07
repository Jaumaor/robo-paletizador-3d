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
        /// Exige que o ProjectConfig resete seus dados internos e volta para a tela de configurações.
        /// </summary>
        public void RecarregarPagina()
        {
            if (config != null)
            {
                // 1. Delega a faxina completa para o próprio arquivo de dados
                config.ResetarEstadoGeral();

                // 2. Carrega a cena de configurações (Zeradinha)
                SceneManager.LoadScene(nomeCenaConfiguracoes);
            }
            else
            {
                Debug.LogError("[Navigation] O asset ProjectConfig não foi atribuído no Inspector!");
            }
        }
    }
}