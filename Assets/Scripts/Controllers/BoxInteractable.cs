using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems; // Biblioteca de UI

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(Collider))]
    public class BoxInteractable : MonoBehaviour
    {
        [Header("Dados em Tempo Real")]
        public BoxData dadosCaixa;
        public Action<BoxInteractable> AoSolicitarRemocao;

        // --- DEPENDÊNCIAS (Injetadas pelo Spawner) ---
        [HideInInspector] public Camera cameraPrincipal;
        [HideInInspector] public BoxCollider palletCollider;

        private Plane _planoDeArraste;
        private Vector3 _offsetCaminhoMouse;

        // Controle de estado explícito (nada de mágica por baixo dos panos)
        private bool _estaSendoArrastada = false;

        // A função Start() foi DELETADA propositalmente para não causar mais atrasos/bugs!

        private void Update()
        {
            // Proteção: se não houver mouse ou câmera conectada, não faz nada
            if (Mouse.current == null || cameraPrincipal == null) return;

            // Pega a posição exata do ponteiro na tela no frame atual
            Vector2 posicaoMouseTela = Mouse.current.position.ReadValue();

            // 1. CLIQUE INICIAL (Ouvindo o exato frame em que o botão desceu)
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                TentarPegarCaixa(posicaoMouseTela);
            }

            // 2. ARRASTANDO (Enquanto o botão estiver pressionado E esta caixa for a escolhida)
            if (_estaSendoArrastada && Mouse.current.leftButton.isPressed)
            {
                ArrastarCaixa(posicaoMouseTela);
            }

            // 3. SOLTOU O CLIQUE (Ouvindo o exato frame em que o botão subiu)
            if (_estaSendoArrastada && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                SoltarCaixa();
            }

            // Se a caixa estiver selecionada (sendo arrastada) e houver um teclado
            if (_estaSendoArrastada && Keyboard.current != null)
            {
                // Se o usuário apertar Delete ou Backspace
                if (Keyboard.current.deleteKey.wasPressedThisFrame || Keyboard.current.backspaceKey.wasPressedThisFrame)
                {
                    DeletarCaixa();
                }

                // GIRAR (Rotacionar)
                if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    GirarCaixa();
                }
            }
        }

        private void GirarCaixa()
        {
            // 1. Atualiza o Cérebro (Dados Matemáticos)
            double temp = dadosCaixa.Largura;
            dadosCaixa.Largura = dadosCaixa.Comprimento;
            dadosCaixa.Comprimento = temp;

            if (dadosCaixa.Orientacao == "horizontal")
            {
                dadosCaixa.Orientacao = "vertical";
                // Crava exatamente em 90 graus
                transform.localEulerAngles = new Vector3(0, 90f, 0); 
            }
            else
            {
                dadosCaixa.Orientacao = "horizontal";
                // Volta exatamente para o 0
                transform.localEulerAngles = new Vector3(0, 0f, 0); 
            }

            Debug.Log($"[Caixa {dadosCaixa.Id}] Girou! Nova orientação: {dadosCaixa.Orientacao}. Novas medidas globais: L={dadosCaixa.Largura}x{dadosCaixa.Comprimento}");

            // Recalcula a trava do pallet
            AtualizarDadosMatematicos();
        }
        private void DeletarCaixa()
        {
            AoSolicitarRemocao?.Invoke(this);
            Destroy(gameObject);
        }

        private void TentarPegarCaixa(Vector2 mousePos)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Ray raio = cameraPrincipal.ScreenPointToRay(mousePos);

            // Atira um raio físico da câmera. Se bater em um colisor (out RaycastHit hit)...
            if (Physics.Raycast(raio, out RaycastHit hit))
            {
                // Se bateu EXATAMENTE nesta caixa e não em outra
                if (hit.transform == this.transform)
                {
                    _estaSendoArrastada = true;

                    // Cria o chão matemático invisível para arrastar em cima
                    _planoDeArraste = new Plane(Vector3.up, transform.position);

                    if (_planoDeArraste.Raycast(raio, out float distancia))
                    {
                        _offsetCaminhoMouse = transform.position - raio.GetPoint(distancia);
                    }
                }
            }
        }

        private void ArrastarCaixa(Vector2 mousePos)
        {
            Ray raio = cameraPrincipal.ScreenPointToRay(mousePos);

            if (_planoDeArraste.Raycast(raio, out float distancia))
            {
                transform.position = raio.GetPoint(distancia) + _offsetCaminhoMouse;
                AtualizarDadosMatematicos();
            }
        }

        private void SoltarCaixa()
        {
            _estaSendoArrastada = false;
            Debug.Log($"[Caixa {dadosCaixa.Id}] Solta em: X={dadosCaixa.X}mm, Y={dadosCaixa.Y}mm");
        }

       private void AtualizarDadosMatematicos()
        {
            if (palletCollider == null) return;

            // 1. Pega as bordas exatas do Pallet no mundo 3D
            Bounds limitesPallet = palletCollider.bounds;

            // 2. CORREÇÃO: Pega o tamanho real da caixa no mundo através do colisor, e não da escala!
            BoxCollider meuColisor = GetComponent<BoxCollider>();
            float larguraCaixaUnity = meuColisor.bounds.size.x;
            float comprimentoCaixaUnity = meuColisor.bounds.size.z;

            // ==========================================
            // 3. A MÁGICA DA TRAVA GLOBAL
            // ==========================================
            float limiteMinX = limitesPallet.min.x + (larguraCaixaUnity / 2f);
            float limiteMaxX = limitesPallet.max.x - (larguraCaixaUnity / 2f);

            float limiteMinZ = limitesPallet.min.z + (comprimentoCaixaUnity / 2f);
            float limiteMaxZ = limitesPallet.max.z - (comprimentoCaixaUnity / 2f);

            // PROTEÇÃO SÊNIOR: Se a caixa for absurdamente maior que o pallet, impede a "Jaula Invertida"
            if (limiteMinX > limiteMaxX) limiteMinX = limiteMaxX = limitesPallet.center.x;
            if (limiteMinZ > limiteMaxZ) limiteMinZ = limiteMaxZ = limitesPallet.center.z;

            // Grampeia a posição atual do mouse dentro dessa "jaula"
            float xTravado = Mathf.Clamp(transform.position.x, limiteMinX, limiteMaxX);
            float zTravado = Mathf.Clamp(transform.position.z, limiteMinZ, limiteMaxZ);

            // Força o cubo 3D a não passar das bordas
            transform.position = new Vector3(xTravado, transform.position.y, zTravado);

            // ==========================================
            // 4. TRADUZIR PARA O CÉREBRO (Zero na Quina)
            // ==========================================
            float xParaCerebro = xTravado - limiteMinX;
            float zParaCerebro = zTravado - limiteMinZ;

            // Salva na memória em milímetros
            dadosCaixa.X = System.Math.Round(UnitConverter.UnityToMm(xParaCerebro), 1);
            dadosCaixa.Y = System.Math.Round(UnitConverter.UnityToMm(zParaCerebro), 1);
        }
    }
}