using UnityEngine;

/// <summary>
/// Efeitos visuais do Kart:
/// - Faiscas de drift nas rodas traseiras com mudanca de cor por nivel (Azul, Laranja, Roxo).
/// - Rastro de Turbo / Boost e alta velocidade.
/// - Aura esferica de invulnerabilidade (Super Star / Escudo).
/// Funciona para jogador e IA.
/// </summary>
public class KartVisualEffects : MonoBehaviour
{
    private IKartCompetidor kart;
    private KartController jogador;
    private GameObject escudoVisual;
    private TrailRenderer rastroEsq;
    private TrailRenderer rastroDir;
    private Material matRastroEsq;
    private Material matRastroDir;

    private void Awake()
    {
        kart = GetComponent<IKartCompetidor>();
        jogador = GetComponent<KartController>();

        CriarEscudoVisual();
        CriarRastrosRodas();
    }

    private void CriarEscudoVisual()
    {
        escudoVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        escudoVisual.name = "EscudoEstrela_Aura";
        escudoVisual.transform.SetParent(transform, false);
        escudoVisual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        escudoVisual.transform.localScale = Vector3.one * 3.2f;

        Destroy(escudoVisual.GetComponent<Collider>());

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = new Color(1f, 0.95f, 0.2f, 0.35f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.2f) * 1.5f);
        }
        escudoVisual.GetComponent<Renderer>().material = mat;
        escudoVisual.SetActive(false);
    }

    private void CriarRastrosRodas()
    {
        Shader trailShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        matRastroEsq = new Material(trailShader);
        matRastroDir = new Material(trailShader);

        rastroEsq = CriarTrail("RastroRodaEsq", new Vector3(-0.75f, 0.1f, -1.2f), matRastroEsq);
        rastroDir = CriarTrail("RastroRodaDir", new Vector3(0.75f, 0.1f, -1.2f), matRastroDir);
    }

    private TrailRenderer CriarTrail(string nome, Vector3 posLocal, Material mat)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = posLocal;
        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        tr.time = 0.35f;
        tr.startWidth = 0.25f;
        tr.endWidth = 0.02f;
        tr.material = mat;
        tr.startColor = Color.cyan;
        tr.endColor = new Color(0f, 0.5f, 1f, 0f);
        tr.emitting = false;
        return tr;
    }

    private void Update()
    {
        if (kart == null) return;

        // Escudo de Invulnerabilidade
        if (escudoVisual != null)
        {
            bool ativo = kart.EstaInvulneravel;
            escudoVisual.SetActive(ativo);
            if (ativo)
            {
                float scale = 3.2f + Mathf.Sin(Time.time * 12f) * 0.15f;
                escudoVisual.transform.localScale = Vector3.one * scale;
            }
        }

        // Rastros de Drift (jogador) ou velocidade alta (todos)
        bool emitir = false;
        Color cor = Color.cyan;

        if (jogador != null && jogador.EmDrift)
        {
            emitir = true;
            switch (jogador.NivelDrift)
            {
                case 1: cor = new Color(0.2f, 0.7f, 1f); break;
                case 2: cor = new Color(1f, 0.55f, 0.1f); break;
                case 3: cor = new Color(0.85f, 0.2f, 1f); break;
                default: cor = Color.white; break;
            }
        }
        else if (jogador != null && jogador.TempoBoostRestante > 0f)
        {
            emitir = true;
            cor = new Color(1f, 0.85f, 0.1f);
        }
        else if (kart.VelocidadeAtual > kart.VelocidadeMaximaBase * 0.9f)
        {
            emitir = true;
            cor = new Color(0.6f, 0.6f, 1f, 0.7f);
        }

        AtualizarTrail(rastroEsq, matRastroEsq, emitir, cor);
        AtualizarTrail(rastroDir, matRastroDir, emitir, cor);
    }

    private static void AtualizarTrail(TrailRenderer tr, Material mat, bool emitir, Color cor)
    {
        if (tr == null) return;
        tr.emitting = emitir;
        if (emitir && mat != null)
        {
            tr.startColor = new Color(cor.r, cor.g, cor.b, 1f);
            tr.endColor = new Color(cor.r, cor.g, cor.b, 0f);
        }
    }
}
