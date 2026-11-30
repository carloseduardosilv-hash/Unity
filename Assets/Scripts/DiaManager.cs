using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class DiaManager : MonoBehaviour
{
 
    public string proximaCena = "";
    public TMP_Text textoTempo;
    public string mensagemFinal = "FIM DO EXPEDIENTE\n\nVolte para casa.";
    public int horaInicial = 8;
    public float duracaoTelaEncerramento = 4f;

    private float duracaoDoDia = 600f;
    private float tempoRestante;
    private float tempoEncerramento;
    private bool diaAcabou;
    private bool transicaoExecutada;
    private bool expedienteIniciado;
    private int diaAtual;

    public static bool ExpedienteEncerrado => ExpedienteState.Encerrado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void GarantirControlador()
    {
        if (SceneManager.GetActiveScene().name != "Cafeteria_Working_20261126")
            return;

        if (FindAnyObjectByType<DiaManager>() != null)
            return;

        GameObject controlador = new GameObject("DiaManager");
        controlador.AddComponent<DiaManager>();
    }

    void Start()
    {
        Time.timeScale = 1f;
        ExpedienteState.Resetar();
        tempoRestante = Mathf.Max(0f, duracaoDoDia);
        tempoEncerramento = 0f;
        diaAcabou = false;
        transicaoExecutada = false;
        expedienteIniciado = false;
        diaAtual = Mathf.Clamp(PlayerPrefs.GetInt("KafeiDiaAtual", 1), 1, 5);
        AtualizarRelogio();
        Debug.Log("[DIA] Dia " + diaAtual + "/5 aguardando inicio do expediente.");
    }

    public float TempoRestante => tempoRestante;
    public int DiaAtual => diaAtual;
    public bool DiaEncerrado => diaAcabou;
    public bool ExpedienteIniciado => expedienteIniciado;

    void Update()
    {
        if (diaAcabou || ExpedienteState.Bloqueado)
            return;

        if (!expedienteIniciado)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0) ||
                Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0f ||
                Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0f)
            {
                IniciarExpediente();
            }
            return;
        }

        if (Time.timeScale > 0f)
            tempoRestante = Mathf.Max(0f, tempoRestante - Time.unscaledDeltaTime);
        AtualizarRelogio();

        if (tempoRestante <= 0f)
            EncerrarExpediente();
    }

    public void IniciarExpediente()
    {
        if (expedienteIniciado || diaAcabou || ExpedienteState.Bloqueado)
            return;

        expedienteIniciado = true;
        Debug.Log("[DIA] Expediente iniciado: dia " + diaAtual + "/5, 600 segundos reais.");
    }

    void AtualizarRelogio()
    {
        if (textoTempo != null)
        {
            int min = Mathf.FloorToInt(tempoRestante / 60f);
            int seg = Mathf.FloorToInt(tempoRestante % 60f);
            textoTempo.text = min.ToString("00") + ":" + seg.ToString("00");
        }
    }

    void EncerrarExpediente()
    {
        if (diaAcabou)
            return;

        diaAcabou = true;
        tempoRestante = 0f;
        tempoEncerramento = 0f;
        ExpedienteState.Encerrar();
        Debug.Log("[DIA] Dia " + diaAtual + "/5 encerrado; preparando a proxima etapa.");
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        GUIStyle hudStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = Mathf.Max(14, Screen.height / 48),
            fontStyle = FontStyle.Bold
        };
        hudStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(24f, 20f, 260f, 34f), "DIA " + diaAtual + " DE 5", hudStyle);

        float horasDecorridas = (duracaoDoDia - tempoRestante) / duracaoDoDia * 10f;
        int hora = horaInicial + Mathf.FloorToInt(horasDecorridas);
        int minuto = Mathf.FloorToInt((horasDecorridas - Mathf.Floor(horasDecorridas)) * 60f);
        hora = Mathf.Clamp(hora, horaInicial, horaInicial + 10);
        minuto = Mathf.Clamp(minuto, 0, 59);
        GUI.Label(new Rect(24f, 52f, 300f, 34f), "Horário: " + hora.ToString("00") + ":" + minuto.ToString("00"), hudStyle);
        GUI.Label(new Rect(24f, 84f, 300f, 34f), "Cronômetro: " + Mathf.CeilToInt(tempoRestante).ToString("00") + "s", hudStyle);

        if (!expedienteIniciado && !diaAcabou)
            GUI.Label(new Rect(24f, 116f, 420f, 34f), "Mova-se ou aperte E para iniciar", hudStyle);

        if (!diaAcabou)
            return;

        GUIStyle endStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(22, Screen.height / 24),
            fontStyle = FontStyle.Bold
        };
        endStyle.normal.textColor = Color.white;

        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        string mensagem = diaAtual >= 5
            ? "FIM DO EXPEDIENTE\n\nVolte para casa.\n\nENCERRAMENTO FINAL"
            : mensagemFinal;
        GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.3f, Screen.width * 0.8f, Screen.height * 0.25f), mensagem, endStyle);

        if (!transicaoExecutada)
        {
            tempoEncerramento += Time.unscaledDeltaTime;
            if (tempoEncerramento >= duracaoTelaEncerramento)
            {
                transicaoExecutada = true;
                AvancarDia();
            }
        }
    }

    void AvancarDia()
    {
        Time.timeScale = 1f;

        if (diaAtual >= 5)
        {
            PlayerPrefs.SetInt("KafeiDiaAtual", 1);
            PlayerPrefs.Save();
            ExpedienteState.AtivarGameOver();
            Debug.Log("[DIA] Quinto dia concluido. Expediente encerrado definitivamente.");
            return;
        }

        PlayerPrefs.SetInt("KafeiDiaAtual", diaAtual + 1);
        PlayerPrefs.Save();
        Debug.Log("[DIA] Avancando para o dia " + (diaAtual + 1) + "/5.");
        SceneManager.LoadScene(string.IsNullOrWhiteSpace(proximaCena) ? "Cafeteria_Working_20261126" : proximaCena);
    }

    void OnDestroy()
    {
        // Nunca deixe o estado estático ou o pause da cafeteria contaminar outra cena.
        Time.timeScale = 1f;
        ExpedienteState.Resetar();
    }
}

public static class ExpedienteState
{
    public static bool Encerrado { get; private set; }
    public static bool GameOver { get; private set; }
    public static bool Bloqueado => Encerrado || GameOver;
    public static void Resetar() { Encerrado = false; GameOver = false; }
    public static void Encerrar() { Encerrado = true; }
    public static void AtivarGameOver() { GameOver = true; }
}