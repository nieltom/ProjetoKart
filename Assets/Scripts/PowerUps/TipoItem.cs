/// <summary>
/// Tipos de Power-Ups inspirados em Mario Kart.
/// </summary>
public enum TipoItem
{
    Nenhum = 0,
    Turbo = 1,              // Aumento temporario de velocidade (Cogumelo)
    ProjetilVerde = 2,      // Casco Verde em linha reta com ricochete em muretas
    CascoVermelho = 3,      // Casco Vermelho teleguiado no lider ou oponente a frente
    Bomba = 4,              // Bob-omb com explosao em area
    EscudoEstrela = 5,      // Super Star: invulnerabilidade + aceleracao
    Banana = 6,             // Armadilha solta na pista
    MegaTurbo = 7,          // Acelaracao instantanea e macica (Golden Mushroom)
    InversaoControles = 8   // Blooper/Raio: inverte os comandos de direcao dos adversarios
}
