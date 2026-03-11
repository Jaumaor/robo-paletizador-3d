using UnityEngine;

public class BoxConverter : MonoBehaviour
{
    [HideInInspector] // Esconde no Inspector para não confundir, já que o Spawner que controla isso agora
    public Vector3 tamanhoDesejado;

    // Removemos o Update() para economizar memória do PC. 
    // Agora o Spawner chama essa função na marra na hora exata do parto da caixa.
    public void AjustarEscalaEPosicao(Vector3 novoTamanho)
    {
        tamanhoDesejado = novoTamanho;

        if (transform.childCount == 0) return;

        Transform visual = transform.GetChild(0);
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        if (renderer == null) return;

        // 1. Reset para medição
        visual.localScale = Vector3.one;
        
        // 2. Pegamos o tamanho real do Mesh original
        Vector3 tamanhoOriginal = renderer.localBounds.size;
        Vector3 centroOriginal = renderer.localBounds.center;

        // 3. O Pulo do Gato (Mantido o código excelente dela):
        float offsetParaBase = (tamanhoOriginal.y / 2f) - centroOriginal.y;
        visual.localPosition = new Vector3(0, offsetParaBase, 0);

        // 4. Aplicamos a escala no PAI. 
        transform.localScale = new Vector3(
            tamanhoDesejado.x / tamanhoOriginal.x,
            tamanhoDesejado.y / tamanhoOriginal.y,
            tamanhoDesejado.z / tamanhoOriginal.z
        );

        // ==========================================
        // 5. O SEGREDO DA FÍSICA (NOVIDADE)
        // ==========================================
        // Como o modelo visual subiu, a caixa de física precisa subir junto,
        // senão o mouse clica no vento e o simulador quebra.
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.center = new Vector3(0, offsetParaBase, 0);
            col.size = tamanhoOriginal; // A escala do PAI já vai multiplicar esse tamanho automaticamente!
        }
    }
}