using UnityEngine;

/// <summary>
/// Bomba estilo Bob-omb de Mario Kart:
/// Detona por tempo (2.5s) ou por impacto imediato com qualquer kart/mureta,
/// provocando explosao em area que joga karts no raio para cima e roda.
/// </summary>
public class ItemBomba : MonoBehaviour
{
    [SerializeField] private float raioExplosao = 8.5f;
    [SerializeField] private float forcaExplosao = 16f;
    [SerializeField] private float tempoDetonacao = 2.5f;

    private float tempoRestante;
    private bool explodiu;
    private GameObject dono;

    public void Inicializar(Vector3 posicao, Vector3 velocidadeInicial, GameObject donoKart)
    {
        dono = donoKart;
        transform.position = posicao;
        tempoRestante = tempoDetonacao;
        explodiu = false;
        gameObject.SetActive(true);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = velocidadeInicial;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
        }
    }

    private void Update()
    {
        if (explodiu) return;

        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f)
        {
            Detonar();
        }
    }

    private void OnCollisionEnter(Collision col)
    {
        if (explodiu) return;
        if (col.gameObject.name.Contains("Chao") || col.gameObject.name.Contains("Terrain")) return;

        // Se bater em kart ou mureta, detona na hora
        Detonar();
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (explodiu) return;
        if (outro.gameObject.name.Contains("Chao") || outro.gameObject.name.Contains("Terrain")) return;

        if (outro.GetComponentInParent<IKartCompetidor>() != null)
        {
            Detonar();
        }
    }

    public void Detonar()
    {
        if (explodiu) return;
        explodiu = true;

        Vector3 centro = transform.position;
        Collider[] afetados = Physics.OverlapSphere(centro, raioExplosao);

        foreach (Collider c in afetados)
        {
            IKartCompetidor kart = c.GetComponentInParent<IKartCompetidor>();
            if (kart != null)
            {
                Vector3 direcao = (kart.Corpo.position - centro);
                direcao.y = 0.5f;
                kart.SofrerImpacto(direcao.normalized * forcaExplosao, 1.8f, true);
            }
        }

        // Tremor de camera se o jogador estiver proximo
        CameraFollow cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null)
        {
            float dist = Vector3.Distance(cam.transform.position, centro);
            if (dist < 40f) cam.SacudirCamera(Mathf.Clamp01(1f - dist / 40f));
        }

        gameObject.SetActive(false);
    }
}
