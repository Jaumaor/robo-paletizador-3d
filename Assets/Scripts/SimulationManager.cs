using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(BoxSpawner))]
    public class SimulationManager : MonoBehaviour
    {
        #region VARIÁVEIS E REFERÊNCIAS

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

        // O lastro base é o 0 (térreo)
        private int _lastroAtual = 0;

        public int LastroAtual => _lastroAtual;
        public int LastroSelecionadoParaEdicao => _lastroVisibilityController != null ? _lastroVisibilityController.LastroSelecionado : 0;
        public event Action AoListaDeLastrosAlterada;

        #endregion

        #region CICLO DE VIDA DA UNITY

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

        #endregion

        #region GERENCIAMENTO DE CAIXAS

        // Função oficial e definitiva para criação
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

            Debug.Log($"[Manager] Caixa {novosDados.Id} CRIADA. Andar/Lastro: {_lastroAtual}");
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

        #endregion

        #region OPERAÇÕES DE LASTRO (MECÂNICA E PADRÕES)

        public void DescerPalletParaProximoLastro()
        {
            // Evita spam de cliques
            if (LeanTween.isTweening(palletTransform.gameObject)) return;

            // 1. A máquina registra que mudou de nível ANTES de mover!
            _lastroAtual++;

            float alturaCaixaMetros = UnitConverter.MmToUnity(config.alturaDaCaixa);
            float novaPosicaoY = palletTransform.position.y - alturaCaixaMetros;

            LeanTween.moveY(palletTransform.gameObject, novaPosicaoY, tempoDescida)
                     .setEaseInOutQuad();

            AoListaDeLastrosAlterada?.Invoke();

            Debug.Log($"[Robô Cartesiano] Pallet desceu {alturaCaixaMetros}m. Novo nível Y: {novaPosicaoY} | Lastro Index: {_lastroAtual}");
        }

        public void CopiarLastroAtual()
        {
            // 1. Descobre qual lastro vamos copiar (Com a trava antibug do -1)
            int lastroBaseParaCopia = _lastroVisibilityController != null 
                                      && _lastroVisibilityController.ModoEdicaoAtivo 
                                      && _lastroVisibilityController.LastroSelecionado != -1
                                      ? _lastroVisibilityController.LastroSelecionado 
                                      : _lastroAtual;

            // 2. Filtra as caixas que pertencem a esse andar
            List<BoxData> caixasParaCopiar = new List<BoxData>();
            foreach (var caixa in _caixasNoAmbiente)
            {
                if (caixa.LastroIndex == lastroBaseParaCopia)
                {
                    caixasParaCopiar.Add(caixa);
                }
            }

            // 3. Trava de segurança: Tem caixa pra copiar?
            if (caixasParaCopiar.Count == 0)
            {
                Debug.LogWarning($"[Manager] O Lastro {lastroBaseParaCopia} está vazio. Não há o que copiar.");
                return;
            }

            // 4. Desce o palete (prepara a cena física e soma +1 no _lastroAtual)
            DescerPalletParaProximoLastro();

            // 5. Instancia os clones no novo andar
            foreach (var caixaOriginal in caixasParaCopiar)
            {
                BoxData clone = new BoxData
                {
                    X = caixaOriginal.X,
                    Y = caixaOriginal.Y,
                    Z = caixaOriginal.Z,
                    Largura = caixaOriginal.Largura,
                    Altura = caixaOriginal.Altura,
                    Comprimento = caixaOriginal.Comprimento,
                    Orientacao = caixaOriginal.Orientacao
                };

                // Cria o clone visualmente. Ele já vai nascer na posição exata em cima da outra!
                AdicionarNovaCaixa(clone);
            }

            Debug.Log($"[Manager] Copiados {caixasParaCopiar.Count} itens do Lastro {lastroBaseParaCopia} para o Lastro {_lastroAtual}.");
        }

        #endregion

        #region INTEGRAÇÃO COM UI E VISIBILIDADE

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

        #endregion
    }
}