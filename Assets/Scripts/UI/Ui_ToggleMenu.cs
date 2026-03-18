using UnityEngine;
using TMPro;

namespace RoboPaletizadorUnity
{
    public class UI_MenuToggle : MonoBehaviour
    {
        [Header("Configurações")]
        public RectTransform painelLateral;
        public float tempoAnimacao = 0.3f;
        
        [Tooltip("Teste diferentes curvas no Inspector! Recomendo: easeOutQuart ou easeOutBack")]
        public LeanTweenType curvaAnimacao = LeanTweenType.easeOutQuart;
        
        [Header("Botão de Seta")]
        public TextMeshProUGUI textoSeta;

        private bool _menuAberto = true;
        private float _posicaoXAberta;
        private float _posicaoXFechada;

        private void Start()
        {
            // Registra as posições iniciais
            _posicaoXAberta = painelLateral.anchoredPosition.x;
            _posicaoXFechada = _posicaoXAberta + painelLateral.rect.width; 
        }

        public void AlternarMenu()
        {
            _menuAberto = !_menuAberto; 
            
            if(textoSeta != null)
                textoSeta.text = _menuAberto ? ">" : "<";

            // PONTO DE SEGURANÇA: Cancela qualquer animação anterior se o usuário "spammar" o clique
            LeanTween.cancel(painelLateral.gameObject);

            float destinoX = _menuAberto ? _posicaoXAberta : _posicaoXFechada;

            // A MÁGICA DO LEANTWEEN (Adeus IEnumerator)
            // Usamos o .value para garantir que a âncora do RectTransform seja respeitada perfeitamente
            LeanTween.value(painelLateral.gameObject, painelLateral.anchoredPosition.x, destinoX, tempoAnimacao)
                .setOnUpdate((float valorAtualX) => 
                {
                    painelLateral.anchoredPosition = new Vector2(valorAtualX, painelLateral.anchoredPosition.y);
                })
                .setEase(curvaAnimacao);
        }
    }
}