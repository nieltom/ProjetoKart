using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gerencia o inventario de itens de um kart (Jogador ou IA),
/// a animacao de roleta de sorteio e o disparo/utilizacao dos 8 Power-Ups.
/// </summary>
public class KartItemUser : MonoBehaviour
{
    [SerializeField] private TipoItem itemAtual = TipoItem.Nenhum;
    [SerializeField] private float duracaoRoleta = 1.2f;

    private IKartCompetidor kart;
    private RaceManager gerente;
    private bool emRoleta;
    private float tempoRestanteRoleta;
    private TipoItem itemFinalSorteado = TipoItem.Nenhum;

    public TipoItem ItemAtual => emRoleta ? TipoItem.Nenhum : itemAtual;
    public bool EmRoleta => emRoleta;
    public bool PodeReceberItem => itemAtual == TipoItem.Nenhum && !emRoleta;

    public int PosicaoNaCorrida
    {
        get
        {
            if (gerente == null) return 1;
            foreach (var c in gerente.Classificacao)
            {
                if (c.corpo == kart.Corpo) return c.posicao;
            }
            return 1;
        }
    }

    private void Awake()
    {
        kart = GetComponent<IKartCompetidor>();
        gerente = FindFirstObjectByType<RaceManager>();
    }

    private void Update()
    {
        if (emRoleta)
        {
            tempoRestanteRoleta -= Time.deltaTime;
            if (tempoRestanteRoleta <= 0f)
            {
                emRoleta = false;
                itemAtual = itemFinalSorteado;
            }
        }

        // Leitura de acao do jogador
        if (kart != null && kart.EhJogador && itemAtual != TipoItem.Nenhum && !emRoleta)
        {
            if (gerente != null && !gerente.PodeMover) return;

            Keyboard teclado = Keyboard.current;
            if (teclado != null)
            {
                KartController jogador = kart as KartController;
                bool emDrift = jogador != null && jogador.EmDrift;

                // Disparo com E, F ou Espaco (Espaco nao dispara se estiver em drift)
                if (teclado.eKey.wasPressedThisFrame || teclado.fKey.wasPressedThisFrame ||
                    (teclado.spaceKey.wasPressedThisFrame && !emDrift))
                {
                    bool paraTras = teclado.sKey.isPressed || teclado.downArrowKey.isPressed;
                    UsarItem(paraTras);
                }
            }
        }
    }

    public void ReceberItem(TipoItem novoItem)
    {
        itemFinalSorteado = novoItem;
        emRoleta = true;
        tempoRestanteRoleta = duracaoRoleta;
    }

    public void UsarItem(bool paraTras = false)
    {
        if (itemAtual == TipoItem.Nenhum || emRoleta) return;
        TipoItem usar = itemAtual;
        itemAtual = TipoItem.Nenhum; // consome o item

        Vector3 spawnFrente = transform.position + transform.forward * 2.2f + Vector3.up * 0.4f;
        Vector3 spawnTras = transform.position - transform.forward * 2.2f + Vector3.up * 0.4f;

        switch (usar)
        {
            case TipoItem.Turbo:
                kart.AplicarBoost(1.6f, 2.5f, Color.red);
                break;

            case TipoItem.MegaTurbo:
                kart.AplicarBoost(1.95f, 3.8f, Color.yellow);
                break;

            case TipoItem.EscudoEstrela:
                kart.AtivarEscudo(6.5f);
                break;

            case TipoItem.Banana:
                if (ItemPoolManager.Instancia != null)
                {
                    ItemBanana banana = ItemPoolManager.Instancia.ObterBanana();
                    banana.Inicializar(spawnTras, -transform.forward * 3f, gameObject);
                }
                break;

            case TipoItem.ProjetilVerde:
                if (ItemPoolManager.Instancia != null)
                {
                    ItemProjetil proj = ItemPoolManager.Instancia.ObterProjetil();
                    Vector3 dir = paraTras ? -transform.forward : transform.forward;
                    Vector3 orig = paraTras ? spawnTras : spawnFrente;
                    proj.InicializarVerde(orig, dir, gameObject);
                }
                break;

            case TipoItem.CascoVermelho:
                if (ItemPoolManager.Instancia != null)
                {
                    ItemProjetil proj = ItemPoolManager.Instancia.ObterProjetil();
                    if (paraTras)
                    {
                        // Se disparado para tras, atua como projetil reto
                        proj.InicializarVerde(spawnTras, -transform.forward, gameObject);
                    }
                    else
                    {
                        Transform alvo = EncontrarAlvoAFrente();
                        proj.InicializarVermelho(spawnFrente, alvo, gameObject);
                    }
                }
                break;

            case TipoItem.Bomba:
                if (ItemPoolManager.Instancia != null)
                {
                    ItemBomba bomba = ItemPoolManager.Instancia.ObterBomba();
                    Vector3 orig = paraTras ? spawnTras : spawnFrente;
                    Vector3 vel = paraTras ? -transform.forward * 4f : (transform.forward * 14f + Vector3.up * 3f);
                    bomba.Inicializar(orig, vel, gameObject);
                }
                break;

            case TipoItem.InversaoControles:
                InverterControlesAdversarios();
                break;
        }
    }

    private Transform EncontrarAlvoAFrente()
    {
        if (gerente == null) return null;

        Transform melhorAlvo = null;
        float menorDistancia = float.MaxValue;

        foreach (var c in gerente.Classificacao)
        {
            if (c.corpo.gameObject == gameObject) continue;

            Vector3 ate = c.corpo.position - transform.position;
            // Apenas oponentes a frente no sentido do trajeto
            if (Vector3.Dot(ate, transform.forward) > 0f)
            {
                float d = ate.sqrMagnitude;
                if (d < menorDistancia)
                {
                    menorDistancia = d;
                    melhorAlvo = c.corpo.transform;
                }
            }
        }
        return melhorAlvo;
    }

    private void InverterControlesAdversarios()
    {
        if (gerente == null) return;

        foreach (var c in gerente.Classificacao)
        {
            if (c.corpo.gameObject == gameObject) continue;
            IKartCompetidor comp = c.corpo.GetComponent<IKartCompetidor>();
            if (comp != null)
            {
                comp.InverterControles(3.5f);
            }
        }
    }
}
