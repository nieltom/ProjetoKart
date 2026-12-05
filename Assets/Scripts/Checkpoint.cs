using UnityEngine;

/// <summary>
/// Portal de passagem obrigatoria. Cada waypoint do circuito carrega um destes,
/// com um BoxCollider em trigger cobrindo a largura inteira da pista.
/// E o que torna a contagem de voltas a prova de trapaca: o RaceManager so aceita
/// o checkpoint se ele for exatamente o proximo esperado daquele kart.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Posicao deste checkpoint na ordem do percurso (0 = o primeiro depois da linha).")]
    [SerializeField] private int indice;
    [SerializeField] private RaceManager gerente;

    public int Indice => indice;

    /// <summary>Usado pelo construtor de cena para ligar tudo sem passar pelo Inspector.</summary>
    public void Configurar(int novoIndice, RaceManager novoGerente)
    {
        indice = novoIndice;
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
        gerente.RegistrarCheckpoint(corpo, indice);
    }
}
