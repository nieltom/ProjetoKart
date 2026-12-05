using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerenciador de Object Pooling para Power-Ups (Zero Garbage Collection durante a corrida).
/// Auto-instancia-se se nao estiver na cena e gera modelos 3D e efeitos procedurais.
/// </summary>
public class ItemPoolManager : MonoBehaviour
{
    private static ItemPoolManager instancia;
    public static ItemPoolManager Instancia
    {
        get
        {
            if (instancia == null)
            {
                instancia = FindFirstObjectByType<ItemPoolManager>();
                if (instancia == null)
                {
                    GameObject go = new GameObject("ItemPoolManager");
                    instancia = go.AddComponent<ItemPoolManager>();
                }
            }
            return instancia;
        }
    }

    [Header("Tamanhos das Pools")]
    [SerializeField] private int tamanhoPoolProjeteis = 14;
    [SerializeField] private int tamanhoPoolBananas = 12;
    [SerializeField] private int tamanhoPoolBombas = 8;

    private readonly List<ItemProjetil> poolProjeteis = new List<ItemProjetil>();
    private readonly List<ItemBanana> poolBananas = new List<ItemBanana>();
    private readonly List<ItemBomba> poolBombas = new List<ItemBomba>();

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;

        CriarPools();
    }

    private void CriarPools()
    {
        // 1. Projeteis
        for (int i = 0; i < tamanhoPoolProjeteis; i++)
        {
            GameObject obj = CriarObjetoProjetilVisual("Projetil_" + i);
            obj.transform.SetParent(transform);
            ItemProjetil proj = obj.AddComponent<ItemProjetil>();
            obj.SetActive(false);
            poolProjeteis.Add(proj);
        }

        // 2. Bananas
        for (int i = 0; i < tamanhoPoolBananas; i++)
        {
            GameObject obj = CriarObjetoBananaVisual("Banana_" + i);
            obj.transform.SetParent(transform);
            ItemBanana banana = obj.AddComponent<ItemBanana>();
            obj.SetActive(false);
            poolBananas.Add(banana);
        }

        // 3. Bombas
        for (int i = 0; i < tamanhoPoolBombas; i++)
        {
            GameObject obj = CriarObjetoBombaVisual("Bomba_" + i);
            obj.transform.SetParent(transform);
            ItemBomba bomba = obj.AddComponent<ItemBomba>();
            obj.SetActive(false);
            poolBombas.Add(bomba);
        }
    }

    public ItemProjetil ObterProjetil()
    {
        foreach (var p in poolProjeteis)
            if (p != null && !p.gameObject.activeInHierarchy) return p;

        GameObject obj = CriarObjetoProjetilVisual("Projetil_Extra");
        obj.transform.SetParent(transform);
        ItemProjetil novo = obj.AddComponent<ItemProjetil>();
        novo.gameObject.SetActive(false);
        poolProjeteis.Add(novo);
        return novo;
    }

    public ItemBanana ObterBanana()
    {
        foreach (var b in poolBananas)
            if (b != null && !b.gameObject.activeInHierarchy) return b;

        GameObject obj = CriarObjetoBananaVisual("Banana_Extra");
        obj.transform.SetParent(transform);
        ItemBanana novo = obj.AddComponent<ItemBanana>();
        novo.gameObject.SetActive(false);
        poolBananas.Add(novo);
        return novo;
    }

    public ItemBomba ObterBomba()
    {
        foreach (var b in poolBombas)
            if (b != null && !b.gameObject.activeInHierarchy) return b;

        GameObject obj = CriarObjetoBombaVisual("Bomba_Extra");
        obj.transform.SetParent(transform);
        ItemBomba novo = obj.AddComponent<ItemBomba>();
        novo.gameObject.SetActive(false);
        poolBombas.Add(novo);
        return novo;
    }

    // ---------- Modelos 3D Procedurais Arcade ----------

    private GameObject CriarObjetoProjetilVisual(string nome)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = nome;
        go.transform.localScale = new Vector3(1.1f, 0.8f, 1.4f);
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = new Color(0.1f, 0.85f, 0.2f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private GameObject CriarObjetoBananaVisual(string nome)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nome;
        go.transform.localScale = new Vector3(0.7f, 0.4f, 0.7f);
        go.transform.rotation = Quaternion.Euler(20f, 0f, 10f);
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = new Color(1f, 0.9f, 0.1f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private GameObject CriarObjetoBombaVisual(string nome)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = nome;
        go.transform.localScale = Vector3.one * 1.3f;
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = new Color(0.12f, 0.12f, 0.15f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}
