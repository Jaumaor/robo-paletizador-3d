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
                
                SceneManager.LoadScene(nomeCenaConfiguracoes);
            }
            else 
            {
                Debug.LogError("[Navigation] O asset ProjectConfig não foi atribuído no Inspector!");
            }
        }
    }
}