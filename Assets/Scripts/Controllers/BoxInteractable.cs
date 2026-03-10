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

        private Camera _cameraPrincipal;
        private Plane _planoDeArraste;
        private Vector3 _offsetCaminhoMouse;
        private BoxCollider _palletCollider;

        // Controle de estado explícito (nada de mágica por baixo dos panos)
        private bool _estaSendoArrastada = false;

        private void Start()
        {
            _cameraPrincipal = Camera.main;

            GameObject objetoPallet = GameObject.Find("Pallet");
            if (objetoPallet != null)
            {
                _palletCollider = objetoPallet.GetComponent<BoxCollider>();
            }
            else
            {
                Debug.LogError("Socorro! Não achei um objeto chamado 'Pallet' na cena.");
            }
        }

        private void Update()
        {
            // Proteção: se não houver mouse conectado, não faz nada
            if (Mouse.current == null) return;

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
            dadosCaixa.Largura = dadosCaixa.Altura;
            dadosCaixa.Altura = temp;

            // Troca a string de orientação
            dadosCaixa.Orientacao = (dadosCaixa.Orientacao == "horizontal") ? "vertical" : "horizontal";

            // 2. Atualiza o Corpo (Visual 3D)
            Vector3 escalaAtual = transform.localScale;
            transform.localScale = new Vector3(escalaAtual.z, escalaAtual.y, escalaAtual.x);

            Debug.Log($"[Caixa {dadosCaixa.Id}] Girou! Nova orientação: {dadosCaixa.Orientacao}. Novas medidas: L={dadosCaixa.Largura}x{dadosCaixa.Altura}");

            AtualizarDadosMatematicos();
        }

        private void DeletarCaixa()
        {
            AoSolicitarRemocao?.Invoke(this);

            Destroy(gameObject);
        }

        private void TentarPegarCaixa(Vector2 mousePos)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;

            Ray raio = _cameraPrincipal.ScreenPointToRay(mousePos);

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
            Ray raio = _cameraPrincipal.ScreenPointToRay(mousePos);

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
            if (_palletCollider == null) return;

            // 1. Pega as bordas exatas do Pallet no mundo 3D (não importa onde ele esteja)
            Bounds limitesPallet = _palletCollider.bounds;

            // 2. Pega o tamanho da nossa caixa
            float larguraCaixaUnity = transform.localScale.x;
            float comprimentoCaixaUnity = transform.localScale.z;

            // ==========================================
            // 3. A MÁGICA DA TRAVA GLOBAL
            // ==========================================
            // Para a caixa não ficar com "metade do corpo" pra fora do pallet, 
            // o limite da posição dela é a borda do pallet MENOS a metade do próprio corpo dela.
            float limiteMinX = limitesPallet.min.x + (larguraCaixaUnity / 2f);
            float limiteMaxX = limitesPallet.max.x - (larguraCaixaUnity / 2f);

            float limiteMinZ = limitesPallet.min.z + (comprimentoCaixaUnity / 2f);
            float limiteMaxZ = limitesPallet.max.z - (comprimentoCaixaUnity / 2f);

            // Grampeia a posição atual do mouse dentro dessa "jaula"
            float xTravado = Mathf.Clamp(transform.position.x, limiteMinX, limiteMaxX);
            float zTravado = Mathf.Clamp(transform.position.z, limiteMinZ, limiteMaxZ);

            // Força o cubo 3D a não passar das bordas
            transform.position = new Vector3(xTravado, transform.position.y, zTravado);

            // ==========================================
            // 4. TRADUZIR PARA O CÉREBRO (Zero na Quina)
            // ==========================================
            // A nossa IA de rota precisa que a quina inferior esquerda seja sempre o X=0, Y=0.
            // Então nós subtraímos a quina do pallet (limiteMin) da posição da caixa.
            float xParaCerebro = xTravado - limiteMinX;
            float zParaCerebro = zTravado - limiteMinZ;

            // Salva na memória em milímetros
            dadosCaixa.X = System.Math.Round(UnitConverter.UnityToMm(xParaCerebro), 1);
            dadosCaixa.Y = System.Math.Round(UnitConverter.UnityToMm(zParaCerebro), 1);
        }
    }
}