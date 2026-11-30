
using UnityEngine;

public class PortaDuplaInterativa : MonoBehaviour
{
    [Header("Jogador")]
    public Transform jogador;

    [Header("Portas")]
    public Transform pivotEsquerda;
    public Transform pivotDireita;

    [Header("Configuracoes")]
    public float distanciaInteracao = 3f;
    public float anguloAbertura = 90f;
    public float velocidade = 120f;

    private bool aberta = false;

    private Quaternion esquerdaFechada;
    private Quaternion direitaFechada;

    private Quaternion esquerdaAberta;
    private Quaternion direitaAberta;

    void Start()
    {
        if (pivotEsquerda == null || pivotDireita == null)
        {
            Debug.LogError("Configure os dois pivots!");
            enabled = false;
            return;
        }

        esquerdaFechada = pivotEsquerda.localRotation;
        direitaFechada = pivotDireita.localRotation;

        esquerdaAberta = esquerdaFechada *
            Quaternion.Euler(0, -anguloAbertura, 0);

        direitaAberta = direitaFechada *
            Quaternion.Euler(0, anguloAbertura, 0);
    }

    void Update()
    {
        if (jogador == null) return;

        Vector3 centro = (
            pivotEsquerda.position +
            pivotDireita.position
        ) / 2f;

        float distancia = Vector3.Distance(
            jogador.position,
            centro
        );

        if (distancia <= distanciaInteracao &&
            Input.GetKeyDown(KeyCode.E))
        {
            aberta = !aberta;
        }

        Quaternion destinoEsquerda = aberta
            ? esquerdaAberta
            : esquerdaFechada;

        Quaternion destinoDireita = aberta
            ? direitaAberta
            : direitaFechada;

        pivotEsquerda.localRotation =
            Quaternion.RotateTowards(
                pivotEsquerda.localRotation,
                destinoEsquerda,
                velocidade * Time.deltaTime
            );

        pivotDireita.localRotation =
            Quaternion.RotateTowards(
                pivotDireita.localRotation,
                destinoDireita,
                velocidade * Time.deltaTime
            );
    }
}
