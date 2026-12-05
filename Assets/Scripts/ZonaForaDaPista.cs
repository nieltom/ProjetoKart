using UnityEngine;

/// <summary>
/// Coloca este componente em qualquer zone fora da pista (erva, lama, etc.)
/// para aplicar penalidade de velocidade quando um kart entrar.
/// Alternativa ao sistema de raycast do RaceManager para cenas sem layermask configurada.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZonaForaDaPista : MonoBehaviour
{
    [Tooltip("Fator de velocidade aplicado por frame enquanto o kart estiver na zona (0.95 = leve freio).")]
    [SerializeField] private float fatorVelocidade = 0.96f;
    [Tooltip("Intervalo em segundos entre aplicacoes da penalidade.")]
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
