using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(BoxSpawner))]
    public class SimulationManager : MonoBehaviour
    {
        [Header("Sistema de Lastros")]
        public Transform palletTransform; // O objeto do palete de madeira
        public float alturaDaCaixa = 1f; // Ajuste isso no Inspector para a altura real da sua caixa 3D
        public float tempoDescida = 0.5f;

        [Header("Configuração do Projeto")]
        [Tooltip("Arraste aqui o mesmo asset ProjectConfig usado na Scene_Setup.")]
        public ProjectConfig config;

        [Header("Área de Entrada (Esteira/Espera)")]
        [Tooltip("Coordenadas X e Y (em mm) fora do pallet onde a nova caixa sempre nascerá.")]
        public Vector2 coordenadaDeEntrada = new Vector2(-600f, 0f);

        private List<BoxData> _caixasNoAmbiente = new List<BoxData>();
        private List<BoxInteractable> _caixasVisuais = new List<BoxInteractable>();

        private BoxSpawner _spawner;
        private LastroVisibilityController _lastroVisibilityController;

        // A MÁGICA COMEÇA AQUI: O lastro base é o 0 (térreo)
        private int _lastroAtual = 0;

        public int LastroAtual => _lastroAtual;
        public int LastroSelecionadoParaEdicao => _lastroVisibilityController != null ? _lastroVisibilityController.LastroSelecionado : 0;
        public event Action AoListaDeLastrosAlterada;

        private void Awake()
        {
            _spawner = GetComponent<BoxSpawner>();
            _lastroVisibilityController = GetComponent<LastroVisibilityController>();

            if (_lastroVisibilityController == null)
            {
                _lastroVisibilityController = gameObject.AddComponent<LastroVisibilityController>();
            }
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
            novosDados.LastroIndex = _lastroAtual;
            _caixasNoAmbiente.Add(novosDados);

            // O PULO DO GATO: Passamos a variável _lastroAtual em vez de zero!
            GameObject caixaVisual = _spawner.SpawnBox(novosDados, _lastroAtual);

            BoxInteractable interactable = caixaVisual.GetComponent<BoxInteractable>();
            if (interactable != null)
            {
                interactable.AoSolicitarRemocao += RemoverCaixaDoSistema;
                interactable.todasAsCaixasNoSistema = _caixasVisuais;
                _caixasVisuais.Add(interactable);
            }

            _lastroVisibilityController?.AplicarFiltro(_caixasVisuais);
            AoListaDeLastrosAlterada?.Invoke();

            Debug.Log($"[Manager] Caixa {novosDados.Id} CRIADA na Área de Entrada (X:{novosDados.X}, Y:{novosDados.Y}). Andar/Lastro: {_lastroAtual}");
        }

        private void RemoverCaixaDoSistema(BoxInteractable caixaQueGritou)
        {
            _caixasNoAmbiente.Remove(caixaQueGritou.dadosCaixa);
            _caixasVisuais.Remove(caixaQueGritou);

            caixaQueGritou.AoSolicitarRemocao -= RemoverCaixaDoSistema;
            Destroy(caixaQueGritou.gameObject);

            ReorganizarIndices();
            _lastroVisibilityController?.AplicarFiltro(_caixasVisuais);
            AoListaDeLastrosAlterada?.Invoke();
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

        public void DescerPalletParaProximoLastro()
        {
            // Evita o usuário spammar o clique e quebrar a animação
            if (LeanTween.isTweening(palletTransform.gameObject)) return;

            // 1. A máquina registra que mudou de nível ANTES de mover!
            _lastroAtual++;

            // Lemos a altura da caixa direto do seu ScriptableObject e já convertemos pra metros
            float alturaCaixaMetros = UnitConverter.MmToUnity(config.alturaDaCaixa);

            // Calcula a nova posição subtraindo a altura da caixa da posição atual do pallet
            float novaPosicaoY = palletTransform.position.y - alturaCaixaMetros;

            // Faz o pallet inteiro afundar suavemente
            LeanTween.moveY(palletTransform.gameObject, novaPosicaoY, 0.5f)
                     .setEaseInOutQuad();

            AoListaDeLastrosAlterada?.Invoke();

            Debug.Log($"[Robô Cartesiano] Pallet desceu {alturaCaixaMetros}m. Novo nível Y: {novaPosicaoY} | Lastro Index: {_lastroAtual}");
        }

        public List<int> ObterLastrosDisponiveisOrdenados()
        {
            if (_lastroVisibilityController == null)
            {
                return new List<int> { Mathf.Max(0, _lastroAtual) };
            }

            return _lastroVisibilityController.ObterLastrosDisponiveisOrdenados(_caixasVisuais, _lastroAtual);
        }

        public void AtivarModoEdicaoPorLastro(bool ativo)
        {
            _lastroVisibilityController?.AtivarModoEdicaoPorLastro(ativo, _caixasVisuais);
        }

        public void SelecionarLastroParaEdicao(int lastroIndex)
        {
            _lastroVisibilityController?.SelecionarLastro(lastroIndex, _caixasVisuais);
        }

        public void ReaplicarFiltroDeLastro()
        {
            _lastroVisibilityController?.AplicarFiltro(_caixasVisuais);
        }
    }
}