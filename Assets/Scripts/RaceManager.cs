using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cerebro da corrida: contagem regressiva com Rocket Start, contagem de voltas
/// a prova de trapaca, posicao em tempo real, tempo de cada kart, respawn por
/// checkpoint, penalidade off-track e reinicio.
/// </summary>
public class RaceManager : MonoBehaviour
{
    public enum EstadoCorrida { Contagem, Correndo, Encerrada }

    [System.Serializable]
    public class Participante
    {
        public string nome = "Kart";
        public Rigidbody corpo;
        public bool ehJogador;
    }

    public class Corredor
    {
        public string nome;
        public Rigidbody corpo;
        public bool ehJogador;
        public KartController controle;
        public KartAI ia;
        public KartItemUser itemUser;

        public int voltas;
        public int checkpointsNaVolta;
        public int proximoCheckpoint;
        public float tempoTotal;
        public bool terminou;
        public int ordemDeChegada = int.MaxValue;
        public int posicao = 1;

        public Vector3 poseInicialPosicao;
        public Quaternion poseInicialRotacao;

        // Respawn: posicao/rotacao do ultimo checkpoint validado
        public Vector3 ultimaPosSalva;
        public Quaternion ultimaRotSalva;

        // Off-track
        public float tempoForaDaPista;
    }

    [Header("Regras")]
    [SerializeField] private int totalVoltas = 2;
    [Tooltip("Segundos de contagem regressiva antes do GO!.")]
    [SerializeField] private float segundosDeContagem = 3f;
    [Tooltip("Por quanto tempo o texto GO! fica na tela depois da largada.")]
    [SerializeField] private float duracaoDoGo = 1f;
    [Tooltip("Segundos fora da pista antes de respawnar automaticamente.")]
    [SerializeField] private float tempoMaximoFora = 4f;
    [Tooltip("Numero de checkpoints obrigatorios por volta (0 = usa total de waypoints).")]
    [SerializeField] private int checkpointsPorVolta = 0;

    [Header("Circuito")]
    [Tooltip("Pai com os waypoints na ordem do percurso.")]
    [SerializeField] private Transform paiWaypoints;
    [Tooltip("Layer(s) que representam o asfalto/pista valida.")]
    [SerializeField] private LayerMask camadaPista = ~0;

    [Header("Karts")]
    [SerializeField] private List<Participante> participantes = new List<Participante>();

    [Header("Camera")]
    [SerializeField] private CameraFollow cameraDeJogo;

    private readonly List<Corredor> corredores = new List<Corredor>();
    private readonly Dictionary<Rigidbody, Corredor> porCorpo = new Dictionary<Rigidbody, Corredor>();
    private readonly List<Corredor> classificacao = new List<Corredor>();

    private Transform[] waypoints;
    private EstadoCorrida estado = EstadoCorrida.Contagem;
    private float tempoRestanteContagem;
    private float tempoMostrandoGo;
    private int proximaOrdemDeChegada = 1;

    // Rocket start (largada com turbo)
    private bool preparouRocketStart;

    public bool PodeMover => estado == EstadoCorrida.Correndo;
    public EstadoCorrida Estado => estado;
    public int TotalVoltas => totalVoltas;
    public int TotalDeKarts => corredores.Count;
    public IReadOnlyList<Corredor> Classificacao => classificacao;
    public Corredor Jogador { get; private set; }

    public string TextoDaContagem
    {
        get
        {
            if (estado == EstadoCorrida.Contagem)
                return Mathf.Max(1, Mathf.CeilToInt(tempoRestanteContagem)).ToString();
            if (estado == EstadoCorrida.Correndo && tempoMostrandoGo > 0f)
                return preparouRocketStart ? "ROCKET START!" : "GO!";
            return string.Empty;
        }
    }

    private void Awake()
    {
        CarregarWaypoints();
        MontarCorredores();

        if (FindFirstObjectByType<ItemBoxSpawner>() == null)
        {
            GameObject spawner = new GameObject("ItemBoxSpawner");
            spawner.AddComponent<ItemBoxSpawner>();
        }
    }

    private void Start()
    {
        PrepararLargada();
    }

