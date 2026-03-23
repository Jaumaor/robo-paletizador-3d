using System.Collections.Generic;
using UnityEngine;
using TMPro; // Essencial para o Dropdown do TextMeshPro

namespace RoboPaletizadorUnity
{
    public class UI_ModalCopyPallet : MonoBehaviour
    {
        [Header("Referências")]
        public SimulationManager manager;
        public GameObject painelModal; // A janela inteira do popup
        public TMP_Dropdown dropdownLastros;

        // Memória para sabermos qual número real o usuário escolheu na lista
        private List<int> _lastrosMapeados = new List<int>();

        public void AbrirModal()
        {
            painelModal.SetActive(true);
            dropdownLastros.ClearOptions();
            _lastrosMapeados.Clear();

            List<string> opcoesDeTexto = new List<string>();
            
            // Pega todos os andares que têm caixas na cena
            List<int> todosOsLastros = manager.ObterLastrosDisponiveisOrdenados();

            // Filtro: Só queremos mostrar lastros que vieram ANTES do andar atual e que não estão vazios
            foreach (int lastro in todosOsLastros)
            {
                if (lastro < manager.LastroAtual)
                {
                    _lastrosMapeados.Add(lastro);
                    opcoesDeTexto.Add($"Lastro {lastro}");
                }
            }

            // Trava de UX: Se ele tentar copiar no térreo ou se todos os andares de baixo estiverem vazios
            if (opcoesDeTexto.Count == 0)
            {
                opcoesDeTexto.Add("Nenhum lastro disponível");
                dropdownLastros.interactable = false;
            }
            else
            {
                dropdownLastros.interactable = true;
            }

            dropdownLastros.AddOptions(opcoesDeTexto);
        }

        public void FecharModal()
        {
            painelModal.SetActive(false);
        }

        public void ConfirmarCopia()
        {
            // Só copia se a lista for válida e clicável
            if (dropdownLastros.options.Count > 0 && dropdownLastros.interactable)
            {
                // Pega o número real do lastro baseado na opção que ele clicou
                int lastroEscolhido = _lastrosMapeados[dropdownLastros.value];
                
                // Manda o Cérebro trabalhar!
                manager.CopiarLastroEspecifico(lastroEscolhido);
            }
            
            FecharModal();
        }
    }
}