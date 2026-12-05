using UnityEngine;

/// <summary>
/// Kart controlado pelo computador com IA arcade:
/// - Implementa IKartCompetidor (sofre impacto de itens, usa Power-Ups estrategicamente).
/// - Mesma resolucao de colisao com muretas (projecao no plano, separacao elastica e anti-stuck).
/// - Desvio inteligente de obstaculos e armadilhas (bananas) na pista.
/// - Coleta de caixas de itens e utilizacao conforme situacao de corrida.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KartAI : MonoBehaviour, IKartCompetidor
{
    [Header("Caminho")]
    [Tooltip("Pai que contem os waypoints, ja na ordem do percurso.")]
    [SerializeField] private Transform paiWaypoints;
    [Tooltip("A IA mira no primeiro waypoint que estiver ao menos a esta distancia.")]
    [SerializeField] private float distanciaAntecipacao = 11f;
    [Tooltip("Distancia para considerar um waypoint alcancado.")]
    [SerializeField] private float raioDeTroca = 7f;
    [Tooltip("Quantos waypoints a frente sao olhados para antecipar curvas.")]
    [SerializeField] private int waypointsDeAntecipacaoDeCurva = 4;

    [Header("Velocidade Base")]
    [SerializeField] private float velocidadeMaxima = 24f;
    [Tooltip("Velocidade alvo no meio de uma curva fechada.")]
    [SerializeField] private float velocidadeMinimaEmCurva = 13f;
    [SerializeField] private float aceleracao = 21f;
    [SerializeField] private float forcaFreio = 26f;

    [Header("Direcao e Estabilidade")]
    [SerializeField] private float forcaCurva = 80f;
    [SerializeField] private float velocidadeParaCurvaPlena = 8f;
    [SerializeField] private float anguloDeDirecaoTotal = 28f;
    [SerializeField] private float anguloDeDerrapagemLimite = 40f;
    [SerializeField] private float fatorCurvaAltaVelocidade = 0.6f;

    [Header("Aderencia e Suspensao")]
    [SerializeField] private float aderenciaLateral = 30f;
    [SerializeField] private float forcaParaBaixo = 12f;

    [Header("Tracado e Variacao")]
    [SerializeField] private float desvioLateral = 0f;
    [Tooltip("Tempo medio entre tentativas de uso de item estrategico.")]
    [SerializeField] private float tempoDecisaoItem = 1.5f;

    [Header("Colisoes")]
    [SerializeField] private float forcaSeparacaoParede = 28f;

    [Header("Chao e Corrida")]
    [SerializeField] private RaceManager gerente;
    [SerializeField] private float distanciaRaioChao = 0.7f;
    [SerializeField] private LayerMask camadaChao = ~0;

    // Componentes internos
    private Rigidbody corpo;
    private Transform[] waypoints;
    private int indiceAlvo;
    private bool noChao;
    private KartItemUser itemUser;

    // Efeitos de estado
    private float tempoBoost;
    private float multiplicadorBoost = 1f;
    private float tempoEscudo;
    private float tempoInversaoControles;
    private float tempoRodando;
    private float anguloRodopio;

    // Muretas e anti-stuck
    private bool emContatoParede;
    private Vector3 normalParedeMedia = Vector3.zero;
    private float tempoParado;
    private float tempoManobrando;
    private float contadorDecisaoItem;
    private float desvioDesvioObstaculo;

    // Interface IKartCompetidor
    public Rigidbody Corpo => corpo;
    public bool EhJogador => false;
    public bool EstaInvulneravel => tempoEscudo > 0f;
    public bool EstaRodando => tempoRodando > 0f;
    public float VelocidadeAtual => corpo != null ? corpo.linearVelocity.magnitude : 0f;
    public float VelocidadeMaximaBase => velocidadeMaxima;
    public float VelocidadeMaxima { get => velocidadeMaxima; set => velocidadeMaxima = value; }

    private void Awake()
    {
        corpo = GetComponent<Rigidbody>();
        corpo.centerOfMass = new Vector3(0f, -0.35f, 0f);

        if (GetComponent<KartItemUser>() == null) gameObject.AddComponent<KartItemUser>();
        if (GetComponent<KartVisualEffects>() == null) gameObject.AddComponent<KartVisualEffects>();

        itemUser = GetComponent<KartItemUser>();
        CarregarWaypoints();
    }

    private void CarregarWaypoints()
    {
        if (paiWaypoints == null)
        {
            GameObject wpObj = GameObject.Find("Waypoints");
            if (wpObj != null) paiWaypoints = wpObj.transform;
        }

        if (paiWaypoints == null) { waypoints = new Transform[0]; return; }
        waypoints = new Transform[paiWaypoints.childCount];
        for (int i = 0; i < paiWaypoints.childCount; i++)
            waypoints[i] = paiWaypoints.GetChild(i);
    }

    private void Start()
    {
        if (waypoints == null || waypoints.Length == 0) CarregarWaypoints();
        indiceAlvo = WaypointMaisProximoAFrente();
        if (itemUser == null) itemUser = GetComponent<KartItemUser>();
    }

    private void Update()
    {
        if (tempoBoost > 0f) tempoBoost -= Time.deltaTime;
        if (tempoEscudo > 0f) tempoEscudo -= Time.deltaTime;
        if (tempoInversaoControles > 0f) tempoInversaoControles -= Time.deltaTime;

        if (tempoRodando > 0f)
        {
            tempoRodando -= Time.deltaTime;
            anguloRodopio += 720f * Time.deltaTime;
            Transform visual = transform.Find("Visual");
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, anguloRodopio, 0f);
            return;
        }

        DecidirUsoDeItem();
    }

    private void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        if (gerente != null && !gerente.PodeMover)
        {
            corpo.linearVelocity = Vector3.zero;
            corpo.angularVelocity = Vector3.zero;
            return;
        }

        noChao = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down,
                                 distanciaRaioChao + 0.3f, camadaChao, QueryTriggerInteraction.Ignore);

        if (tempoRodando > 0f) return;

        AvancarAlvo();
        DetectarObstaculosAFrente();

        float entradaDirecao = CalcularDirecao();
        float entradaAcelerador = CalcularAcelerador();

        // Inversao de controles por Power-Up adversario
        if (tempoInversaoControles > 0f)
            entradaDirecao = -entradaDirecao;

        // Anti-stuck inteligente
        if (corpo.linearVelocity.magnitude < 1.2f) tempoParado += Time.fixedDeltaTime;
        else tempoParado = 0f;

        if (tempoParado > 1.2f) { tempoManobrando = 0.8f; tempoParado = 0f; }
        if (tempoManobrando > 0f)
        {
            tempoManobrando -= Time.fixedDeltaTime;
            entradaAcelerador = -1f;
            entradaDirecao = -entradaDirecao;
        }

        AplicarAceleracao(entradaAcelerador);
        AplicarDirecao(entradaDirecao);
        AplicarAderencia();
        TratarColisoesParede();
    }

    private void DetectarObstaculosAFrente()
    {
        desvioDesvioObstaculo = 0f;
        // Raycast frontal para detectar bananas ou karts rodando
        if (Physics.SphereCast(transform.position + Vector3.up * 0.4f, 1.2f, transform.forward, out RaycastHit hit, 16f, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.GetComponent<ItemBanana>() != null || hit.collider.GetComponent<ItemBomba>() != null)
            {
                // Desvia para a direita ou esquerda dependendo do espaco
                Vector3 localPoint = transform.InverseTransformPoint(hit.point);
                desvioDesvioObstaculo = localPoint.x > 0 ? -3.5f : 3.5f;
            }
        }
    }

    private void DecidirUsoDeItem()
    {
        if (itemUser == null || itemUser.ItemAtual == TipoItem.Nenhum || itemUser.EmRoleta) return;

        contadorDecisaoItem -= Time.deltaTime;
        if (contadorDecisaoItem > 0f) return;
        contadorDecisaoItem = tempoDecisaoItem;

        TipoItem item = itemUser.ItemAtual;

        // Decisao tatica baseada no tipo de item
        if (item == TipoItem.Banana || item == TipoItem.Bomba)
        {
            // Solta para tras se houver qualquer um perseguindo logo atras
            bool oponenteAtras = TemOponenteAtras(20f);
            itemUser.UsarItem(oponenteAtras);
        }
        else if (item == TipoItem.ProjetilVerde || item == TipoItem.CascoVermelho)
        {
            // Dispara para frente
            itemUser.UsarItem(false);
        }
        else if (item == TipoItem.Turbo || item == TipoItem.MegaTurbo || item == TipoItem.EscudoEstrela || item == TipoItem.InversaoControles)
        {
            // Usa imediatamente para ganhar velocidade ou prejudicar adversarios
            itemUser.UsarItem(false);
        }
    }

    private bool TemOponenteAtras(float distancia)
    {
        if (gerente == null) return false;
        foreach (var c in gerente.Classificacao)
        {
            if (c.corpo == corpo) continue;
            Vector3 ate = c.corpo.position - transform.position;
            if (Vector3.Dot(ate, transform.forward) < 0f && ate.sqrMagnitude < distancia * distancia)
                return true;
        }
        return false;
    }

    private void AvancarAlvo()
    {
        for (int passo = 0; passo < waypoints.Length; passo++)
        {
            Vector3 ate = PontoDoWaypoint(indiceAlvo) - transform.position;
            ate.y = 0f;
            bool alcancado = ate.magnitude < raioDeTroca;
            bool ficouParaTras = Vector3.Dot(ate, transform.forward) < 0f && ate.magnitude < raioDeTroca * 2.2f;
            if (!alcancado && !ficouParaTras) break;
            indiceAlvo = (indiceAlvo + 1) % waypoints.Length;
        }
    }

    private Vector3 PontoDeMira()
    {
        for (int i = 0; i < 6; i++)
        {
            int idx = (indiceAlvo + i) % waypoints.Length;
            Vector3 p = PontoDoWaypoint(idx);
            if (Vector3.Distance(transform.position, p) >= distanciaAntecipacao) return p;
        }
        return PontoDoWaypoint((indiceAlvo + 5) % waypoints.Length);
    }

    private Vector3 PontoDoWaypoint(int indice)
    {
        Transform wp = waypoints[indice];
        return wp.position + wp.right * (desvioLateral + desvioDesvioObstaculo);
    }

    private float CalcularDirecao()
    {
        Vector3 ate = PontoDeMira() - transform.position;
        ate.y = 0f;
        if (ate.sqrMagnitude < 0.0001f) return 0f;
        float angulo = Vector3.SignedAngle(transform.forward, ate.normalized, Vector3.up);
        return Mathf.Clamp(angulo / anguloDeDirecaoTotal, -1f, 1f);
    }

    private float CalcularAcelerador()
    {
        int idxLonge = (indiceAlvo + waypointsDeAntecipacaoDeCurva) % waypoints.Length;
        Vector3 aFrente = PontoDoWaypoint(idxLonge) - transform.position;
        aFrente.y = 0f;
        float curvatura = aFrente.sqrMagnitude < 0.0001f
            ? 0f
            : Mathf.Abs(Vector3.SignedAngle(transform.forward, aFrente.normalized, Vector3.up));

        float velocidadeAlvo = Mathf.Lerp(velocidadeMaxima, velocidadeMinimaEmCurva, Mathf.Clamp01(curvatura / 42f));
        float velocidadeAtual = Vector3.Dot(corpo.linearVelocity, transform.forward);

        if (velocidadeAtual < velocidadeAlvo - 0.4f) return 1f;
        if (velocidadeAtual > velocidadeAlvo + 1.5f) return -1f;
        return 0f;
    }

    private void AplicarAceleracao(float entrada)
    {
        if (!noChao) return;
        float velocidadeFrente = Vector3.Dot(corpo.linearVelocity, transform.forward);
        float velMaxAtual = velocidadeMaxima;
        float aceleracaoAtual = aceleracao;

        if (tempoBoost > 0f)
        {
            velMaxAtual *= multiplicadorBoost;
            aceleracaoAtual *= 1.5f;
        }
        else if (tempoEscudo > 0f)
        {
            velMaxAtual *= 1.25f;
            aceleracaoAtual *= 1.3f;
        }

        Vector3 direcaoForca = transform.forward;
        if (emContatoParede && normalParedeMedia.sqrMagnitude > 0.01f)
        {
            Vector3 proj = Vector3.ProjectOnPlane(direcaoForca, normalParedeMedia).normalized;
            if (proj.sqrMagnitude > 0.1f) direcaoForca = proj;
        }

        if (entrada > 0.01f)
        {
            if (velocidadeFrente < velMaxAtual)
                corpo.AddForce(direcaoForca * (aceleracaoAtual * entrada), ForceMode.Acceleration);
        }
        else if (entrada < -0.01f)
        {
            if (velocidadeFrente > 0.5f) corpo.AddForce(-transform.forward * forcaFreio, ForceMode.Acceleration);
            else if (velocidadeFrente > -7f) corpo.AddForce(-transform.forward * aceleracaoAtual, ForceMode.Acceleration);
        }
    }

    private void AplicarDirecao(float entrada)
    {
        corpo.angularVelocity = Vector3.zero;
        float velocidadeFrente = Vector3.Dot(corpo.linearVelocity, transform.forward);

        float fatorVelocidade = Mathf.Clamp01(Mathf.Abs(velocidadeFrente) / velocidadeParaCurvaPlena);
        if (fatorVelocidade < 0.001f) return;

        fatorVelocidade *= Mathf.Lerp(1f, fatorCurvaAltaVelocidade,
            Mathf.InverseLerp(velocidadeParaCurvaPlena, velocidadeMaxima, Mathf.Abs(velocidadeFrente)));

        float sentido = velocidadeFrente >= 0f ? 1f : -1f;

        float autoridade = 1f;
        Vector3 vel = corpo.linearVelocity;
        if (vel.magnitude > 0.5f)
        {
            float derrapagem = Vector3.Angle(transform.forward * sentido, vel.normalized);
            autoridade = Mathf.Clamp01(1f - Mathf.InverseLerp(anguloDeDerrapagemLimite, 90f, derrapagem));
        }

        float giro = entrada * forcaCurva * fatorVelocidade * sentido * autoridade * Time.fixedDeltaTime;
        corpo.MoveRotation(corpo.rotation * Quaternion.Euler(0f, giro, 0f));
    }

    private void AplicarAderencia()
    {
        Vector3 lateral = transform.right * Vector3.Dot(corpo.linearVelocity, transform.right);

        if (emContatoParede && normalParedeMedia.sqrMagnitude > 0.1f)
        {
            float dotParede = Vector3.Dot(lateral, normalParedeMedia);
            if (dotParede > 0f) lateral -= normalParedeMedia * dotParede;
        }

        corpo.AddForce(-lateral * aderenciaLateral, ForceMode.Acceleration);
        if (noChao) corpo.AddForce(Vector3.down * forcaParaBaixo, ForceMode.Acceleration);
    }

    private void TratarColisoesParede()
    {
        if (!emContatoParede) return;

        Vector3 normalSeparacao = normalParedeMedia.normalized;

        // Forca de separacao escalada pela penetracao
        float penetracao = Mathf.Max(0f, -Vector3.Dot(corpo.linearVelocity.normalized, normalSeparacao));
        corpo.AddForce(normalSeparacao * (forcaSeparacaoParede * (1f + penetracao)), ForceMode.Acceleration);

        // Remove componente de velocidade contra a parede
        float velContraParede = Vector3.Dot(corpo.linearVelocity, -normalSeparacao);
        if (velContraParede > 0.5f)
            corpo.linearVelocity -= normalSeparacao * (-velContraParede);

        if (corpo.linearVelocity.magnitude < 1.5f)
        {
            corpo.position += normalSeparacao * 0.6f;
            Vector3 tangente = Vector3.Cross(Vector3.up, normalSeparacao);
            if (Vector3.Dot(tangente, transform.forward) < 0f) tangente = -tangente;
            corpo.rotation = Quaternion.LookRotation(tangente, Vector3.up);
        }

        emContatoParede = false;
    }

    private void OnCollisionEnter(Collision col)
    {
        TratarColisao(col);
    }

    private void OnCollisionStay(Collision col)
    {
        TratarColisao(col);
    }

    private void TratarColisao(Collision col)
    {
        if (col.gameObject.name.Contains("Chao") || col.gameObject.name.Contains("Terrain")) return;

        Vector3 normalMedia = Vector3.zero;
        int contatos = 0;
        for (int i = 0; i < col.contactCount; i++)
        {
            Vector3 n = col.GetContact(i).normal;
            if (Mathf.Abs(n.y) < 0.6f)
            {
                normalMedia += n;
                contatos++;
            }
        }

        if (contatos > 0)
        {
            emContatoParede = true;
            normalParedeMedia = (normalMedia / contatos).normalized;
        }
    }

    // ---------- Implementacao de IKartCompetidor ----------

    public void AplicarBoost(float multiplicadorVelocidade, float duracao, Color corEfeito)
    {
        tempoBoost = duracao;
        multiplicadorBoost = multiplicadorVelocidade;
        corpo.AddForce(transform.forward * (velocidadeMaxima * multiplicadorVelocidade * 0.4f), ForceMode.Impulse);
    }

    public void SofrerImpacto(Vector3 direcaoImpacto, float duracaoGiro, bool comDano)
    {
        if (EstaInvulneravel) return;

        tempoRodando = duracaoGiro;
        anguloRodopio = 0f;
        corpo.linearVelocity *= 0.3f;
        if (direcaoImpacto.sqrMagnitude > 0.01f)
            corpo.AddForce(direcaoImpacto.normalized * 7f, ForceMode.Impulse);
    }

    public void InverterControles(float duracao)
    {
        if (EstaInvulneravel) return;
        tempoInversaoControles = duracao;
    }

    public void AtivarEscudo(float duracao)
    {
        tempoEscudo = duracao;
    }

    public void AplicarPenalidadeFora(float fatorVelocidade)
    {
        if (EstaInvulneravel) return;
        corpo.linearVelocity *= fatorVelocidade;
    }

    public void Reposicionar(Vector3 posicao, Quaternion rotacao)
    {
        if (corpo == null) corpo = GetComponent<Rigidbody>();
        corpo.linearVelocity = Vector3.zero;
        corpo.angularVelocity = Vector3.zero;
        corpo.position = posicao;
        corpo.rotation = rotacao;
        transform.SetPositionAndRotation(posicao, rotacao);
        tempoParado = 0f;
        tempoManobrando = 0f;
        tempoBoost = 0f;
        tempoEscudo = 0f;
        tempoInversaoControles = 0f;
        tempoRodando = 0f;
        emContatoParede = false;
        indiceAlvo = WaypointMaisProximoAFrente();
    }

    private int WaypointMaisProximoAFrente()
    {
        if (waypoints == null || waypoints.Length == 0) return 0;
        int melhor = 0;
        float melhorDistancia = float.MaxValue;
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 ate = waypoints[i].position - transform.position;
            ate.y = 0f;
            if (Vector3.Dot(ate, transform.forward) < 0f) continue;
            float d = ate.sqrMagnitude;
            if (d < melhorDistancia) { melhorDistancia = d; melhor = i; }
        }
        return melhor;
    }
}
