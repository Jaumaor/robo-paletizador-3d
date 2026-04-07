using UnityEngine;
using UnityEngine.UI;

namespace RoboPaletizadorUnity
{
    public class UISaveController : MonoBehaviour
    {
        [Header("Dependências")]
        public ProjectPersistenceManager persistenceManager;
        
        [Header("Elementos de UI")]
        public Button btnSalvar;

        private void Start()
        {
            if (btnSalvar != null)
            {
                btnSalvar.onClick.AddListener(OnSalvarClicado);
            }
        }

        private void OnSalvarClicado()
        {
            // 1. Validação de segurança
            if (persistenceManager == null || persistenceManager.config == null)
            {
                Debug.LogError("[UI] Referência do PersistenceManager ou Config está faltando!");
                return;
            }

            // 2. Pega o nome do projeto atual e adiciona o prefixo
            string nomeDoProjetoOriginal = persistenceManager.config.nomeDoProjeto;
            
            // Se o usuário esqueceu de dar um nome, colocamos um fallback
            if (string.IsNullOrWhiteSpace(nomeDoProjetoOriginal))
            {
                nomeDoProjetoOriginal = "Sem_Nome";
            }

            string nomeDoArquivo = $"Projeto_{nomeDoProjetoOriginal}";

            // 3. Manda salvar! (Seu PersistenceManager já sanitiza os espaços e caracteres inválidos)
            bool sucesso = persistenceManager.SalvarReceita(nomeDoArquivo);
            
            if (sucesso)
            {
                Debug.Log($"[UI] Sucesso! Arquivo salvo como: {nomeDoArquivo}.json");
                // Dica visual: Se você tiver um TextMeshPro na tela para avisos, pode ativá-lo aqui.
            }
        }
    }
}