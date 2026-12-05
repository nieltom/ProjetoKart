using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Distribui fileiras de Caixas de Itens (Item Boxes) estrategicamente
/// pela pista ao longo dos Waypoints, criando automaticamente os modelos 3D brilhantes.
/// </summary>
public class ItemBoxSpawner : MonoBehaviour
{
    [Tooltip("Indices dos waypoints onde as fileiras de caixas serao criadas.")]
    [SerializeField] private int[] waypointsComCaixas = new int[] { 8, 26, 44 };
    [Tooltip("Quantas caixas lado a lado em cada ponto.")]
    [SerializeField] private int caixasPorFileira = 3;
    [Tooltip("Espacamento lateral entre as caixas.")]
    [SerializeField] private float espacamentoLateral = 2.8f;
    [Tooltip("Altura da caixa em relacao ao asfalto.")]
    [SerializeField] private float alturaCaixa = 0.85f;

    private void Start()
    {
        GerarCaixasNaPista();
    }

    public void GerarCaixasNaPista()
    {
        Transform paiWp = null;
        GameObject wpObj = GameObject.Find("Waypoints");
        if (wpObj != null) paiWp = wpObj.transform;

        if (paiWp == null || paiWp.childCount == 0) return;

        int totalWp = paiWp.childCount;
        Material matCaixa = CriarMaterialCaixaItem();

        foreach (int idx in waypointsComCaixas)
        {
            if (idx >= totalWp) continue;
            Transform wp = paiWp.GetChild(idx);

            float inicioLateral = -((caixasPorFileira - 1) * espacamentoLateral) * 0.5f;

            for (int i = 0; i < caixasPorFileira; i++)
            {
                float offset = inicioLateral + i * espacamentoLateral;
                Vector3 pos = wp.position + wp.right * offset + Vector3.up * alturaCaixa;

                CriarInstanciaCaixa(pos, matCaixa);
            }
        }
    }

    private void CriarInstanciaCaixa(Vector3 posicao, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "CaixaItem_Instancia";
        go.transform.SetParent(transform);
        go.transform.position = posicao;
        go.transform.localScale = Vector3.one * 1.35f;

        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;

        BoxCollider bc = go.GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;

        go.AddComponent<CaixaItem>();
    }

    private Material CriarMaterialCaixaItem()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = new Color(1f, 0.75f, 0.1f, 0.85f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.1f) * 1.2f);
        }
        return mat;
    }
}
