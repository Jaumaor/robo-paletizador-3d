using UnityEngine;

[ExecuteInEditMode]
public class PaletizadoraBox : MonoBehaviour
{
    public Vector3 tamanhoDesejado = new Vector3(0.29f, 0.17f, 0.19f);

    void Update()
    {
        AjustarEscalaEPosicao();
    }

    void AjustarEscalaEPosicao()
    {
        if (transform.childCount == 0) return;

        Transform visual = transform.GetChild(0);
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        if (renderer == null) return;

        // 1. Reset para medição
        visual.localScale = Vector3.one;
        
        // 2. Pegamos o tamanho real do Mesh original
        Vector3 tamanhoOriginal = renderer.localBounds.size;
        Vector3 centroOriginal = renderer.localBounds.center;

        // Debug.Log(tamanhoOriginal);
        // Debug.Log(centroOriginal);
        // 3. O Pulo do Gato: Posicionamos o visual para que a base dele 
        // esteja SEMPRE no Y=0 do objeto Pai.
        // Isso anula o pivot central do modelo 3D.
        float offsetParaBase = (tamanhoOriginal.y / 2f) - centroOriginal.y;
        visual.localPosition = new Vector3(0, offsetParaBase, 0);

        // 4. Aplicamos a escala no PAI. 
        // Como o pé da caixa está no "zero" do pai, ela só crescerá para cima.
        transform.localScale = new Vector3(
            tamanhoDesejado.x / tamanhoOriginal.x,
            tamanhoDesejado.y / tamanhoOriginal.y,
            tamanhoDesejado.z / tamanhoOriginal.z
        );
    }
}