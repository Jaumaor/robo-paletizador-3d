using UnityEngine;

namespace RoboPaletizadorUnity
{
    public class BoxSpawner : MonoBehaviour
    {
        [Header("Configuração")]
        [Tooltip("Arraste aqui o mesmo asset ProjectConfig. Se nulo, usa o fallback abaixo.")]
        public ProjectConfig config;

        [Header("Referências Obrigatórias")]
        [Tooltip("Ponto de referência exato para o posicionamento das caixas (o MarcoZero)")]
        public Transform pontoZeroPallet;

        [Tooltip("Transform raiz do pallet (para hierarquia)")]
        public Transform palletTransform;

        [Header("Configurações Visuais")]
        public GameObject prefabCaixa;

        [Header("Debug de Alinhamento")]
        [Tooltip("Mostra linhas e logs para validar se a base da caixa está no topo do pallet.")]
        public bool debugAlinhamentoAltura = false;

        // Em vez de usar Find() toda hora, fazemos o cache do colisor
        private BoxCollider _palletColliderCache;

        private void Awake()
        {
            TentarCachearColisorDoPallet();
        }

        public GameObject SpawnBox(BoxData dadosCaixa, int lastroIndex = 0)
        {
            // 1. Validações Críticas (Fail Fast)
            if (prefabCaixa == null || pontoZeroPallet == null || palletTransform == null)
            {
                Debug.LogError("[Spawner] Referências ausentes! Verifique Prefab, MarcoZero e PalletTransform no Inspector.");
                return null;
            }

            if (_palletColliderCache == null)
            {
                TentarCachearColisorDoPallet();
            }

            // 2. Instanciação e Hierarquia
            GameObject novaCaixa = Instantiate(prefabCaixa, palletTransform);
            novaCaixa.name = $"Caixa_{dadosCaixa.Id}";

            // 3. Cálculo de Escala
            Vector3 escalaReal = UnitConverter.ObterEscalaUnity(dadosCaixa.Largura, dadosCaixa.Altura, dadosCaixa.Comprimento);

            BoxConverter ajustador = novaCaixa.GetComponent<BoxConverter>();
            if (ajustador != null)
            {
                ajustador.AjustarEscalaEPosicao(escalaReal);
            }
            else
            {
                novaCaixa.transform.localScale = escalaReal;
            }

            // 4. Cálculo de Posição (Otimizado e Seguro)
            float posX = UnitConverter.MmToUnity(dadosCaixa.X) + (escalaReal.x / 2f);
            float posZ = UnitConverter.MmToUnity(dadosCaixa.Y) + (escalaReal.z / 2f);
            float posY = 0f;

            Vector3 posicaoLocalDesejada = new Vector3(posX, posY, posZ);

            // Projeta o offset local em mundo ignorando escala herdada da hierarquia.
            Vector3 posicaoMundo = CalcularPosicaoMundoIgnorandoEscala(pontoZeroPallet, posicaoLocalDesejada);

            // O eixo Y é alinhado pela base real do BoxCollider, não pela altura teórica.
            float centroYCaixa = CalcularCentroYAlinhadoPelaBaseReal(novaCaixa, lastroIndex, posicaoMundo.y);
            posicaoMundo.y = centroYCaixa;

            novaCaixa.transform.position = posicaoMundo;

            if (debugAlinhamentoAltura)
            {
                DesenharDebugAlinhamentoAltura(posicaoMundo, escalaReal.y, dadosCaixa.Id, lastroIndex);
            }

            // 5. Injeção de Dependências
            BoxInteractable interactable = novaCaixa.GetComponent<BoxInteractable>();
            if (interactable == null)
            {
                interactable = novaCaixa.AddComponent<BoxInteractable>();
            }

            interactable.dadosCaixa = dadosCaixa;
            interactable.cameraPrincipal = Camera.main;
            interactable.palletCollider = _palletColliderCache;
            interactable.pontoZeroPallet = pontoZeroPallet;

            return novaCaixa;
        }

        private void TentarCachearColisorDoPallet()
        {
            if (palletTransform != null)
            {
                _palletColliderCache = palletTransform.GetComponentInParent<BoxCollider>();
            }
        }

        public void InvalidarCacheColisor()
        {
            _palletColliderCache = null;
        }

        private static Vector3 CalcularPosicaoMundoIgnorandoEscala(Transform referencia, Vector3 offsetLocal)
        {
            Vector3 eixoRight = referencia.right.normalized;
            Vector3 eixoUp = referencia.up.normalized;
            Vector3 eixoForward = referencia.forward.normalized;

            return referencia.position +
                   (eixoRight * offsetLocal.x) +
                   (eixoUp * offsetLocal.y) +
                   (eixoForward * offsetLocal.z);
        }

        private float CalcularCentroYAlinhadoPelaBaseReal(GameObject caixa, int lastroIndex, float fallbackY)
        {
            if (_palletColliderCache == null)
            {
                return fallbackY;
            }

            BoxCollider caixaCollider = caixa.GetComponent<BoxCollider>();
            if (caixaCollider == null)
            {
                return fallbackY;
            }

            float topoDoPalletY = _palletColliderCache.bounds.max.y;
            float alturaRealCaixa = caixaCollider.bounds.size.y;
            float offsetCentroParaBase = caixa.transform.position.y - caixaCollider.bounds.min.y;

            float baseAlvoY = topoDoPalletY + (lastroIndex * alturaRealCaixa);
            return baseAlvoY + offsetCentroParaBase;
        }

        private void DesenharDebugAlinhamentoAltura(Vector3 centroCaixa, float alturaCaixa, int caixaId, int lastroIndex)
        {
            if (_palletColliderCache == null)
            {
                return;
            }

            Bounds boundsPallet = _palletColliderCache.bounds;
            float topoPalletY = boundsPallet.max.y;
            float baseCaixaY = centroCaixa.y - (alturaCaixa / 2f);
            float deltaY = baseCaixaY - topoPalletY;

            Vector3 inicioTopo = new Vector3(boundsPallet.min.x, topoPalletY, boundsPallet.center.z);
            Vector3 fimTopo = new Vector3(boundsPallet.max.x, topoPalletY, boundsPallet.center.z);

            Vector3 linhaBaseA = new Vector3(centroCaixa.x - 0.15f, baseCaixaY, centroCaixa.z);
            Vector3 linhaBaseB = new Vector3(centroCaixa.x + 0.15f, baseCaixaY, centroCaixa.z);

            Vector3 marcadorTopo = new Vector3(centroCaixa.x, topoPalletY, centroCaixa.z);
            Vector3 marcadorBase = new Vector3(centroCaixa.x, baseCaixaY, centroCaixa.z);

            Debug.DrawLine(inicioTopo, fimTopo, Color.green, 4f);
            Debug.DrawLine(linhaBaseA, linhaBaseB, Color.yellow, 4f);
            Debug.DrawLine(marcadorTopo, marcadorBase, Color.red, 4f);

            Debug.Log($"[Spawner Debug] Caixa {caixaId} | Lastro {lastroIndex} | Pallet Y={palletTransform.position.y:F4} | topoPalletY={topoPalletY:F4} | baseCaixaY={baseCaixaY:F4} | delta={deltaY:F4}m ({UnitConverter.UnityToMm(deltaY):F1}mm)");
        }
    }
}