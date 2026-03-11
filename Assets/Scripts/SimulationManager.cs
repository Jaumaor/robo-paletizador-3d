using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // Necessário para lermos a tecla 'C'

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(BoxSpawner))]
    public class SimulationManager : MonoBehaviour
    {
        // ==========================================
        // CONFIGURAÇÃO DO PROJETO (vem da Scene_Setup)
        // ==========================================
        [Header("Configuração")]
        [Tooltip("Arraste aqui o mesmo asset ProjectConfig usado na Scene_Setup.")]
        public ProjectConfig config;

        // ==========================================
        // O CÉREBRO: A única lista que a Inteligência e o Robô enxergam
        // ==========================================
        private List<BoxData> _caixasNoAmbiente = new List<BoxData>();

        private BoxSpawner _spawner;
        private int _contadorDeIds = 1; // Para darmos IDs únicos no nosso teste

        private void Awake()
        {
            _spawner = GetComponent<BoxSpawner>();
        }

        private void Update()
        {
            // Atalho de Prototipagem: Se apertar 'C', fabrica uma caixa
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                GerarCaixaDeTesteAleatoria();
            }
        }

        public void GerarCaixaDeTesteAleatoria()
        {
            // Lê as medidas do ProjectConfig (se existir), senão usa fallback
            float largura = config != null ? config.larguraDaCaixa : 320f;
            float altura = config != null ? config.alturaDaCaixa : 200f;
            float comprimento = config != null ? config.comprimentoDaCaixa : 240f;

            // 1. Fabrica os dados puramente matemáticos
            BoxData novosDados = new BoxData
            {
                Id = _contadorDeIds++,
                X = Random.Range(0, 500), // Nasce num X aleatório só pra não empilhar exatamente uma dentro da outra
                Y = Random.Range(0, 500),
                Largura = largura,
                Altura = altura,
                Comprimento = comprimento,
                Orientacao = "horizontal"
            };

            // 2. Manda para a nossa função oficial
            AdicionarNovaCaixa(novosDados);
        }

        // A porta de entrada oficial para qualquer caixa nova no sistema
        public void AdicionarNovaCaixa(BoxData novosDados)
        {
            // 1. Alimenta o cérebro
            _caixasNoAmbiente.Add(novosDados);

            // 2. Fabrica o corpo (Visual) no lastro 0
            GameObject caixaVisual = _spawner.SpawnBox(novosDados, 0);

            // 3. Entrega o "Walkie-Talkie" para a caixa
            BoxInteractable interactable = caixaVisual.GetComponent<BoxInteractable>();
            if (interactable != null)
            {
                interactable.AoSolicitarRemocao += RemoverCaixaDoSistema;
            }

            Debug.Log($"[Manager] Caixa {novosDados.Id} CRIADA. Total na memória: {_caixasNoAmbiente.Count}");
        }

        // A função que o Walkie-Talkie aciona
        private void RemoverCaixaDoSistema(BoxInteractable caixaQueGritou)
        {
            // 1. Removemos da matemática
            _caixasNoAmbiente.Remove(caixaQueGritou.dadosCaixa);

            // 2. Cortamos o fio do telefone (Boas práticas para evitar Memory Leak na Unity)
            caixaQueGritou.AoSolicitarRemocao -= RemoverCaixaDoSistema;

            Debug.Log($"[Manager] Caixa {caixaQueGritou.dadosCaixa.Id} DELETADA. Total na memória: {_caixasNoAmbiente.Count}");
        }
    }
}