using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(BoxSpawner))]
    public class SimulationManager : MonoBehaviour
    {
        [Header("Configuração do Projeto")]
        [Tooltip("Arraste aqui o mesmo asset ProjectConfig usado na Scene_Setup.")]
        public ProjectConfig config;

        [Header("Área de Entrada (Esteira/Espera)")]
        [Tooltip("Coordenadas X e Y (em mm) fora do pallet onde a nova caixa sempre nascerá.")]
        public Vector2 coordenadaDeEntrada = new Vector2(-600f, 0f);

        private List<BoxData> _caixasNoAmbiente = new List<BoxData>();
        private List<BoxInteractable> _caixasVisuais = new List<BoxInteractable>();

        private BoxSpawner _spawner;

        private void Awake()
        {
            _spawner = GetComponent<BoxSpawner>();
        }

        private void Update()
        {
            // Atalho temporário para testes até a UI ser conectada
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                SolicitarNovaCaixa();
            }
        }

        // Função oficial e definitiva para criação (substitui a aleatória)
        public void SolicitarNovaCaixa()
        {
            float largura = config != null ? config.larguraDaCaixa : 320f;
            float altura = config != null ? config.alturaDaCaixa : 200f;
            float comprimento = config != null ? config.comprimentoDaCaixa : 240f;

            BoxData novosDados = new BoxData
            {
                X = coordenadaDeEntrada.x,
                Y = coordenadaDeEntrada.y,
                Largura = largura,
                Altura = altura,
                Comprimento = comprimento,
                Orientacao = "horizontal"
            };

            AdicionarNovaCaixa(novosDados);
        }

        public void AdicionarNovaCaixa(BoxData novosDados)
        {
            novosDados.Id = _caixasVisuais.Count + 1;
            _caixasNoAmbiente.Add(novosDados);

            GameObject caixaVisual = _spawner.SpawnBox(novosDados, 0);

            BoxInteractable interactable = caixaVisual.GetComponent<BoxInteractable>();
            if (interactable != null)
            {
                interactable.AoSolicitarRemocao += RemoverCaixaDoSistema;
                interactable.todasAsCaixasNoSistema = _caixasVisuais; 
                _caixasVisuais.Add(interactable); 
            }

            Debug.Log($"[Manager] Caixa {novosDados.Id} CRIADA na Área de Entrada (X:{novosDados.X}, Y:{novosDados.Y}).");
        }

        private void RemoverCaixaDoSistema(BoxInteractable caixaQueGritou)
        {
            _caixasNoAmbiente.Remove(caixaQueGritou.dadosCaixa);
            _caixasVisuais.Remove(caixaQueGritou);

            caixaQueGritou.AoSolicitarRemocao -= RemoverCaixaDoSistema;
            Destroy(caixaQueGritou.gameObject);

            ReorganizarIndices();
        }

        private void ReorganizarIndices()
        {
            for (int i = 0; i < _caixasVisuais.Count; i++)
            {
                int novoId = i + 1;
                _caixasVisuais[i].dadosCaixa.Id = novoId;
                _caixasVisuais[i].gameObject.name = $"Caixa_{novoId}";
            }
            
            Debug.Log($"[Manager] Organização concluída. Total de caixas: {_caixasVisuais.Count}");
        }
    }
}