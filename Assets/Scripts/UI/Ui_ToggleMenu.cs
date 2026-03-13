using UnityEngine;
using UnityEngine.UI;
using TMPro; // Para mudar a seta do botão
using System.Collections; // Necessário para a Coroutine

namespace RoboPaletizadorUnity
{
    public class UI_MenuToggle : MonoBehaviour
    {
        [Header("Configurações")]
        public RectTransform painelLateral;
        public float tempoAnimacao = 0.3f;
        
        [Header("Botão de Seta")]
        public TextMeshProUGUI textoSeta;

        private bool _menuAberto = true;
        private float _posicaoXAberta;
        private float _posicaoXFechada;
        private Coroutine _animacaoAtual;

        private void Start()
        {
            // 1. Descobrimos onde o painel está agora (aberto)
            _posicaoXAberta = painelLateral.anchoredPosition.x;

            // 2. Calculamos onde ele tem que ir (esconder)
            // Movemos ele para a direita pela exata largura dele
            _posicaoXFechada = _posicaoXAberta + painelLateral.rect.width; 
        }

        // Função que o botão vai chamar
        public void AlternarMenu()
        {
            _menuAberto = !_menuAberto; // Inverte o estado
            
            // Muda a setinha do botão
            if(textoSeta != null)
                textoSeta.text = _menuAberto ? ">" : "<";

            // Se já estiver animando, para a animação antiga
            if (_animacaoAtual != null) StopCoroutine(_animacaoAtual);

            // Começa o movimento suave
            float destinoX = _menuAberto ? _posicaoXAberta : _posicaoXFechada;
            _animacaoAtual = StartCoroutine(DeslizarPainel(destinoX));
        }

        private IEnumerator DeslizarPainel(float destinoX)
        {
            float tempoDecorrido = 0f;
            float posInicialX = painelLateral.anchoredPosition.x;

            while (tempoDecorrido < tempoAnimacao)
            {
                tempoDecorrido += Time.deltaTime;
                float proporcao = Mathf.Clamp01(tempoDecorrido / tempoAnimacao);
                
                // Suavização (Ease-Out)
                proporcao = 1f - Mathf.Pow(1f - proporcao, 3f); 

                float novoX = Mathf.Lerp(posInicialX, destinoX, proporcao);
                painelLateral.anchoredPosition = new Vector2(novoX, painelLateral.anchoredPosition.y);
                
                yield return null;
            }

            // Garante que terminou no lugar exato
            painelLateral.anchoredPosition = new Vector2(destinoX, painelLateral.anchoredPosition.y);
        }
    }
}