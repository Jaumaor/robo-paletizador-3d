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
        [Tooltip("Altura física da caixa no mundo 3D (Eixo Y). Usado apenas se config for nulo.")]

        public Transform pontoZeroPallet; // Ponto de referência para o posicionamento das caixas (pode ser o centro do pallet)
        public float alturaRealDaCaixaMm = 300f;

        public GameObject SpawnBox(BoxData dadosCaixa, int lastroIndex = 0)
        {
            // Lê a altura do config se disponível
            float alturaMm = config != null ? config.alturaDaCaixa : alturaRealDaCaixaMm;
            // 1. Cria a primitiva da Unity (por enquanto um Cubo puro para Grayboxing)
            GameObject novaCaixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            novaCaixa.name = $"Caixa_{dadosCaixa.Id}";

            // 2. Aplica a Escala (Convertendo mm para metros)
            Vector3 escalaReal = UnitConverter.ObterEscalaUnity(dadosCaixa.Largura, alturaMm, dadosCaixa.Altura);
            novaCaixa.transform.localScale = escalaReal;

            // 3. Corrige o Posicionamento X e Z (Locais em relação à quina do Pallet)
            float posLocalX = UnitConverter.MmToUnity(dadosCaixa.X) + (escalaReal.x / 2f);
            float posLocalZ = UnitConverter.MmToUnity(dadosCaixa.Y) + (escalaReal.z / 2f);

            // ==========================================
            // A MÁGICA DO EIXO Y (ALTURA PERFEITA)
            // ==========================================
            GameObject objetoPallet = GameObject.Find("Pallet");
            float topoDoPalletGlobalY = 0f;

            if (objetoPallet != null)
            {
                // Lê o pixel mais alto do modelo 3D do pallet no mundo real
                topoDoPalletGlobalY = objetoPallet.GetComponent<BoxCollider>().bounds.max.y;
            }

            // O Y perfeito = Topo do Pallet + Metade da Altura da Caixa + Altura dos lastros abaixo dela
            float posGlobalY = topoDoPalletGlobalY + (escalaReal.y / 2f) + (lastroIndex * escalaReal.y);

            // 4. Aplica os Posições
            if (pontoZeroPallet != null)
            {
                novaCaixa.transform.SetParent(pontoZeroPallet);

                // Primeiro aplicamos as coordenadas X e Z no universo Local (relativo ao pallet)
                novaCaixa.transform.localPosition = new Vector3(posLocalX, 0, posLocalZ);

                // Depois forçamos o Y no universo Global para garantir que não vai afundar nem flutuar
                novaCaixa.transform.position = new Vector3(novaCaixa.transform.position.x, posGlobalY, novaCaixa.transform.position.z);
            }
            else
            {
                // Se não houver parente, joga tudo pro universo Global
                novaCaixa.transform.position = new Vector3(posLocalX, posGlobalY, posLocalZ);
            }

            // 5. Grayboxing: Dá uma cor diferente dependendo do lastro
            novaCaixa.GetComponent<Renderer>().material.color = Color.Lerp(Color.yellow, Color.red, lastroIndex * 0.2f);

            // 6. Adiciona o script de interação na caixa recém-nascida
            BoxInteractable interactable = novaCaixa.AddComponent<BoxInteractable>();
            interactable.dadosCaixa = dadosCaixa; // Vincula os dados matemáticos à caixa física

            return novaCaixa;
        }
    }
}