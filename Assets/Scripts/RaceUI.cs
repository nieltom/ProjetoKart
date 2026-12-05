using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD completo estilo Mario Kart:
/// - Posicao e volta no canto superior direito.
/// - Slot de Power-Up com animacao de roleta e indicacao de uso.
/// - Velocimetro em KM/H.
/// - Indicadores de Drift, Boost, Alerta de Controles Invertidos e Off-Track.
/// - Tempo de corrida em tempo real.
/// - Contagem regressiva no centro e placar final com botao Reiniciar.
/// </summary>
public class RaceUI : MonoBehaviour
{
    [Header("Gerente")]
    [SerializeField] private RaceManager gerente;

    [Header("HUD Superior Direito")]
    [SerializeField] private Text textoPosicao;
    [SerializeField] private Text textoVolta;

    [Header("Centro da Tela")]
    [SerializeField] private Text textoContagem;

    [Header("Placar Final")]
    [SerializeField] private GameObject painelFinal;
    [SerializeField] private Text textoResultado;
    [SerializeField] private Text colunaPosicao;
    [SerializeField] private Text colunaNome;
    [SerializeField] private Text colunaTempo;
    [SerializeField] private Text colunaVoltas;
    [SerializeField] private Button botaoReiniciar;

    private Text textoVelocimetro;
    private Text textoItemSlot;
    private Text textoEfeitoStatus;
    private Text textoTempoCorrida;
    private bool placarMontado;
    private float roletaTimerVisual;
    private int roletaIndice;

    private readonly string[] nomesItensRoleta = {
        "TURBO", "CASCO VERDE", "CASCO VERMELHO", "BOMBA", "ESTRELA", "BANANA", "MEGA TURBO", "INVERSAO"
    };

    private void Awake()
    {
        if (painelFinal != null) painelFinal.SetActive(false);
        if (botaoReiniciar != null) botaoReiniciar.onClick.AddListener(AoClicarReiniciar);
        CriarElementosHudAdicionais();
    }

    private void CriarElementosHudAdicionais()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Font fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        textoItemSlot = CriarTexto(canvas, "TextoItemSlot", 28, FontStyle.Bold, TextAnchor.UpperLeft,
            Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(30f, -30f), new Vector2(400f, 100f), fonte);

        textoVelocimetro = CriarTexto(canvas, "TextoVelocimetro", 38, FontStyle.Bold, TextAnchor.LowerRight,
            new Color(1f, 0.9f, 0.2f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-30f, 30f), new Vector2(300f, 60f), fonte);

