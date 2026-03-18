using UnityEngine;
using System.Collections.Generic;

namespace RoboPaletizadorUnity
{
    public class BoxSpawner : MonoBehaviour
    {
        [Header("Configuração")]
        [Tooltip("Arraste aqui o mesmo asset ProjectConfig. Se nulo, usa o fallback abaixo.")]
        public ProjectConfig config;

        [Header("Configurações Físicas (mm) — Fallback")]
        [Tooltip("Ponto de referência para o posicionamento das caixas (pode ser o centro do pallet)")]
        public Transform pontoZeroPallet;

        [Header("Configurações Visuais")]
        public GameObject prefabCaixa;

        public Transform palletTransform;

        public GameObject SpawnBox(BoxData dadosCaixa, int lastroIndex = 0)
        {
            if (prefabCaixa == null)
            {
                Debug.LogError("[Spawner] Você esqueceu de arrastar o Prefab da Caixa no Inspector.");
                return null;
            }

            GameObject novaCaixa = Instantiate(prefabCaixa);
            novaCaixa.name = $"Caixa_{dadosCaixa.Id}";
            novaCaixa.transform.SetParent(palletTransform);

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

            // ==========================================
            // A SUA LÓGICA DE POSIÇÃO (Limpa e Direta)
            // ==========================================
            float posLocalX = UnitConverter.MmToUnity(dadosCaixa.X) + (escalaReal.x / 2f);
            float posLocalZ = UnitConverter.MmToUnity(dadosCaixa.Y) + (escalaReal.z / 2f);
            
            // Y local: base zero. Multiplicamos pelo lastro para empilhar camadas no futuro!
            float posLocalY = lastroIndex * escalaReal.y; 

            if (pontoZeroPallet != null)
            {
                novaCaixa.transform.SetParent(pontoZeroPallet);
                novaCaixa.transform.localPosition = new Vector3(posLocalX, posLocalY, posLocalZ);
            }
            else
            {
                novaCaixa.transform.position = new Vector3(posLocalX, posLocalY, posLocalZ);
            }

            // ==========================================
            // ADICIONANDO O SCRIPT E CURANDO O ERRO DO MOUSE
            // ==========================================
            BoxInteractable interactable = novaCaixa.GetComponent<BoxInteractable>();
            if (interactable == null)
            {
                interactable = novaCaixa.AddComponent<BoxInteractable>();
            }

            interactable.dadosCaixa = dadosCaixa; 
            
            // INJETANDO A CÂMERA (Isso resolve o erro da linha 108!)
            interactable.cameraPrincipal = Camera.main;

            // INJETANDO O PALLET (Para as paredes invisíveis do mouse)
            GameObject objetoPallet = GameObject.Find("PalletParent");
            if (objetoPallet != null)
            {
                interactable.palletCollider = objetoPallet.GetComponent<BoxCollider>();
            }

            return novaCaixa;
        }
    }
}