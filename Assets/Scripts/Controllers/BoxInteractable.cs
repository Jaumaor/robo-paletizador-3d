using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace RoboPaletizadorUnity
{
    [RequireComponent(typeof(Collider))]
    public class BoxInteractable : MonoBehaviour
    {
        [Header("Dados em Tempo Real")]
        public BoxData dadosCaixa;
        public Action<BoxInteractable> AoSolicitarRemocao;

        [HideInInspector] public Camera cameraPrincipal;
        [HideInInspector] public BoxCollider palletCollider;
        [HideInInspector] public Transform pontoZeroPallet;
        [HideInInspector] public List<BoxInteractable> todasAsCaixasNoSistema;

        private Plane _planoDeArraste;
        private Vector3 _offsetCaminhoMouse;
        private bool _estaSendoArrastada = false;
        private bool _estaVisivelEEditavel = true;

        // ==========================================
        // NOVO ESTADO: A Porta de Mão Única
        // ==========================================
        private bool _entrouNoPallet = false;

        private void Update()
        {
            if (!_estaVisivelEEditavel) return;
            if (Mouse.current == null || cameraPrincipal == null) return;

            Vector2 posicaoMouseTela = Mouse.current.position.ReadValue();

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                TentarPegarCaixa(posicaoMouseTela);
            }

            if (_estaSendoArrastada && Mouse.current.leftButton.isPressed)
            {
                ArrastarCaixa(posicaoMouseTela);
            }

            if (_estaSendoArrastada && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                SoltarCaixa();
            }

            if (_estaSendoArrastada && Keyboard.current != null)
            {
                if (Keyboard.current.deleteKey.wasPressedThisFrame || Keyboard.current.backspaceKey.wasPressedThisFrame)
                {
                    DeletarCaixa();
                }
                if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    GirarCaixa();
                }
            }
        }

        private void GirarCaixa()
        {
            double temp = dadosCaixa.Largura;
            dadosCaixa.Largura = dadosCaixa.Comprimento;
            dadosCaixa.Comprimento = temp;

            if (dadosCaixa.Orientacao == "horizontal")
            {
                dadosCaixa.Orientacao = "vertical";
                transform.localEulerAngles = new Vector3(0, 90f, 0);
            }
            else
            {
                dadosCaixa.Orientacao = "horizontal";
                transform.localEulerAngles = new Vector3(0, 0f, 0);
            }

            Debug.Log($"[Caixa {dadosCaixa.Id}] Girou!");
            AtualizarDadosMatematicos();
        }

        private void DeletarCaixa()
        {
            AoSolicitarRemocao?.Invoke(this);
        }

        private void TentarPegarCaixa(Vector2 mousePos)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Ray raio = cameraPrincipal.ScreenPointToRay(mousePos);

            if (Physics.Raycast(raio, out RaycastHit hit))
            {
                if (hit.transform == this.transform)
                {
                    _estaSendoArrastada = true;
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
                Vector3 alvoDesejado = raio.GetPoint(distancia) + _offsetCaminhoMouse;

                // 1. Checa se cruzou a fronteira neste frame
                VerificarSeEntrouNoPallet();

                // 2. Move com a jaula (que pode estar ligada ou desligada)
                MoverComJaulaDinamica(alvoDesejado.x, true);
                MoverComJaulaDinamica(alvoDesejado.z, false);

                AtualizarDadosMatematicos();
            }
        }

        private void VerificarSeEntrouNoPallet()
        {
            // Se já entrou antes ou não tem pallet, ignora
            if (_entrouNoPallet || palletCollider == null) return;

            BoxCollider meuColisor = GetComponent<BoxCollider>();
            float minhaLargura = meuColisor.bounds.size.x;
            float meuComprimento = meuColisor.bounds.size.z;

            Bounds limitesPallet = palletCollider.bounds;

            // Calcula as bordas matemáticas exatas do pallet
            float palletMinX = limitesPallet.min.x + (minhaLargura / 2f);
            float palletMaxX = limitesPallet.max.x - (minhaLargura / 2f);
            float palletMinZ = limitesPallet.min.z + (meuComprimento / 2f);
            float palletMaxZ = limitesPallet.max.z - (meuComprimento / 2f);

            // Se a posição da caixa estiver 100% dentro das bordas, a jaula é ativada!
            if (transform.position.x >= palletMinX && transform.position.x <= palletMaxX &&
                transform.position.z >= palletMinZ && transform.position.z <= palletMaxZ)
            {
                _entrouNoPallet = true;
                Debug.Log($"[Caixa {dadosCaixa.Id}] Cruzou a fronteira! Jaula ativada.");
            }
        }

        private void MoverComJaulaDinamica(float destinoDesejado, bool movendoEixoX)
        {
            if (palletCollider == null || todasAsCaixasNoSistema == null) return;

            BoxCollider meuColisor = GetComponent<BoxCollider>();
            Bounds meusLimites = meuColisor.bounds;
            float minhaLargura = meusLimites.size.x;
            float meuComprimento = meusLimites.size.z;

            Bounds limitesPallet = palletCollider.bounds;

            // ==========================================
            // A CONDIÇÃO: Limites infinitos se estiver de fora
            // ==========================================
            float limiteMin = -Mathf.Infinity;
            float limiteMax = Mathf.Infinity;

            if (_entrouNoPallet)
            {
                limiteMin = movendoEixoX ? limitesPallet.min.x + (minhaLargura / 2f) : limitesPallet.min.z + (meuComprimento / 2f);
                limiteMax = movendoEixoX ? limitesPallet.max.x - (minhaLargura / 2f) : limitesPallet.max.z - (meuComprimento / 2f);
            }

            float tolerancia = 0.005f;

            foreach (BoxInteractable outraCaixa in todasAsCaixasNoSistema)
            {
                if (outraCaixa == this || outraCaixa == null) continue;
                if (outraCaixa.dadosCaixa == null || dadosCaixa == null) continue;
                if (outraCaixa.dadosCaixa.LastroIndex != dadosCaixa.LastroIndex) continue;

                Bounds outroBounds = outraCaixa.GetComponent<BoxCollider>().bounds;

                if (Mathf.Abs(meusLimites.center.y - outroBounds.center.y) > 0.05f) continue;

                if (movendoEixoX)
                {
                    bool alinhadosNoZ = (meusLimites.max.z > outroBounds.min.z + tolerancia) &&
                                        (meusLimites.min.z < outroBounds.max.z - tolerancia);

                    if (alinhadosNoZ)
                    {
                        if (outroBounds.center.x > transform.position.x)
                        {
                            float paredeDireita = outroBounds.min.x - (minhaLargura / 2f);
                            if (paredeDireita < limiteMax) limiteMax = paredeDireita;
                        }
                        else
                        {
                            float paredeEsquerda = outroBounds.max.x + (minhaLargura / 2f);
                            if (paredeEsquerda > limiteMin) limiteMin = paredeEsquerda;
                        }
                    }
                }
                else
                {
                    bool alinhadosNoX = (meusLimites.max.x > outroBounds.min.x + tolerancia) &&
                                        (meusLimites.min.x < outroBounds.max.x - tolerancia);

                    if (alinhadosNoX)
                    {
                        if (outroBounds.center.z > transform.position.z)
                        {
                            float paredeFrente = outroBounds.min.z - (meuComprimento / 2f);
                            if (paredeFrente < limiteMax) limiteMax = paredeFrente;
                        }
                        else
                        {
                            float paredeTras = outroBounds.max.z + (meuComprimento / 2f);
                            if (paredeTras > limiteMin) limiteMin = paredeTras;
                        }
                    }
                }
            }

            float posicaoAtual = movendoEixoX ? transform.position.x : transform.position.z;
            if (limiteMin > limiteMax) { limiteMin = limiteMax = posicaoAtual; }

            float posicaoTravada = Mathf.Clamp(destinoDesejado, limiteMin, limiteMax);

            if (movendoEixoX)
                transform.position = new Vector3(posicaoTravada, transform.position.y, transform.position.z);
            else
                transform.position = new Vector3(transform.position.x, transform.position.y, posicaoTravada);
        }

        private void SoltarCaixa()
        {
            _estaSendoArrastada = false;
            AtualizarDadosMatematicos();
            Debug.Log($"[Caixa {dadosCaixa.Id}] Solta em: X={dadosCaixa.X}mm, Y={dadosCaixa.Y}mm");
        }

        private void AtualizarDadosMatematicos()
        {
            // ==========================================
            // CORREÇÃO DO BOUNDS.SIZE (Morte das distorções de escala)
            // ==========================================
            float metadeLargura = UnitConverter.MmToUnity((float)dadosCaixa.Largura) / 2f;
            float metadeComprimento = UnitConverter.MmToUnity((float)dadosCaixa.Comprimento) / 2f;

            if (pontoZeroPallet != null)
            {
                // ==========================================
                // MAGIA VETORIAL: IGNORA A ROTAÇÃO DO PALETE
                // ==========================================
                Vector3 eixoRight = pontoZeroPallet.right.normalized;
                Vector3 eixoForward = pontoZeroPallet.forward.normalized;
                Vector3 vetorDistancia = transform.position - pontoZeroPallet.position;

                float distanciaXLocal = Vector3.Dot(vetorDistancia, eixoRight);
                float distanciaZLocal = Vector3.Dot(vetorDistancia, eixoForward);

                float xParaCerebro = distanciaXLocal - metadeLargura;
                float zParaCerebro = distanciaZLocal - metadeComprimento;

                dadosCaixa.X = System.Math.Round(UnitConverter.UnityToMm(xParaCerebro), 1);
                dadosCaixa.Y = System.Math.Round(UnitConverter.UnityToMm(zParaCerebro), 1);
            }
            else if (palletCollider != null)
            {
                Bounds limitesPallet = palletCollider.bounds;
                float limiteMinX = limitesPallet.min.x + metadeLargura;
                float limiteMinZ = limitesPallet.min.z + metadeComprimento;

                float xParaCerebro = transform.position.x - limiteMinX;
                float zParaCerebro = transform.position.z - limiteMinZ;

                dadosCaixa.X = System.Math.Round(UnitConverter.UnityToMm(xParaCerebro), 1);
                dadosCaixa.Y = System.Math.Round(UnitConverter.UnityToMm(zParaCerebro), 1);
            }
        }

        // ==========================================
        // A FUNÇÃO PERDIDA
        // ==========================================
        public void DefinirVisibilidadeParaEdicao(bool visivel)
        {
            _estaVisivelEEditavel = visivel;
            gameObject.SetActive(visivel);
        }
    }
}