        textoEfeitoStatus = CriarTexto(canvas, "TextoEfeitoStatus", 32, FontStyle.Bold, TextAnchor.MiddleCenter,
            Color.yellow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 40f), new Vector2(500f, 60f), fonte);

        textoTempoCorrida = CriarTexto(canvas, "TextoTempoCorrida", 26, FontStyle.Normal, TextAnchor.UpperCenter,
            new Color(0.9f, 0.9f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -10f), new Vector2(240f, 50f), fonte);

        // 5. Minimapa da pista
        if (FindFirstObjectByType<Minimap>() == null)
        {
            GameObject mmObj = new GameObject("MinimapController");
            mmObj.transform.SetParent(canvas.transform, false);
            mmObj.AddComponent<Minimap>();
        }
    }

    private Text CriarTexto(Canvas canvas, string nome, int tamanho, FontStyle estilo, TextAnchor ancoragem,
        Color cor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 posicao, Vector2 tamanhoRect, Font fonte)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(canvas.transform, false);
        Text t = go.AddComponent<Text>();
        t.font = fonte;
        t.fontSize = tamanho;
        t.fontStyle = estilo;
        t.alignment = ancoragem;
        t.color = cor;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanhoRect;
        return t;
    }

    private void Update()
    {
        if (gerente == null) return;

        AtualizarContagem();
        AtualizarHud();
        AtualizarItensEVelocimetro();
        AtualizarTempoCorrida();

        if (gerente.Estado == RaceManager.EstadoCorrida.Encerrada)
        {
            if (!placarMontado) MostrarPlacarFinal();
        }
        else if (placarMontado)
        {
            placarMontado = false;
            if (painelFinal != null) painelFinal.SetActive(false);
        }
    }

    private void AtualizarContagem()
    {
        if (textoContagem == null) return;
        string texto = gerente.TextoDaContagem;
        textoContagem.text = texto;
        textoContagem.enabled = !string.IsNullOrEmpty(texto);
    }

    private void AtualizarHud()
    {
        RaceManager.Corredor jogador = gerente.Jogador;
        if (jogador == null) return;

        if (textoPosicao != null)
            textoPosicao.text = RaceManager.SufixoPosicao(jogador.posicao) + " / " + gerente.TotalDeKarts;

        if (textoVolta != null)
        {
            int voltaAtual = Mathf.Clamp(jogador.voltas + 1, 1, gerente.TotalVoltas);
            if (jogador.terminou) voltaAtual = gerente.TotalVoltas;
            textoVolta.text = "Volta " + voltaAtual + "/" + gerente.TotalVoltas;
        }
    }

    private void AtualizarTempoCorrida()
    {
        if (textoTempoCorrida == null) return;
        RaceManager.Corredor jogador = gerente.Jogador;
        if (jogador == null) return;

        if (gerente.Estado != RaceManager.EstadoCorrida.Contagem)
            textoTempoCorrida.text = RaceManager.FormatarTempo(jogador.tempoTotal);
        else
            textoTempoCorrida.text = string.Empty;
    }

    private void AtualizarItensEVelocimetro()
    {
        RaceManager.Corredor jogador = gerente.Jogador;
        if (jogador == null) return;

        KartController controle = jogador.controle;
        KartItemUser itemUser = jogador.itemUser;

        if (textoVelocimetro != null && controle != null)
        {
            int kmh = Mathf.RoundToInt(controle.VelocidadeAtual * 3.6f);
            textoVelocimetro.text = kmh + " KM/H";
        }

        if (textoItemSlot != null && itemUser != null)
        {
            if (itemUser.EmRoleta)
            {
                roletaTimerVisual += Time.deltaTime;
                if (roletaTimerVisual > 0.08f)
                {
                    roletaTimerVisual = 0f;
                    roletaIndice = (roletaIndice + 1) % nomesItensRoleta.Length;
                }
                textoItemSlot.text = "<color=#FFFF00>[?] " + nomesItensRoleta[roletaIndice] + "...</color>";
            }
            else if (itemUser.ItemAtual != TipoItem.Nenhum)
            {
                string nomeFormatado = ObterNomeItemFormatado(itemUser.ItemAtual);
                textoItemSlot.text = nomeFormatado + "\n<size=18><color=#D0D0D0>[E]: Usar</color></size>";
            }
            else
            {
                textoItemSlot.text = "<color=#808080>[ITEM: VAZIO]</color>";
            }
        }

        if (textoEfeitoStatus != null && controle != null)
        {
            if (controle.ControlesInvertidos)
                textoEfeitoStatus.text = "<color=#FF33CC>CONTROLES INVERTIDOS!</color>";
            else if (controle.EstaRodando)
                textoEfeitoStatus.text = "<color=#FF4444>RODOU!</color>";
            else if (controle.TempoBoostRestante > 0f)
                textoEfeitoStatus.text = "<color=#FF9900>TURBO ATIVO!</color>";
            else if (controle.EstaInvulneravel)
                textoEfeitoStatus.text = "<color=#FFD700>INVULNERAVEL</color>";
            else if (controle.EmDrift)
            {
                string corHex = "#00FFFF";
                string nivelNome = "MINI-TURBO";
                if (controle.NivelDrift == 2) { corHex = "#FF8800"; nivelNome = "SUPER MINI-TURBO!"; }
                else if (controle.NivelDrift == 3) { corHex = "#CC00FF"; nivelNome = "ULTRA MINI-TURBO!!"; }
                textoEfeitoStatus.text = string.Format("<color={0}>DRIFT: {1}</color>", corHex, nivelNome);
            }
            else if (jogador.tempoForaDaPista > 0.5f)
                textoEfeitoStatus.text = "<color=#FF6600>FORA DA PISTA!</color>";
            else
                textoEfeitoStatus.text = string.Empty;
        }
    }

    private string ObterNomeItemFormatado(TipoItem tipo)
    {
        switch (tipo)
        {
            case TipoItem.Turbo: return "<color=#FF4444>TURBO</color>";
            case TipoItem.MegaTurbo: return "<color=#FFD700>MEGA TURBO</color>";
            case TipoItem.ProjetilVerde: return "<color=#33FF33>CASCO VERDE</color>";
            case TipoItem.CascoVermelho: return "<color=#FF2222>CASCO VERMELHO</color>";
            case TipoItem.Bomba: return "<color=#FFA500>BOMBA</color>";
            case TipoItem.EscudoEstrela: return "<color=#FFFF33>ESTRELA</color>";
            case TipoItem.Banana: return "<color=#FFE600>BANANA</color>";
            case TipoItem.InversaoControles: return "<color=#9933FF>INVERSAO</color>";
            default: return string.Empty;
        }
    }

    private void MostrarPlacarFinal()
    {
        placarMontado = true;
        if (painelFinal != null) painelFinal.SetActive(true);

        RaceManager.Corredor jogador = gerente.Jogador;
        if (textoResultado != null && jogador != null)
        {
            bool venceu = jogador.posicao == 1;
            textoResultado.text = venceu ? "VOCE VENCEU!" :
                "VOCE FICOU EM " + RaceManager.SufixoPosicao(jogador.posicao) + " LUGAR";
            textoResultado.color = venceu ? new Color(1f, 0.85f, 0.2f) : new Color(0.9f, 0.9f, 0.95f);
        }

        var pos = new StringBuilder();
        var nomes = new StringBuilder();
        var tempos = new StringBuilder();
        var voltas = new StringBuilder();

        foreach (RaceManager.Corredor c in gerente.Classificacao)
        {
            string abre, fecha = "</color>";
            if (c.posicao == 1) abre = "<color=#FFD633>";
            else if (!c.terminou) abre = "<color=#8C93A3>";
            else abre = "<color=#FFFFFF>";

            pos.AppendLine(abre + RaceManager.SufixoPosicao(c.posicao) + fecha);
            nomes.AppendLine(abre + c.nome + (c.ehJogador ? "  (voce)" : string.Empty) + fecha);
            tempos.AppendLine(abre + RaceManager.FormatarTempo(c.tempoTotal) + fecha);
            voltas.AppendLine(abre + c.voltas + "/" + gerente.TotalVoltas + fecha);
        }

        if (colunaPosicao != null) colunaPosicao.text = pos.ToString();
        if (colunaNome != null) colunaNome.text = nomes.ToString();
        if (colunaTempo != null) colunaTempo.text = tempos.ToString();
        if (colunaVoltas != null) colunaVoltas.text = voltas.ToString();
    }

    private void AoClicarReiniciar()
    {
        if (gerente == null) return;
        placarMontado = false;
        if (painelFinal != null) painelFinal.SetActive(false);
        gerente.ReiniciarCorrida();
    }
}
