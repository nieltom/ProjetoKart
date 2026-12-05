using UnityEngine;

/// <summary>
/// Projetil arcade:
/// - Casco Verde: reta com ricochete em muretas (Physics.Raycast / Reflect).
/// - Casco Vermelho: teleguiado perseguindo o oponente a frente.
/// </summary>
public class ItemProjetil : MonoBehaviour
{
    public enum ModoProjetil { CascoVerde, CascoVermelho }

    [SerializeField] private ModoProjetil modo;
    [SerializeField] private float velocidade = 48f;
    [SerializeField] private float raioColisao = 0.6f;
    [SerializeField] private int maxRicochetes = 4;
    [SerializeField] private float tempoMaximoVida = 10f;

    private Vector3 direcaoMovimento;
    private Transform alvoTeleguiado;
    private int ricochetesRestantes;
    private float tempoRestante;
    private GameObject dono;

    public void InicializarVerde(Vector3 origem, Vector3 direcao, GameObject donoKart)
    {
        modo = ModoProjetil.CascoVerde;
        dono = donoKart;
        transform.position = origem;
        direcaoMovimento = direcao.normalized;
        ricochetesRestantes = maxRicochetes;
        tempoRestante = tempoMaximoVida;
        alvoTeleguiado = null;
        gameObject.SetActive(true);
    }

    public void InicializarVermelho(Vector3 origem, Transform alvo, GameObject donoKart)
    {
        modo = ModoProjetil.CascoVermelho;
        dono = donoKart;
        transform.position = origem;
        alvoTeleguiado = alvo;
        direcaoMovimento = alvo != null ? (alvo.position - origem).normalized : transform.forward;
        ricochetesRestantes = 0;
        tempoRestante = tempoMaximoVida;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f)
        {
            Desativar();
            return;
        }

        // Teleguiado: curva na direcao do alvo
        if (modo == ModoProjetil.CascoVermelho && alvoTeleguiado != null)
        {
            Vector3 ateAlvo = (alvoTeleguiado.position - transform.position);
            ateAlvo.y = 0f;
            if (ateAlvo.sqrMagnitude > 0.1f)
            {
                direcaoMovimento = Vector3.RotateTowards(direcaoMovimento, ateAlvo.normalized, 4.5f * Time.deltaTime, 0f);
            }
        }

        direcaoMovimento.y = 0f;
        direcaoMovimento.Normalize();

        float passo = velocidade * Time.deltaTime;
        Vector3 novaPosicao = transform.position + direcaoMovimento * passo;

        // Deteccao de colisoes por Sweep/Raycast
        Ray ray = new Ray(transform.position, direcaoMovimento);
        if (Physics.SphereCast(ray, raioColisao, out RaycastHit hit, passo, ~0, QueryTriggerInteraction.Ignore))
        {
            // Ignora o chao
            if (!hit.collider.name.Contains("Chao") && !hit.collider.name.Contains("Terrain"))
            {
                IKartCompetidor kart = hit.collider.GetComponentInParent<IKartCompetidor>();
                if (kart != null)
                {
                    // Se atingiu um kart
                    if (kart.Corpo.gameObject != dono || tempoRestante < tempoMaximoVida - 0.5f)
                    {
                        kart.SofrerImpacto(direcaoMovimento, 1.5f, true);
                        Desativar();
                        return;
                    }
                }
                else
                {
                    // Atingiu uma mureta / parede
                    if (modo == ModoProjetil.CascoVerde && ricochetesRestantes > 0)
                    {
                        ricochetesRestantes--;
                        Vector3 normal = hit.normal;
                        normal.y = 0f;
                        normal.Normalize();
                        direcaoMovimento = Vector3.Reflect(direcaoMovimento, normal);
                        transform.position = hit.point + normal * (raioColisao + 0.1f);
                        return;
                    }
                    else
                    {
                        Desativar();
                        return;
                    }
                }
            }
        }

        transform.position = novaPosicao;
        if (direcaoMovimento.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direcaoMovimento, Vector3.up);
    }

    private void Desativar()
    {
        gameObject.SetActive(false);
    }
}
