using UnityEngine;

/// <summary>
/// Interface comum para qualquer kart da corrida (Jogador ou IA).
/// Permite que itens, colisoes e sistemas de jogo interajam de forma desacoplada.
/// </summary>
public interface IKartCompetidor
{
    Transform transform { get; }
    Rigidbody Corpo { get; }
    bool EhJogador { get; }
    bool EstaInvulneravel { get; }
    bool EstaRodando { get; }
    float VelocidadeAtual { get; }
    float VelocidadeMaximaBase { get; }
    float VelocidadeMaxima { get; set; }

    void AplicarBoost(float multiplicadorVelocidade, float duracao, Color corEfeito);
    void SofrerImpacto(Vector3 direcaoImpacto, float duracaoGiro, bool comDano);
    void InverterControles(float duracao);
    void AtivarEscudo(float duracao);
    void Reposicionar(Vector3 posicao, Quaternion rotacao);
    void AplicarPenalidadeFora(float fatorVelocidade);
}
