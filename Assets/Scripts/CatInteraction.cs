using UnityEngine;


public class CatInteraction : MonoBehaviour
{
    [Header("Configurações do Gato")]
    public string catName = "Gatinho";
    public float stressReduction = 10f; // Quanto o estresse vai diminuir

    [Header("Usos Limitados")]
    public int maxUses = 3;             // Quantas vezes o jogador pode usar o gato
    private int currentUses;


    private StressMeterController stressMeter;


    void Start()
    {
        currentUses = maxUses;

        // Sintaxe atualizada da Unity para evitar o aviso no Console
        stressMeter = FindFirstObjectByType<StressMeterController>();


        if (stressMeter == null)
        {
            Debug.LogWarning("StressMeterController não foi encontrado na cena!");
        }
    }


    // Método chamado pelo script do Player quando o jogador olha para o gato e aperta 'E'
    public void Interact()
    {
        if (ExpedienteState.Bloqueado)
            return;

        if (stressMeter == null) return;


        if (currentUses > 0)
        {
            // Diminui o estresse (o que automaticamente atualiza os emojis na tela)
            stressMeter.RemoveStress(stressReduction);


            currentUses--;
            Debug.Log($"Você acariciou o {catName}! Usos restantes: {currentUses}/{maxUses}");
        }
        else
        {
            Debug.Log($"{catName} já foi acariciado muitas vezes e quer descansar!");
        }
    }


}