using System.Collections;
using UnityEngine;

/// <summary>
/// Caixa de itens estilo Mario Kart (Question Box):
/// Flutua e gira sobre a pista, quebra ao ser coletada concedendo um Power-Up
/// com balanceamento baseado na posicao do competidor, e reaparece apos alguns segundos.
/// </summary>
public class CaixaItem : MonoBehaviour
{
    [SerializeField] private float velocidadeRotacao = 90f;
    [SerializeField] private float alturaFlutuacao = 0.25f;
    [SerializeField] private float velocidadeFlutuacao = 3f;
    [SerializeField] private float tempoRespawn = 4.0f;

    private Vector3 posicaoBase;
    private Renderer rend;
    private Collider col;
    private bool disponivel = true;

    private void Awake()
    {
        posicaoBase = transform.position;
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();

        if (col == null)
        {
            BoxCollider bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = Vector3.one * 1.5f;
            col = bc;
        }
        else
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        if (!disponivel) return;

        // Giro continuo
        transform.Rotate(Vector3.up, velocidadeRotacao * Time.deltaTime, Space.World);

        // Flutuacao senoidal suave
        float offset = Mathf.Sin(Time.time * velocidadeFlutuacao) * alturaFlutuacao;
        transform.position = posicaoBase + Vector3.up * offset;
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (!disponivel) return;

        KartItemUser itemUser = outro.GetComponentInParent<KartItemUser>();
        if (itemUser != null && itemUser.PodeReceberItem)
        {
            Coletar(itemUser);
        }
    }

    private void Coletar(KartItemUser itemUser)
    {
        disponivel = false;
        if (rend != null) rend.enabled = false;
        if (col != null) col.enabled = false;

        // Sorteio de item balanceado pela posicao
        int posicao = itemUser.PosicaoNaCorrida;
        TipoItem sorteado = SortearItemBalanceado(posicao);
        itemUser.ReceberItem(sorteado);

        StartCoroutine(RotinaRespawn());
    }

    private TipoItem SortearItemBalanceado(int posicao)
    {
        float r = Random.value;

        if (posicao <= 1)
        {
            // 1º colocado: itens defensivos e armadilhas
            if (r < 0.40f) return TipoItem.Banana;
            if (r < 0.70f) return TipoItem.ProjetilVerde;
            if (r < 0.90f) return TipoItem.Turbo;
            return TipoItem.Bomba;
        }
        else if (posicao == 2)
        {
            // 2º colocado: itens de ataque e velocidade
            if (r < 0.30f) return TipoItem.CascoVermelho;
            if (r < 0.55f) return TipoItem.ProjetilVerde;
            if (r < 0.80f) return TipoItem.Turbo;
            if (r < 0.90f) return TipoItem.Banana;
            return TipoItem.Bomba;
        }
        else
        {
            // 3º colocado em diante: itens de virada (Catch-up)
            if (r < 0.35f) return TipoItem.CascoVermelho;
            if (r < 0.60f) return TipoItem.EscudoEstrela;
            if (r < 0.80f) return TipoItem.MegaTurbo;
            return TipoItem.InversaoControles;
        }
    }

    private IEnumerator RotinaRespawn()
    {
        yield return new WaitForSeconds(tempoRespawn);
        transform.position = posicaoBase;
        disponivel = true;
        if (rend != null) rend.enabled = true;
        if (col != null) col.enabled = true;
    }
}