    private void CarregarWaypoints()
    {
        if (paiWaypoints == null)
        {
            GameObject wpObj = GameObject.Find("Waypoints");
            if (wpObj != null) paiWaypoints = wpObj.transform;
        }

        if (paiWaypoints == null)
        {
            waypoints = new Transform[0];
            Debug.LogError("[RaceManager] Pai dos waypoints nao foi ligado no Inspector.", this);
            return;
        }
        waypoints = new Transform[paiWaypoints.childCount];
        for (int i = 0; i < paiWaypoints.childCount; i++)
            waypoints[i] = paiWaypoints.GetChild(i);
    }

    private void MontarCorredores()
    {
        corredores.Clear();
        porCorpo.Clear();

        foreach (Participante p in participantes)
        {
            if (p == null || p.corpo == null) continue;

            var itemUsr = p.corpo.GetComponent<KartItemUser>();
            if (itemUsr == null) itemUsr = p.corpo.gameObject.AddComponent<KartItemUser>();

            var c = new Corredor
            {
                nome = p.nome,
                corpo = p.corpo,
                ehJogador = p.ehJogador,
                controle = p.corpo.GetComponent<KartController>(),
                ia = p.corpo.GetComponent<KartAI>(),
                itemUser = itemUsr,
                poseInicialPosicao = p.corpo.transform.position,
                poseInicialRotacao = p.corpo.transform.rotation,
                ultimaPosSalva = p.corpo.transform.position,
                ultimaRotSalva = p.corpo.transform.rotation
            };

            corredores.Add(c);
            porCorpo[p.corpo] = c;
            if (c.ehJogador) Jogador = c;
        }

        classificacao.Clear();
        classificacao.AddRange(corredores);
    }

    public void PrepararLargada()
    {
        estado = EstadoCorrida.Contagem;
        tempoRestanteContagem = segundosDeContagem;
        tempoMostrandoGo = 0f;
        proximaOrdemDeChegada = 1;
        preparouRocketStart = false;

        foreach (Corredor c in corredores)
        {
            c.voltas = 0;
            c.checkpointsNaVolta = 0;
            c.proximoCheckpoint = 0;
            c.tempoTotal = 0f;
            c.terminou = false;
            c.ordemDeChegada = int.MaxValue;
            c.tempoForaDaPista = 0f;
            c.ultimaPosSalva = c.poseInicialPosicao;
            c.ultimaRotSalva = c.poseInicialRotacao;

            if (c.controle != null) c.controle.Reposicionar(c.poseInicialPosicao, c.poseInicialRotacao);
            else if (c.ia != null) c.ia.Reposicionar(c.poseInicialPosicao, c.poseInicialRotacao);
        }

        AtualizarClassificacao();
        if (cameraDeJogo != null) cameraDeJogo.PosicionarImediatamente();
    }

    private void Update()
    {
        switch (estado)
        {
            case EstadoCorrida.Contagem:
                tempoRestanteContagem -= Time.deltaTime;

                if (tempoRestanteContagem < 1.0f && tempoRestanteContagem > 0.05f)
                {
                    Keyboard teclado = Keyboard.current;
                    if (teclado != null && (teclado.wKey.isPressed || teclado.upArrowKey.isPressed))
                        preparouRocketStart = true;
                }

                if (tempoRestanteContagem <= 0f)
                {
                    estado = EstadoCorrida.Correndo;
                    tempoMostrandoGo = duracaoDoGo;

                    if (preparouRocketStart && Jogador != null && Jogador.controle != null)
                        Jogador.controle.AplicarBoost(1.5f, 1.8f, Color.yellow);
                }
                break;

            case EstadoCorrida.Correndo:
                if (tempoMostrandoGo > 0f) tempoMostrandoGo -= Time.deltaTime;
                foreach (Corredor c in corredores)
                {
                    if (!c.terminou) c.tempoTotal += Time.deltaTime;
                    VerificarOffTrack(c);
                }
                AtualizarClassificacao();
                break;
        }
    }

    private void VerificarOffTrack(Corredor c)
    {
        if (c.terminou) return;

        // Raycast para baixo para verificar se o kart esta sobre a pista
        Vector3 origem = c.corpo.position + Vector3.up * 0.5f;
        bool nasPista = Physics.Raycast(origem, Vector3.down, 2.5f, camadaPista, QueryTriggerInteraction.Ignore);

        // Se caiu abaixo de um threshold, respawna imediatamente
        if (c.corpo.position.y < -4f)
        {
            RespawnarCorredor(c);
            return;
        }

        if (!nasPista)
        {
            c.tempoForaDaPista += Time.deltaTime;

            // Penalidade progressiva de velocidade
            IKartCompetidor kart = c.controle != null ? (IKartCompetidor)c.controle : c.ia;
            if (kart != null && c.tempoForaDaPista > 0.3f)
                kart.AplicarPenalidadeFora(0.97f);

            if (c.tempoForaDaPista >= tempoMaximoFora)
                RespawnarCorredor(c);
        }
        else
        {
            c.tempoForaDaPista = 0f;
        }
    }

