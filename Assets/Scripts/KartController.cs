using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kart do jogador com fisica arcade estilo Mario Kart:
/// - Aceleracao progressiva e frenagem responsiva.
/// - Sistema de colisoes com muretas sem travamentos (projecao de forca no plano da parede,
///   separacao elastica suave, ricochete e recuperacao automatica).
/// - Sistema de Drift com 3 niveis de Boost (Azul, Laranja, Roxo) e contragolpe de direcao.
/// - Inclinacao visual organica do kart (roll e pitch do objeto Visual).
/// - Reacoes a Power-Ups (Turbo, Dano/Giro, Escudo de Invulnerabilidade e Inversao de Controles).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KartController : MonoBehaviour, IKartCompetidor
{
    [Header("Velocidade Base")]
    [Tooltip("Velocidade maxima para frente, em unidades/segundo.")]
    [SerializeField] private float velocidadeMaxima = 46.6f;
    [Tooltip("Velocidade maxima de re.")]
    [SerializeField] private float velocidadeMaximaRe = 16.1f;
    [Tooltip("Aceleracao aplicada como forca (unidades/s^2).")]
    [SerializeField] private float aceleracao = 39.4f;
    [Tooltip("Desaceleracao do freio quando S e pressionado indo para frente.")]
    [SerializeField] private float forcaFreio = 60.9f;
    [Tooltip("Desaceleracao natural quando nenhuma tecla esta pressionada.")]
    [SerializeField] private float desaceleracaoLivre = 7f;

    [Header("Direcao e Estabilidade")]
    [Tooltip("Graus por segundo de giro com o kart em velocidade de curva plena.")]
    [SerializeField] private float forcaCurva = 80f;
    [Tooltip("Acima desta velocidade a direcao ja responde 100%. Abaixo, responde proporcionalmente.")]
    [SerializeField] private float velocidadeParaCurvaPlena = 14.3f;
    [Tooltip("Velocidade com que o volante gira ate o batente.")]
    [SerializeField] private float suavizacaoDirecao = 5f;
    [Tooltip("Acima deste angulo de derrapagem a direcao perde autoridade para nao rodar.")]
    [SerializeField] private float anguloDeDerrapagemLimite = 40f;
    [Tooltip("Quanto da forca de curva sobra na velocidade maxima.")]
    [SerializeField] private float fatorCurvaAltaVelocidade = 0.6f;

    [Header("Aderencia e Suspensao")]
    [Tooltip("Quanto a derrapagem lateral e cortada.")]
    [SerializeField] private float aderenciaLateral = 30f;
    [Tooltip("Forca para baixo para manter o kart colado a pista.")]
    [SerializeField] private float forcaParaBaixo = 12f;

    [Header("Sistema de Drift")]
    [Tooltip("Multiplicador da forca de curva durante o drift.")]
    [SerializeField] private float forcaCurvaDrift = 110f;
    [Tooltip("Aderencia lateral reduzida durante o drift.")]
    [SerializeField] private float aderenciaDrift = 14f;
    [Tooltip("Tempo em drift para atingir o Nivel 1 (Mini-Turbo).")]
    [SerializeField] private float tempoNivel1 = 0.75f;
    [Tooltip("Tempo em drift para atingir o Nivel 2 (Super Mini-Turbo).")]
    [SerializeField] private float tempoNivel2 = 1.75f;
    [Tooltip("Tempo em drift para atingir o Nivel 3 (Ultra Mini-Turbo).")]
    [SerializeField] private float tempoNivel3 = 2.80f;

    [Header("Colisoes com Muretas")]
    [Tooltip("Forca de separacao para descolar o kart da parede.")]
    [SerializeField] private float forcaSeparacaoParede = 28f;
    [Tooltip("Amortecimento de velocidade em impactos frontais com a mureta.")]
    [SerializeField] private float amortecimentoImpacto = 0.8f;

    [Header("Visual")]
    [Tooltip("Filho Visual com o modelo 3D do kart.")]
    [SerializeField] private Transform modeloVisual;
    [Tooltip("Inclinacao maxima lateral (roll) nas curvas.")]
    [SerializeField] private float inclinacaoRollMaxima = 8f;

    [Header("Chao e Corrida")]
    [SerializeField] private float distanciaRaioChao = 0.7f;
    [SerializeField] private LayerMask camadaChao = ~0;
    [SerializeField] private RaceManager gerente;
    [SerializeField] private CameraFollow cameraDeJogo;

    // Componentes internos
    private Rigidbody corpo;
    private Quaternion rotacaoVisualBase = Quaternion.identity;
    private Vector3 posicaoVisualBase = Vector3.zero;

    // Entradas do jogador
    private float entradaAcelerador;
    private float entradaDirecao;
    private float direcaoSuave;
    private bool segurandoDrift;
    private bool noChao;

    // Estado do Drift
    private bool emDrift;
    private int sentidoDrift; // -1 = esquerda, +1 = direita
    private float tempoDriftAtual;
    private int nivelDriftAtual; // 0 = nenhum, 1 = azul, 2 = laranja, 3 = roxo
    private float duracaoPuloVisual;

    // Modificadores de Estado (Power-Ups e Colisoes)
    private float tempoBoost;
    private float multiplicadorBoost = 1f;
    private float tempoEscudo;
    private float tempoInversaoControles;
    private float tempoRodando;
    private float anguloRodopio;
    private float tempoPenalidadeFora;

    // Monitoramento de colisao de parede e anti-stuck
    private bool emContatoParede;
    private Vector3 normalParedeMedia = Vector3.zero;
    private float tempoPressionandoParede;
    private float cooldownColisao;

    // Interface IKartCompetidor
    public Rigidbody Corpo => corpo;
    public bool EhJogador => true;
    public bool EstaInvulneravel => tempoEscudo > 0f;
    public bool EstaRodando => tempoRodando > 0f;
    public float VelocidadeAtual => corpo != null ? corpo.linearVelocity.magnitude : 0f;
    public float VelocidadeMaximaBase => velocidadeMaxima;
    public float VelocidadeMaxima { get => velocidadeMaxima; set => velocidadeMaxima = value; }
    public bool EmDrift => emDrift;
    public int NivelDrift => nivelDriftAtual;
    public float TempoBoostRestante => tempoBoost;
    public bool ControlesInvertidos => tempoInversaoControles > 0f;

    private void Awake()
    {
        corpo = GetComponent<Rigidbody>();
        corpo.centerOfMass = new Vector3(0f, -0.35f, 0f);

        if (GetComponent<KartItemUser>() == null) gameObject.AddComponent<KartItemUser>();
        if (GetComponent<KartVisualEffects>() == null) gameObject.AddComponent<KartVisualEffects>();

        if (modeloVisual == null)
            modeloVisual = transform.Find("Visual");

        if (modeloVisual != null)
        {
            rotacaoVisualBase = modeloVisual.localRotation;
            posicaoVisualBase = modeloVisual.localPosition;
        }

        if (cameraDeJogo == null)
            cameraDeJogo = FindFirstObjectByType<CameraFollow>();
    }

    private void Update()
    {
        // Atualiza temporizadores de efeitos
        if (tempoBoost > 0f) tempoBoost -= Time.deltaTime;
        if (tempoEscudo > 0f) tempoEscudo -= Time.deltaTime;
        if (tempoInversaoControles > 0f) tempoInversaoControles -= Time.deltaTime;
        if (cooldownColisao > 0f) cooldownColisao -= Time.deltaTime;
        if (tempoPenalidadeFora > 0f) tempoPenalidadeFora -= Time.deltaTime;

        if (tempoRodando > 0f)
        {
            tempoRodando -= Time.deltaTime;
            anguloRodopio += 720f * Time.deltaTime;
            AtualizarAnimacaoVisual(0f, 0f);
            return;
        }

        LerEntradas();
        GerenciarDrift();
        AtualizarAnimacaoVisual(entradaDirecao, entradaAcelerador);
    }

    private void LerEntradas()
    {
        entradaAcelerador = 0f;
        entradaDirecao = 0f;
        segurandoDrift = false;

        if (gerente != null && !gerente.PodeMover) return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) entradaAcelerador += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) entradaAcelerador -= 1f;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) entradaDirecao += 1f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) entradaDirecao -= 1f;

        // Inversao de controles por Power-Up
        if (tempoInversaoControles > 0f)
            entradaDirecao = -entradaDirecao;

        // Drift ativado por Shift, Espaco ou Botao de Pulo
        if (teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed || teclado.spaceKey.isPressed)
            segurandoDrift = true;
    }

    private void GerenciarDrift()
    {
        float velocidadeFrente = Vector3.Dot(corpo.linearVelocity, transform.forward);

        // Inicia o drift se estiver em velocidade consideravel, virando e segurando a tecla
        if (!emDrift && segurandoDrift && noChao && velocidadeFrente > 10f && Mathf.Abs(entradaDirecao) > 0.2f)
        {
            emDrift = true;
            sentidoDrift = entradaDirecao > 0 ? 1 : -1;
            tempoDriftAtual = 0f;
            nivelDriftAtual = 0;
            duracaoPuloVisual = 0.15f; // pulinho de inicio de drift
        }

        // Mantem o drift
        if (emDrift)
        {
            if (segurandoDrift && velocidadeFrente > 6f && noChao)
            {
                tempoDriftAtual += Time.deltaTime;

                if (tempoDriftAtual >= tempoNivel3) nivelDriftAtual = 3;
                else if (tempoDriftAtual >= tempoNivel2) nivelDriftAtual = 2;
                else if (tempoDriftAtual >= tempoNivel1) nivelDriftAtual = 1;
                else nivelDriftAtual = 0;
            }
            else
            {
                // Soltou o drift: dispara o Boost proporcional
                SoltarDrift();
            }
        }
    }

    private void SoltarDrift()
    {
        if (nivelDriftAtual > 0)
        {
            float boostMult = 1f;
            float duracao = 0f;
            Color cor = Color.cyan;

            switch (nivelDriftAtual)
            {
                case 1:
                    boostMult = 1.25f;
                    duracao = 1.0f;
                    cor = new Color(0.2f, 0.6f, 1f); // Azul
                    break;
                case 2:
                    boostMult = 1.45f;
                    duracao = 1.6f;
                    cor = new Color(1f, 0.5f, 0.1f); // Laranja
                    break;
                case 3:
                    boostMult = 1.70f;
                    duracao = 2.4f;
                    cor = new Color(0.8f, 0.2f, 1f); // Roxo
                    break;
            }

            AplicarBoost(boostMult, duracao, cor);
        }

        emDrift = false;
        tempoDriftAtual = 0f;
        nivelDriftAtual = 0;
    }

    private void FixedUpdate()
    {
        bool travado = gerente != null && !gerente.PodeMover;
        if (travado)
        {
            corpo.linearVelocity = Vector3.zero;
            corpo.angularVelocity = Vector3.zero;
            return;
        }

        noChao = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down,
                                 distanciaRaioChao + 0.3f, camadaChao, QueryTriggerInteraction.Ignore);

        // Respawn se cair da pista
        if (transform.position.y < -3f)
        {
            RecuperarDaQueda();
            return;
        }

        AplicarAceleracao();
        AplicarDirecao();
        AplicarAderencia();
        TratarColisoesParede();
    }

    private void AplicarAceleracao()
    {
        if (!noChao || tempoRodando > 0f) return;

        float velocidadeFrente = Vector3.Dot(corpo.linearVelocity, transform.forward);
        float velMaxAtual = velocidadeMaxima;
        float aceleracaoAtual = aceleracao;

        // Efeito de Boost ou Escudo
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

        // Penalidade por sair da pista
        if (tempoPenalidadeFora > 0f)
        {
            velMaxAtual *= 0.45f;
            aceleracaoAtual *= 0.5f;
        }

        // Vetor de forca normal ou direcionado ao longo da parede para deslizar sem travar
        Vector3 direcaoForca = transform.forward;
        if (emContatoParede && normalParedeMedia.sqrMagnitude > 0.01f)
        {
            Vector3 projecaoParede = Vector3.ProjectOnPlane(direcaoForca, normalParedeMedia).normalized;
            if (projecaoParede.sqrMagnitude > 0.1f)
                direcaoForca = projecaoParede;
        }

        if (entradaAcelerador > 0.01f)
        {
            if (velocidadeFrente < velMaxAtual)
                corpo.AddForce(direcaoForca * (aceleracaoAtual * entradaAcelerador), ForceMode.Acceleration);
        }
        else if (entradaAcelerador < -0.01f)
        {
            if (velocidadeFrente > 0.5f)
                corpo.AddForce(-transform.forward * forcaFreio, ForceMode.Acceleration);
            else if (velocidadeFrente > -velocidadeMaximaRe)
                corpo.AddForce(-transform.forward * aceleracaoAtual, ForceMode.Acceleration);
        }
        else
        {
            corpo.AddForce(-transform.forward * (velocidadeFrente * desaceleracaoLivre * 0.1f), ForceMode.Acceleration);
        }
    }

    private void AplicarDirecao()
    {
        corpo.angularVelocity = Vector3.zero;
        if (tempoRodando > 0f) return;

        direcaoSuave = Mathf.MoveTowards(direcaoSuave, entradaDirecao, suavizacaoDirecao * Time.fixedDeltaTime);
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

        float giroGraus = 0f;

        if (emDrift)
        {
            // Em drift: o kart gira na direcao travada do drift, com contragolpe permitido
            float controleJogador = entradaDirecao * sentidoDrift; // 1 = fecha mais a curva, -1 = alarga
            float taxaDrift = Mathf.Lerp(forcaCurva * 0.7f, forcaCurvaDrift, (controleJogador + 1f) * 0.5f);
            giroGraus = sentidoDrift * taxaDrift * fatorVelocidade * Time.fixedDeltaTime;
        }
        else
        {
            giroGraus = direcaoSuave * forcaCurva * fatorVelocidade * sentido * autoridade * Time.fixedDeltaTime;
        }

        corpo.MoveRotation(corpo.rotation * Quaternion.Euler(0f, giroGraus, 0f));
    }

    private void AplicarAderencia()
    {
        float aderenciaAtual = emDrift ? aderenciaDrift : aderenciaLateral;

        Vector3 lateral = transform.right * Vector3.Dot(corpo.linearVelocity, transform.right);

        // Se estiver em contato com parede, alivia a aderencia contraria para que possa escorregar
        if (emContatoParede && normalParedeMedia.sqrMagnitude > 0.1f)
        {
            float dotParede = Vector3.Dot(lateral, normalParedeMedia);
            if (dotParede > 0f) lateral -= normalParedeMedia * dotParede; // permite deslizar para fora da parede
        }

        corpo.AddForce(-lateral * aderenciaAtual, ForceMode.Acceleration);

        if (noChao)
            corpo.AddForce(Vector3.down * forcaParaBaixo, ForceMode.Acceleration);
    }

    private void TratarColisoesParede()
    {
        if (!emContatoParede)
        {
            tempoPressionandoParede = 0f;
            return;
        }

        Vector3 normalSeparacao = normalParedeMedia.normalized;

        // Forca de separacao: proporcional a quao perpendicular o kart está à parede
        float penetracao = Mathf.Max(0f, -Vector3.Dot(corpo.linearVelocity.normalized, normalSeparacao));
        float forcaSep = forcaSeparacaoParede * (1f + penetracao);
        corpo.AddForce(normalSeparacao * forcaSep, ForceMode.Acceleration);

        // Remove componente de velocidade contra a parede imediatamente
        float velContraParede = Vector3.Dot(corpo.linearVelocity, -normalSeparacao);
        if (velContraParede > 0.5f)
            corpo.linearVelocity -= normalSeparacao * (-velContraParede);

        // Anti-stuck: kart com baixa velocidade contra a parede
        float vel = corpo.linearVelocity.magnitude;
        if (vel < 2.0f)
        {
            tempoPressionandoParede += Time.fixedDeltaTime;
            if (tempoPressionandoParede > 0.6f)
            {
                corpo.position += normalSeparacao * 1.0f;
                Vector3 tangente = Vector3.Cross(Vector3.up, normalSeparacao);
                if (Vector3.Dot(tangente, transform.forward) < 0f) tangente = -tangente;
                corpo.rotation = Quaternion.LookRotation(tangente, Vector3.up);
                corpo.linearVelocity = tangente * 5f;
                tempoPressionandoParede = 0f;
            }
        }
        else
        {
            tempoPressionandoParede = 0f;
        }

        emContatoParede = false; // resetado a cada frame de fisica, reconfirmado por OnCollisionStay
    }

    private void OnCollisionEnter(Collision col)
    {
        TratarImpactoColisao(col, true);
    }

    private void OnCollisionStay(Collision col)
    {
        TratarImpactoColisao(col, false);
    }

    private void TratarImpactoColisao(Collision col, bool primeiroImpacto)
    {
        // Ignora colisao com o chao
        if (col.gameObject.name.Contains("Chao") || col.gameObject.name.Contains("Terrain")) return;

        Vector3 normalMedia = Vector3.zero;
        int contatosValidos = 0;

        for (int i = 0; i < col.contactCount; i++)
        {
            Vector3 n = col.GetContact(i).normal;
            if (Mathf.Abs(n.y) < 0.6f) // mureta vertical
            {
                normalMedia += n;
                contatosValidos++;
            }
        }

        if (contatosValidos > 0)
        {
            emContatoParede = true;
            normalParedeMedia = (normalMedia / contatosValidos).normalized;

            if (primeiroImpacto && cooldownColisao <= 0f)
            {
                cooldownColisao = 0.2f;
                float impacto = col.relativeVelocity.magnitude;

                if (impacto > 4f)
                {
                    // Perda proporcional de velocidade
                    corpo.linearVelocity *= amortecimentoImpacto;

                    // Ricochete elastico sutil
                    corpo.AddForce(normalParedeMedia * (impacto * 0.35f), ForceMode.Impulse);

                    // Trepidacao de camera
                    if (cameraDeJogo != null)
                        cameraDeJogo.SacudirCamera(Mathf.Clamp01(impacto / 25f));
                }
            }
        }
    }

    private void AtualizarAnimacaoVisual(float direcao, float acelerador)
    {
        if (modeloVisual == null) return;

        if (tempoRodando > 0f)
        {
            modeloVisual.localRotation = rotacaoVisualBase * Quaternion.Euler(0f, anguloRodopio, 0f);
            return;
        }

        // Pulinho do drift
        if (duracaoPuloVisual > 0f)
        {
            duracaoPuloVisual -= Time.deltaTime;
            modeloVisual.localPosition = posicaoVisualBase + Vector3.up * 0.22f;
        }
        else
        {
            modeloVisual.localPosition = Vector3.Lerp(modeloVisual.localPosition, posicaoVisualBase, 12f * Time.deltaTime);
        }

        // Roll (inclinacao lateral)
        float rollAlvo = 0f;
        if (emDrift) rollAlvo = -sentidoDrift * (inclinacaoRollMaxima * 1.5f);
        else rollAlvo = -direcao * inclinacaoRollMaxima;

        // Pitch (inclinacao para frente/tras ao acelerar/frear)
        float pitchAlvo = 0f;
        if (acelerador > 0.1f) pitchAlvo = -1.5f;
        else if (acelerador < -0.1f) pitchAlvo = 2.5f;

        Quaternion inclinacao = Quaternion.Euler(pitchAlvo, 0f, rollAlvo);
        modeloVisual.localRotation = Quaternion.Slerp(modeloVisual.localRotation, rotacaoVisualBase * inclinacao, 10f * Time.deltaTime);
    }

    private void RecuperarDaQueda()
    {
        corpo.linearVelocity = Vector3.zero;
        corpo.angularVelocity = Vector3.zero;

        // Tenta usar o RaceManager para reposicionar no ultimo checkpoint
        if (gerente != null)
        {
            RaceManager.Corredor corredor = gerente.ObterCorredorPorCorpo(corpo);
            if (corredor != null)
            {
                Vector3 pos = gerente.PosicaoCheckpointAnterior(corredor);
                Quaternion rot = gerente.RotacaoCheckpointAnterior(corredor);
                corpo.position = pos + Vector3.up * 0.5f;
                corpo.rotation = rot;
                transform.SetPositionAndRotation(corpo.position, rot);
                return;
            }
        }

        // Fallback: eleva no lugar
        Vector3 posSegura = new Vector3(transform.position.x, 0.5f, transform.position.z);
        corpo.position = posSegura;
        corpo.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
    }

    // ---------- Implementacao de IKartCompetidor (Power-Ups) ----------

    public void AplicarBoost(float multiplicadorVelocidade, float duracao, Color corEfeito)
    {
        tempoBoost = duracao;
        multiplicadorBoost = multiplicadorVelocidade;
        corpo.AddForce(transform.forward * (velocidadeMaxima * multiplicadorVelocidade * 0.5f), ForceMode.Impulse);

        if (cameraDeJogo != null)
            cameraDeJogo.AtivarEfeitoVelocidade(duracao);
    }

    public void SofrerImpacto(Vector3 direcaoImpacto, float duracaoGiro, bool comDano)
    {
        if (EstaInvulneravel) return;

        tempoRodando = duracaoGiro;
        anguloRodopio = 0f;
        emDrift = false;

        corpo.linearVelocity *= 0.25f;
        if (direcaoImpacto.sqrMagnitude > 0.01f)
            corpo.AddForce(direcaoImpacto.normalized * 8f, ForceMode.Impulse);

        if (cameraDeJogo != null)
            cameraDeJogo.SacudirCamera(0.7f);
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
        tempoPenalidadeFora = 1.5f;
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

        emDrift = false;
        tempoBoost = 0f;
        tempoEscudo = 0f;
        tempoInversaoControles = 0f;
        tempoRodando = 0f;
        emContatoParede = false;
    }
}
