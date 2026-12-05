using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimapa 2D gerado proceduralmente a partir dos waypoints da pista.
/// Exibe a posicao de todos os karts e destaca o jogador.
/// </summary>
public class Minimap : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private RaceManager gerente;
    [Tooltip("Tamanho do quadrado do minimapa em pixels na tela.")]
    [SerializeField] private float tamanhoMapa = 160f;
    [Tooltip("Margem da borda inferior direita da tela.")]
    [SerializeField] private float margem = 20f;

    // Nós de pista calculados dos waypoints
    private Vector2[] pontosNormalizados;
    private Vector2 minBounds;
    private Vector2 maxBounds;

    // UI
    private RawImage imagemFundo;
    private Texture2D texturaMapa;
    private readonly List<Image> iconeKarts = new List<Image>();

    private void Start()
    {
        if (gerente == null) gerente = FindFirstObjectByType<RaceManager>();
        CarregarWaypoints();
        CriarUI();
    }

    private void CarregarWaypoints()
    {
        GameObject wpObj = GameObject.Find("Waypoints");
        if (wpObj == null) return;

        int count = wpObj.transform.childCount;
        if (count == 0) return;

        Vector3[] posicoes = new Vector3[count];
        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        for (int i = 0; i < count; i++)
        {
            posicoes[i] = wpObj.transform.GetChild(i).position;
            if (posicoes[i].x < minX) minX = posicoes[i].x;
            if (posicoes[i].x > maxX) maxX = posicoes[i].x;
            if (posicoes[i].z < minZ) minZ = posicoes[i].z;
            if (posicoes[i].z > maxZ) maxZ = posicoes[i].z;
        }

        minBounds = new Vector2(minX, minZ);
        maxBounds = new Vector2(maxX, maxZ);

        pontosNormalizados = new Vector2[count];
        Vector2 tamanho = maxBounds - minBounds;
        for (int i = 0; i < count; i++)
        {
            pontosNormalizados[i] = new Vector2(
                tamanho.x > 0 ? (posicoes[i].x - minBounds.x) / tamanho.x : 0.5f,
                tamanho.y > 0 ? (posicoes[i].z - minBounds.y) / tamanho.y : 0.5f
            );
        }

        DesenharTexturaMapa();
    }

    private void DesenharTexturaMapa()
    {
        int res = 128;
        texturaMapa = new Texture2D(res, res, TextureFormat.RGBA32, false);

        // Fundo escuro semitransparente
        Color fundo = new Color(0.08f, 0.08f, 0.12f, 0.82f);
        Color[] pixels = new Color[res * res];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fundo;

        if (pontosNormalizados != null && pontosNormalizados.Length > 1)
        {
            Color corPista = new Color(0.5f, 0.5f, 0.55f, 1f);
            for (int i = 0; i < pontosNormalizados.Length; i++)
            {
                int j = (i + 1) % pontosNormalizados.Length;
                DesenharLinha(pixels, res, pontosNormalizados[i], pontosNormalizados[j], corPista, 3);
            }
        }

        texturaMapa.SetPixels(pixels);
        texturaMapa.Apply();
    }

    private static void DesenharLinha(Color[] pixels, int res, Vector2 a, Vector2 b, Color cor, int espessura)
    {
        int ax = Mathf.RoundToInt(a.x * (res - 1));
        int ay = Mathf.RoundToInt(a.y * (res - 1));
        int bx = Mathf.RoundToInt(b.x * (res - 1));
        int by = Mathf.RoundToInt(b.y * (res - 1));

        int dx = Mathf.Abs(bx - ax), sx = ax < bx ? 1 : -1;
        int dy = -Mathf.Abs(by - ay), sy = ay < by ? 1 : -1;
        int err = dx + dy;

        int cx = ax, cy = ay;
        for (int iter = 0; iter < 2000; iter++)
        {
            for (int ex = -espessura / 2; ex <= espessura / 2; ex++)
                for (int ey = -espessura / 2; ey <= espessura / 2; ey++)
                {
                    int px = Mathf.Clamp(cx + ex, 0, res - 1);
                    int py = Mathf.Clamp(cy + ey, 0, res - 1);
                    pixels[py * res + px] = cor;
                }

            if (cx == bx && cy == by) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; cx += sx; }
            if (e2 <= dx) { err += dx; cy += sy; }
        }
    }

    private void CriarUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Container do mapa
        GameObject container = new GameObject("Minimap");
        container.transform.SetParent(canvas.transform, false);
        RectTransform rtContainer = container.AddComponent<RectTransform>();
        rtContainer.anchorMin = new Vector2(1f, 0f);
        rtContainer.anchorMax = new Vector2(1f, 0f);
        rtContainer.pivot = new Vector2(1f, 0f);
        rtContainer.anchoredPosition = new Vector2(-margem, margem + 70f); // acima do velocimetro
        rtContainer.sizeDelta = new Vector2(tamanhoMapa, tamanhoMapa);

        // Fundo / imagem da pista
        GameObject imgObj = new GameObject("MapaTextura");
        imgObj.transform.SetParent(container.transform, false);
        imagemFundo = imgObj.AddComponent<RawImage>();
        imagemFundo.texture = texturaMapa;
        RectTransform rtImg = imagemFundo.rectTransform;
        rtImg.anchorMin = Vector2.zero;
        rtImg.anchorMax = Vector2.one;
        rtImg.sizeDelta = Vector2.zero;
        rtImg.anchoredPosition = Vector2.zero;

        // Bordinha branca
        Outline borda = container.AddComponent<Outline>();
        borda.effectColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
        borda.effectDistance = new Vector2(1.5f, -1.5f);

        // Ícones dos karts
        if (gerente != null)
        {
            foreach (var c in gerente.Classificacao)
            {
                bool ehJogador = c.ehJogador;
                GameObject iconeObj = new GameObject("Icone_" + c.nome);
                iconeObj.transform.SetParent(container.transform, false);
                Image img = iconeObj.AddComponent<Image>();
                img.color = ehJogador ? Color.red : new Color(0.3f, 0.9f, 1f);
                RectTransform rt = img.rectTransform;
                rt.sizeDelta = new Vector2(ehJogador ? 10f : 7f, ehJogador ? 10f : 7f);
                iconeKarts.Add(img);
            }
        }
    }

    private void Update()
    {
        if (gerente == null || imagemFundo == null) return;

        Vector2 intervalo = maxBounds - minBounds;
        if (intervalo.sqrMagnitude < 0.001f) return;

        int idx = 0;
        foreach (var c in gerente.Classificacao)
        {
            if (idx >= iconeKarts.Count) break;

            Vector3 pos = c.corpo.position;
            float nx = intervalo.x > 0 ? (pos.x - minBounds.x) / intervalo.x : 0.5f;
            float ny = intervalo.y > 0 ? (pos.z - minBounds.y) / intervalo.y : 0.5f;

            RectTransform rt = iconeKarts[idx].rectTransform;
            // Posicao dentro do container: de (-tamanho/2, -tamanho/2) ate (tamanho/2, tamanho/2)
            rt.anchorMin = new Vector2(nx, ny);
            rt.anchorMax = new Vector2(nx, ny);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;

            idx++;
        }
    }
}