    private void RespawnarCorredor(Corredor c)
    {
        c.tempoForaDaPista = 0f;
        IKartCompetidor kart = c.controle != null ? (IKartCompetidor)c.controle : c.ia;
        if (kart != null)
            kart.Reposicionar(c.ultimaPosSalva + Vector3.up * 0.5f, c.ultimaRotSalva);
    }

    public void RegistrarCheckpoint(Rigidbody corpo, int indice)
    {
        if (estado != EstadoCorrida.Correndo) return;
        if (waypoints.Length == 0) return;
        if (!porCorpo.TryGetValue(corpo, out Corredor c)) return;
        if (c.terminou) return;
        if (indice != c.proximoCheckpoint) return;

        c.proximoCheckpoint = (indice + 1) % waypoints.Length;
        c.checkpointsNaVolta++;

        // Salva posicao/rotacao do checkpoint como ponto de respawn
        c.ultimaPosSalva = corpo.position;
        c.ultimaRotSalva = corpo.rotation;
    }

    public void RegistrarLinhaDeChegada(Rigidbody corpo, bool paraFrente)
    {
        if (estado != EstadoCorrida.Correndo) return;
        if (waypoints.Length == 0) return;
        if (!porCorpo.TryGetValue(corpo, out Corredor c)) return;
        if (c.terminou) return;
        if (!paraFrente) return;

        // Permite configurar quantos checkpoints sao necessarios; default = total de waypoints
        int necessarios = checkpointsPorVolta > 0 ? checkpointsPorVolta : waypoints.Length;

        if (c.checkpointsNaVolta >= necessarios)
        {
            c.voltas++;
            if (c.voltas >= totalVoltas)
            {
                c.terminou = true;
                c.ordemDeChegada = proximaOrdemDeChegada++;
                EncerrarCorrida();
            }
        }

        c.checkpointsNaVolta = 0;
        c.proximoCheckpoint = 0;
    }

    private void EncerrarCorrida()
    {
        AtualizarClassificacao();
        estado = EstadoCorrida.Encerrada;
    }

    private void AtualizarClassificacao()
    {
        classificacao.Sort((a, b) =>
        {
            if (a.terminou != b.terminou) return a.terminou ? -1 : 1;
            if (a.terminou && b.terminou) return a.ordemDeChegada.CompareTo(b.ordemDeChegada);
            if (a.voltas != b.voltas) return b.voltas.CompareTo(a.voltas);
            if (a.checkpointsNaVolta != b.checkpointsNaVolta) return b.checkpointsNaVolta.CompareTo(a.checkpointsNaVolta);

            if (waypoints.Length > 0)
            {
                float distA = Vector3.Distance(a.corpo.position, waypoints[a.proximoCheckpoint].position);
                float distB = Vector3.Distance(b.corpo.position, waypoints[b.proximoCheckpoint].position);
                return distA.CompareTo(distB);
            }
            return 0;
        });

        for (int i = 0; i < classificacao.Count; i++)
            classificacao[i].posicao = i + 1;
    }

    // ---------- Helpers para respawn externo ----------

    public Corredor ObterCorredorPorCorpo(Rigidbody corpo)
    {
        porCorpo.TryGetValue(corpo, out Corredor c);
        return c;
    }

    public Vector3 PosicaoCheckpointAnterior(Corredor c) => c.ultimaPosSalva;
    public Quaternion RotacaoCheckpointAnterior(Corredor c) => c.ultimaRotSalva;

    public static string FormatarTempo(float segundos)
    {
        int min = (int)(segundos / 60f);
        float seg = segundos % 60f;
        return string.Format("{0:00}:{1:00.00}", min, seg);
    }

    /// <summary>Retorna sufixo ordinal para posicao (1 → "1º", etc.).</summary>
    public static string SufixoPosicao(int pos)
    {
        return pos + "º";
    }

    public void ReiniciarCorrida()
    {
        PrepararLargada();
    }
}
