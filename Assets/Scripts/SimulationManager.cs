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
        public Transform palletTransform;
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

        private int _lastroAtual = 0;
        private Vector3 _palletPosicaoInicial;

        public int LastroAtual => _lastroAtual;
        public int LastroSelecionadoParaEdicao => _lastroVisibilityController != null ? _lastroVisibilityController.LastroSelecionado : 0;
        public event Action AoListaDeLastrosAlterada;

        #endregion

        #region CICLO DE VIDA DA UNITY

        private void Awake()
        {
            _spawner = GetComponent<BoxSpawner>();
            _lastroVisibilityController = GetComponent<LastroVisibilityController>();
            _palletPosicaoInicial = palletTransform != null ? palletTransform.position : Vector3.zero;

            if (_lastroVisibilityController == null)
            {
                _lastroVisibilityController = gameObject.AddComponent<LastroVisibilityController>();
            }
        }

        private void Start()
        {
            bool deveRestaurar = config != null
                && config.retornarParaSimulacao
                && config.temDadosSalvos
                && config.caixasSalvas != null
                && config.caixasSalvas.Count > 0;

            EntrarNaTelaPrincipal(restaurarEstadoSalvo: deveRestaurar);

            if (config != null)
            {
                // Consome o token de retorno para não restaurar lixo em próximas execuções.
                config.retornarParaSimulacao = false;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                SolicitarNovaCaixa();
            }
        }

        #endregion

        #region GERENCIAMENTO DE CAIXAS

        public void EntrarNaTelaPrincipal(bool restaurarEstadoSalvo)
        {
            ResetarEstadoRuntime();

            if (restaurarEstadoSalvo && config != null && config.temDadosSalvos)
            {
                ReconstruirCenaAPartirDoConfig();
                return;
            }

            _lastroVisibilityController?.AplicarFiltro(_caixasVisuais);
            AoListaDeLastrosAlterada?.Invoke();
        }

        public void IrParaTelaConfiguracoes(bool preservarEstadoAtual)
        {
            if (preservarEstadoAtual)
            {
                SalvarEstadoParaTransacaoDeCena();
                return;
            }

            LimparEstadoSalvo();
            ResetarEstadoRuntime();
        }

        private void ReconstruirCenaAPartirDoConfig()
        {
            Debug.Log("[Manager] Reconstruindo cena a partir dos dados salvos...");

            if (config == null)
            {
                return;
            }

            if (palletTransform != null)
            {
                palletTransform.position = _palletPosicaoInicial;
                Debug.Log($"[Manager Debug] Pallet resetado para posição inicial: {_palletPosicaoInicial}");
            }

            _lastroAtual = config.lastroAtualSalvo;

            if (_lastroAtual > 0 && palletTransform != null)
            {
                float alturaCaixaMetros = UnitConverter.MmToUnity(config.alturaDaCaixa);
                float descidaTotal = _lastroAtual * alturaCaixaMetros;
                Vector3 novaPosicaoPallet = _palletPosicaoInicial + Vector3.down * descidaTotal;
                palletTransform.position = novaPosicaoPallet;
                Debug.Log($"[Manager Debug] Pallet descido para lastro {_lastroAtual}: nova posição Y = {novaPosicaoPallet.y}");

                // Força o recalcule de bounds do collider após mover o pallet
                BoxCollider palletCollider = palletTransform.GetComponentInParent<BoxCollider>();
                if (palletCollider != null)
                {
                    palletCollider.enabled = false;
                    palletCollider.enabled = true;
                }
            }

            // Invvalida o cache do spawner para forçar recaptura com posição atualizada
            if (_spawner != null)
            {
                _spawner.InvalidarCacheColisor();
            }

            foreach (BoxData dadosSalvos in config.caixasSalvas)
            {
                BoxData clone = new BoxData
                {
                    Id = dadosSalvos.Id,
                    LastroIndex = dadosSalvos.LastroIndex,
                    X = dadosSalvos.X,
                    Y = dadosSalvos.Y,
                    Z = dadosSalvos.Z,
                    Largura = dadosSalvos.Largura,
                    Altura = dadosSalvos.Altura,
                    Comprimento = dadosSalvos.Comprimento,
                    Orientacao = dadosSalvos.Orientacao
                };

                _caixasNoAmbiente.Add(clone);

                GameObject caixaVisual = _spawner.SpawnBox(clone, clone.LastroIndex);

                if (caixaVisual == null)
                {
                    continue;
                }

                BoxInteractable interactable = caixaVisual.GetComponent<BoxInteractable>();
                if (interactable != null)
                {
                    interactable.AoSolicitarRemocao += RemoverCaixaDoSistema;
                    interactable.todasAsCaixasNoSistema = _caixasVisuais;
                    _caixasVisuais.Add(interactable);
                }
            }

            _lastroVisibilityController?.AplicarFiltro(_caixasVisuais);
            AoListaDeLastrosAlterada?.Invoke();
        }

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
            if (caixaVisual == null)
            {
                _caixasNoAmbiente.Remove(novosDados);
                return;
            }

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
            if (LeanTween.isTweening(palletTransform.gameObject)) return;

            _lastroAtual++;

            float alturaCaixaMetros = UnitConverter.MmToUnity(config.alturaDaCaixa);
            float novaPosicaoY = palletTransform.position.y - alturaCaixaMetros;

            LeanTween.moveY(palletTransform.gameObject, novaPosicaoY, tempoDescida)
                     .setEaseInOutQuad();

            AoListaDeLastrosAlterada?.Invoke();

            Debug.Log($"[Robô Cartesiano] Pallet desceu {alturaCaixaMetros}m. Novo nível Y: {novaPosicaoY} | Lastro Index: {_lastroAtual}");
        }

        public void CopiarLastroEspecifico(int lastroOrigem)
        {
            List<BoxData> caixasParaCopiar = new List<BoxData>();
            foreach (var caixa in _caixasNoAmbiente)
            {
                if (caixa.LastroIndex == lastroOrigem)
                {
                    caixasParaCopiar.Add(caixa);
                }
            }

            if (caixasParaCopiar.Count == 0)
            {
                Debug.LogWarning($"[Manager] O Lastro {lastroOrigem} está vazio. Não há o que copiar.");
                return;
            }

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

                AdicionarNovaCaixa(clone);
            }

            Debug.Log($"[Manager] Copiados {caixasParaCopiar.Count} itens do Lastro {lastroOrigem} para o Lastro {_lastroAtual}.");
        }

        #endregion

        #region PERSISTÊNCIA DE DADOS

        public void SalvarEstadoParaTransacaoDeCena()
        {
            if (config == null) return;

            config.caixasSalvas.Clear();

            foreach (BoxData caixa in _caixasNoAmbiente)
            {
                config.caixasSalvas.Add(new BoxData
                {
                    Id = caixa.Id,
                    LastroIndex = caixa.LastroIndex,
                    X = caixa.X,
                    Y = caixa.Y,
                    Z = caixa.Z,
                    Largura = caixa.Largura,
                    Altura = caixa.Altura,
                    Comprimento = caixa.Comprimento,
                    Orientacao = caixa.Orientacao
                });
            }

            config.lastroAtualSalvo = _lastroAtual;
            config.temDadosSalvos = true;

            Debug.Log($"[Manager] Estado salvo! {_caixasNoAmbiente.Count} caixas guardadas para a próxima cena.");
        }

        public void LimparEstadoSalvo()
        {
            if (config == null) return;
            config.caixasSalvas.Clear();
            config.lastroAtualSalvo = 0;
            config.temDadosSalvos = false;
        }

        private void ResetarEstadoRuntime()
        {
            for (int i = 0; i < _caixasVisuais.Count; i++)
            {
                BoxInteractable caixaVisual = _caixasVisuais[i];
                if (caixaVisual == null)
                {
                    continue;
                }

                caixaVisual.AoSolicitarRemocao -= RemoverCaixaDoSistema;
                Destroy(caixaVisual.gameObject);
            }

            _caixasVisuais.Clear();
            _caixasNoAmbiente.Clear();
            _lastroAtual = 0;

            if (palletTransform != null)
            {
                if (LeanTween.isTweening(palletTransform.gameObject))
                {
                    LeanTween.cancel(palletTransform.gameObject);
                }

                palletTransform.position = _palletPosicaoInicial;
            }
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