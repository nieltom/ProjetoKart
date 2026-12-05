using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class LapTrigger : MonoBehaviour
{
    [SerializeField] private RaceManager gerente;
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
