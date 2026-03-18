using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoboPaletizadorUnity
{
    public class UILastroDropdownController : MonoBehaviour
    {
        [Header("Referencias")]
        public SimulationManager simulationManager;
        public TMP_Dropdown dropdownLastros;

        [Header("Comportamento")]
        [Tooltip("Quando ativo, o filtro por lastro fica ligado automaticamente ao iniciar.")]
        public bool ativarModoEdicaoAoIniciar = true;
        [Tooltip("Inclui a opcao 'Todos' para visualizar e editar sem isolamento por lastro.")]
        public bool incluirOpcaoTodos = true;

        [Header("Visual Automatico")]
        [Tooltip("Quando ativo, aplica a mesma identidade visual no texto do botao e dos itens internos.")]
        public bool aplicarVisualAutomatico = true;
        public TMP_FontAsset fontePersonalizada;
        public float tamanhoFonte = 35f;
        public Color corTexto = new Color(0.24f, 0.18f, 0.06f);
        public FontStyles estiloFonte = FontStyles.Bold;
        [Tooltip("Altura de cada item da lista interna do dropdown.")]
        public float alturaItemLista = 42f;
        [Tooltip("Espaco entre os itens da lista interna.")]
        public float espacamentoEntreItens = 6f;
        [Tooltip("Margem vertical do texto dos itens (topo e base).")]
        public float margemVerticalTexto = 6f;

        private readonly List<int> _lastrosOrdenados = new List<int>();

        private void Start()
        {
            if (simulationManager == null || dropdownLastros == null)
            {
                Debug.LogWarning("[UILastroDropdown] Referencias nao configuradas.");
                return;
            }

            AplicarVisualNoDropdown();

            dropdownLastros.onValueChanged.AddListener(AoSelecionarItemDropdown);
            simulationManager.AoListaDeLastrosAlterada += AtualizarDropdown;

            if (ativarModoEdicaoAoIniciar)
            {
                simulationManager.AtivarModoEdicaoPorLastro(true);
            }

            AtualizarDropdown();
        }

        private void OnValidate()
        {
            if (!aplicarVisualAutomatico || dropdownLastros == null) return;
            AplicarVisualNoDropdown();
        }

        private void OnDestroy()
        {
            if (dropdownLastros != null)
            {
                dropdownLastros.onValueChanged.RemoveListener(AoSelecionarItemDropdown);
            }

            if (simulationManager != null)
            {
                simulationManager.AoListaDeLastrosAlterada -= AtualizarDropdown;
            }
        }

        public void AtualizarDropdown()
        {
            if (simulationManager == null || dropdownLastros == null) return;

            _lastrosOrdenados.Clear();
            if (incluirOpcaoTodos)
            {
                _lastrosOrdenados.Add(-1);
            }

            _lastrosOrdenados.AddRange(simulationManager.ObterLastrosDisponiveisOrdenados());

            List<string> opcoes = new List<string>();
            for (int i = 0; i < _lastrosOrdenados.Count; i++)
            {
                if (_lastrosOrdenados[i] < 0)
                {
                    opcoes.Add("Todos");
                }
                else
                {
                    opcoes.Add($"Lastro {_lastrosOrdenados[i] + 1}");
                }
            }

            dropdownLastros.ClearOptions();
            dropdownLastros.AddOptions(opcoes);
            AplicarVisualNoDropdown();

            int lastroSelecionado = simulationManager.LastroSelecionadoParaEdicao;
            int indiceSelecionado = Mathf.Max(0, _lastrosOrdenados.IndexOf(lastroSelecionado));

            if (incluirOpcaoTodos && dropdownLastros.options.Count > 0 && _lastrosOrdenados.Contains(-1) && indiceSelecionado < 0)
            {
                indiceSelecionado = _lastrosOrdenados.IndexOf(-1);
            }

            dropdownLastros.SetValueWithoutNotify(indiceSelecionado);

            if (_lastrosOrdenados.Count > 0)
            {
                simulationManager.SelecionarLastroParaEdicao(_lastrosOrdenados[indiceSelecionado]);
            }
        }

        private void AoSelecionarItemDropdown(int indice)
        {
            if (simulationManager == null) return;
            if (indice < 0 || indice >= _lastrosOrdenados.Count) return;

            simulationManager.AtivarModoEdicaoPorLastro(true);
            simulationManager.SelecionarLastroParaEdicao(_lastrosOrdenados[indice]);
        }

        private void AplicarVisualNoDropdown()
        {
            if (!aplicarVisualAutomatico || dropdownLastros == null) return;

            ConfigurarTexto(dropdownLastros.captionText);
            ConfigurarTexto(dropdownLastros.itemText);

            if (dropdownLastros.template != null)
            {
                TMP_Text[] textosTemplate = dropdownLastros.template.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < textosTemplate.Length; i++)
                {
                    ConfigurarTexto(textosTemplate[i]);
                }

                AjustarEspacamentoTemplate();
            }
        }

        private void ConfigurarTexto(TMP_Text texto)
        {
            if (texto == null) return;

            if (fontePersonalizada != null)
            {
                texto.font = fontePersonalizada;
            }

            texto.fontSize = tamanhoFonte;
            texto.color = corTexto;
            texto.fontStyle = estiloFonte;
            texto.enableAutoSizing = false;
            texto.margin = new Vector4(texto.margin.x, margemVerticalTexto, texto.margin.z, margemVerticalTexto);
        }

        private void AjustarEspacamentoTemplate()
        {
            if (dropdownLastros == null || dropdownLastros.template == null) return;

            if (dropdownLastros.itemText != null)
            {
                RectTransform itemTextoRect = dropdownLastros.itemText.rectTransform;
                if (itemTextoRect.parent is RectTransform itemRect)
                {
                    Vector2 tamanho = itemRect.sizeDelta;
                    tamanho.y = alturaItemLista;
                    itemRect.sizeDelta = tamanho;

                    LayoutElement layoutItem = itemRect.GetComponent<LayoutElement>();
                    if (layoutItem == null)
                    {
                        layoutItem = itemRect.gameObject.AddComponent<LayoutElement>();
                    }

                    layoutItem.minHeight = alturaItemLista;
                    layoutItem.preferredHeight = alturaItemLista;
                }
            }

            VerticalLayoutGroup layoutVertical = dropdownLastros.template.GetComponentInChildren<VerticalLayoutGroup>(true);
            if (layoutVertical != null)
            {
                layoutVertical.spacing = espacamentoEntreItens;
            }
        }
    }
}
