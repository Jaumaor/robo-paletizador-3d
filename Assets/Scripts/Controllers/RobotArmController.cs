using UnityEngine;

namespace RoboPaletizadorUnity
{
    public class RobotArmController : MonoBehaviour
    {
        [Header("Referências")]
        [Tooltip("Arraste o objeto que representa a Garra visualmente aqui.")]
        public Transform garraVisual;

        [Header("Configurações")]
        public float velocidadeEmMetrosPorSegundo = 2.0f;

        private Vector3 _posicaoAlvo;
        private bool _emMovimento = false;

        private void Start()
        {
            if (garraVisual != null) _posicaoAlvo = garraVisual.position;
        }

        private void Update()
        {
            if (!_emMovimento || garraVisual == null) return;

            // Move a garra suavemente da posição atual até o alvo
            garraVisual.position = Vector3.MoveTowards(
                garraVisual.position, 
                _posicaoAlvo, 
                velocidadeEmMetrosPorSegundo * Time.deltaTime
            );

            // Se a distância for menor que 1 milímetro, consideramos que chegou
            if (Vector3.Distance(garraVisual.position, _posicaoAlvo) < 0.001f)
            {
                garraVisual.position = _posicaoAlvo; // Crava a posição exata
                _emMovimento = false;
                Debug.Log("[RobotArm] Garra chegou ao destino.");
            }
        }

        public void MoverParaCaixa(GameObject caixaAlvo)
        {
            // Pega a posição no mundo da caixa e sobe a garra para ficar exatamente em cima dela
            Vector3 alvo = caixaAlvo.transform.position;
            alvo.y += caixaAlvo.transform.localScale.y; // Sobe o equivalente à altura da caixa
            
            _posicaoAlvo = alvo;
            _emMovimento = true;
            Debug.Log($"[RobotArm] Indo para a caixa {caixaAlvo.name} na posição {alvo}");
        }
    }
}