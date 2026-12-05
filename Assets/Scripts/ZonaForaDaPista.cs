using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ZonaForaDaPista : MonoBehaviour
{
    [SerializeField] private float fatorVelocidade = 0.96f;
    [SerializeField] private float intervalo = 0.1f;

    private float proximaAplicacao;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerStay(Collider outro)
    {
        if (Time.time < proximaAplicacao) return;
        proximaAplicacao = Time.time + intervalo;

        IKartCompetidor kart = outro.GetComponentInParent<IKartCompetidor>();
        if (kart != null)
            kart.AplicarPenalidadeFora(fatorVelocidade);
    }
}
