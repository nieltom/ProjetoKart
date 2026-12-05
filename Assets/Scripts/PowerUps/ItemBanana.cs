using UnityEngine;

/// <summary>
/// Armadilha colocada na pista estilo Banana de Mario Kart.
/// Quem passar por cima roda (spin-out) e perde velocidade.
/// </summary>
public class ItemBanana : MonoBehaviour
{
    private Collider col;
    private Rigidbody rb;
    private float tempoAtivacao;
    private bool armada;
    private GameObject dono;

    private void Awake()
    {
        col = GetComponent<Collider>();
        rb = GetComponent<Rigidbody>();
        if (col == null)
        {
            SphereCollider sc = gameObject.AddComponent<SphereCollider>();
            sc.radius = 0.8f;
            sc.isTrigger = true;
            col = sc;
        }
        else
        {
            col.isTrigger = true;
        }

        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }
    }

    public void Inicializar(Vector3 posicao, Vector3 impulsoInicial, GameObject donoKart)
    {
        dono = donoKart;
        transform.position = posicao;
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        gameObject.SetActive(true);
        armada = false;
        tempoAtivacao = 0.4f; // pequeno delay para nao explodir no proprio kart que soltou
    }

    private void Update()
    {
        if (!armada)
        {
            tempoAtivacao -= Time.deltaTime;
            if (tempoAtivacao <= 0f) armada = true;
        }
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (!armada && outro.gameObject == dono) return;

        IKartCompetidor kart = outro.GetComponentInParent<IKartCompetidor>();
        if (kart != null)
        {
            kart.SofrerImpacto(Vector3.zero, 1.3f, true);
            Desativar();
        }
    }

    private void Desativar()
    {
        gameObject.SetActive(false);
    }
}
