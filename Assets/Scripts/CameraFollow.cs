using UnityEngine;

/// <summary>
/// Camera em terceira pessoa que segue o kart com suavizacao suave,
/// efeito de trepidacao de camera (Screen Shake) em impactos e alteracao dinamica de FOV em Boost.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField] private Transform alvo;

    [Header("Posicionamento (no espaco do kart)")]
    [Tooltip("Deslocamento atras e acima do kart.")]
    [SerializeField] private Vector3 deslocamento = new Vector3(0f, 3.4f, -7.5f);

    [Header("Suavizacao")]
    [Tooltip("Tempo aproximado (s) para a camera alcancar a posicao desejada.")]
    [SerializeField] private float suavizacaoPosicao = 0.14f;
    [Tooltip("Velocidade de interpolacao da rotacao da camera.")]
    [SerializeField] private float suavizacaoRotacao = 8f;

    [Header("Mira")]
    [Tooltip("Quantas unidades a frente do kart a camera olha.")]
    [SerializeField] private float olharAdiante = 7f;
    [SerializeField] private float alturaDaMira = 1.1f;

    [Header("Efeitos Dinamicos")]
    [SerializeField] private float fovPadrao = 60f;
    [SerializeField] private float fovBoost = 75f;

    private Camera cam;
    private Vector3 velocidadeSuavizacao;
    private float intensidadeSacudida;
    private float tempoEfeitoVelocidade;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null) cam.fieldOfView = fovPadrao;
    }

    public void DefinirAlvo(Transform novoAlvo)
    {
        alvo = novoAlvo;
        if (alvo != null) PosicionarImediatamente();
    }

    private void Start()
    {
        if (alvo != null) PosicionarImediatamente();
    }

    public void PosicionarImediatamente()
    {
        if (alvo == null) return;
        Quaternion giro = GiroDoAlvo();
        transform.position = alvo.position + giro * deslocamento;
        transform.rotation = Quaternion.LookRotation(PontoDeMira() - transform.position, Vector3.up);
        velocidadeSuavizacao = Vector3.zero;
        intensidadeSacudida = 0f;
        tempoEfeitoVelocidade = 0f;
        if (cam != null) cam.fieldOfView = fovPadrao;
    }

    public void SacudirCamera(float intensidade)
    {
        intensidadeSacudida = Mathf.Clamp(intensidadeSacudida + intensidade * 0.4f, 0f, 0.8f);
    }

    public void AtivarEfeitoVelocidade(float duracao)
    {
        tempoEfeitoVelocidade = Mathf.Max(tempoEfeitoVelocidade, duracao);
    }

    private void LateUpdate()
    {
        if (alvo == null) return;

        // Atualiza FOV
        if (cam != null)
        {
            float fovAlvo = tempoEfeitoVelocidade > 0f ? fovBoost : fovPadrao;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovAlvo, 8f * Time.deltaTime);
            if (tempoEfeitoVelocidade > 0f) tempoEfeitoVelocidade -= Time.deltaTime;
        }

        Quaternion giro = GiroDoAlvo();
        Vector3 destino = alvo.position + giro * deslocamento;

        // Aplica screen shake
        if (intensidadeSacudida > 0.001f)
        {
            Vector3 shake = Random.insideUnitSphere * intensidadeSacudida;
            destino += shake;
            intensidadeSacudida = Mathf.MoveTowards(intensidadeSacudida, 0f, 2.5f * Time.deltaTime);
        }

        transform.position = Vector3.SmoothDamp(transform.position, destino, ref velocidadeSuavizacao, suavizacaoPosicao);

        Quaternion rotacaoDesejada = Quaternion.LookRotation(PontoDeMira() - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoDesejada, 1f - Mathf.Exp(-suavizacaoRotacao * Time.deltaTime));
    }

    private Quaternion GiroDoAlvo()
    {
        Vector3 frenteNoPlano = Vector3.ProjectOnPlane(alvo.forward, Vector3.up);
        if (frenteNoPlano.sqrMagnitude < 0.0001f) frenteNoPlano = Vector3.forward;
        return Quaternion.LookRotation(frenteNoPlano.normalized, Vector3.up);
    }

    private Vector3 PontoDeMira()
    {
        Quaternion giro = GiroDoAlvo();
        return alvo.position + Vector3.up * alturaDaMira + giro * Vector3.forward * olharAdiante;
    }
}
