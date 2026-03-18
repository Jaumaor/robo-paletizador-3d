using System.Collections.Generic;
using UnityEngine;

namespace RoboPaletizadorUnity
{
    public class LastroVisibilityController : MonoBehaviour
    {
        private bool _modoEdicaoPorLastroAtivo;
        private int _lastroSelecionado;
        private bool _mostrarTodosNoModoEdicao;

        public bool ModoEdicaoPorLastroAtivo => _modoEdicaoPorLastroAtivo;
        public int LastroSelecionado => _mostrarTodosNoModoEdicao ? -1 : _lastroSelecionado;

        public void AtivarModoEdicaoPorLastro(bool ativo, List<BoxInteractable> caixas)
        {
            _modoEdicaoPorLastroAtivo = ativo;
            AplicarFiltro(caixas);
        }

        public void SelecionarLastro(int lastroIndex, List<BoxInteractable> caixas)
        {
            _mostrarTodosNoModoEdicao = lastroIndex < 0;
            _lastroSelecionado = Mathf.Max(0, lastroIndex);
            AplicarFiltro(caixas);
        }

        public List<int> ObterLastrosDisponiveisOrdenados(List<BoxInteractable> caixas, int lastroFallback)
        {
            HashSet<int> lastros = new HashSet<int>();

            if (caixas != null)
            {
                foreach (BoxInteractable caixa in caixas)
                {
                    if (caixa == null || caixa.dadosCaixa == null) continue;
                    lastros.Add(caixa.dadosCaixa.LastroIndex);
                }
            }

            if (lastros.Count == 0)
            {
                lastros.Add(Mathf.Max(0, lastroFallback));
            }

            List<int> resultado = new List<int>(lastros);
            resultado.Sort();
            return resultado;
        }

        public void AplicarFiltro(List<BoxInteractable> caixas)
        {
            if (caixas == null) return;

            foreach (BoxInteractable caixa in caixas)
            {
                if (caixa == null || caixa.dadosCaixa == null) continue;

                bool visivelEEditavel = !_modoEdicaoPorLastroAtivo
                                        || _mostrarTodosNoModoEdicao
                                        || caixa.dadosCaixa.LastroIndex == _lastroSelecionado;
                caixa.DefinirVisibilidadeParaEdicao(visivelEEditavel);
            }
        }
    }
}