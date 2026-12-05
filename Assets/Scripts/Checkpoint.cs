using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private int indice;
    [SerializeField] private RaceManager gerente;

    public int Indice => indice;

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
