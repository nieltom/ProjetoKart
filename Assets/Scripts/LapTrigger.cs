using UnityEngine;

/// <summary>
/// Trigger da linha de largada/chegada, cobrindo a faixa toda.
/// Avisa o RaceManager e informa se o kart cruzou no sentido certo do percurso
/// (o +Z deste objeto aponta para onde a corrida segue).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LapTrigger : MonoBehaviour
{
    [SerializeField] private RaceManager gerente;
    [Tooltip("Velocidade minima a favor do percurso para a passagem ser considerada 'para frente'.")]
    [SerializeField] private float velocidadeMinimaParaValer = 0.5f;

    public void Configurar(RaceManager novoGerente)
    {
        gerente = novoGerente;
    }

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (gerente == null) return;
        Rigidbody corpo = outro.attachedRigidbody;
        if (corpo == null) return;

        // Projeta a velocidade no sentido do percurso: cruzar de re da valor negativo
        // e o RaceManager descarta a passagem.
        float aFavor = Vector3.Dot(corpo.linearVelocity, transform.forward);
        bool paraFrente = aFavor > velocidadeMinimaParaValer;

        gerente.RegistrarLinhaDeChegada(corpo, paraFrente);
    }
}
