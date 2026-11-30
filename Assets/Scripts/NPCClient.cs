using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TMPro;

public class NPCClient : MonoBehaviour
{
    [Header("Pedido")]
    public DrinkRecipe requestedRecipe;

    [Header("Sistema de preparo")]
    public DrinkPreparation preparation;

    [Header("Dialogo")]
    public TMP_Text dialogueText;
    public GameObject dialoguePanel;

    [Header("Movimento")]
    public NavMeshAgent agent;
    public Transform counterPoint;
    public bool goToCounterOnStart = true;
    public Transform exitPoint;
    public bool leaveAfterDelivery = true;

    [Header("Estado")]
    public bool orderTaken = false;
    public bool hasReceivedDrink = false;
    public bool lastDrinkWasCorrect = false;

    private bool isLeaving = false;
    private bool hasReachedCounter = false;
    private float orderDeadline;
    private bool countedForCleaning;

    void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (preparation == null)
            preparation = PlayerCafeInteraction.SharedPreparation;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (goToCounterOnStart)
            GoToCounter();
    }

    void Update()
    {
        if (ExpedienteState.Bloqueado)
        {
            if (agent != null)
                agent.isStopped = true;
            return;
        }

        if (orderTaken && !hasReceivedDrink && Time.time >= orderDeadline)
        {
            StressMeterController stress = FindFirstObjectByType<StressMeterController>();
            if (stress != null) stress.AddStress(25f);
            StartLeaving();
            Debug.Log("[CLIENTES] Pedido expirou; cliente deixando o balcao.");
            return;
        }

        CheckCounterArrival();
        CheckExit();
    }

    // Movimentacao ate o balcao
    void GoToCounter()
    {
        if (agent == null || counterPoint == null)
        {
            Debug.LogError("NPC: Configure o Agent e Counter Point!");
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("NPC: Nao esta sobre a NavMesh!");
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(counterPoint.position);
    }

    // Apenas para o NPC ao chegar no balcao.
    // NAO abre dialogo e NAO registra pedido.
    void CheckCounterArrival()
    {
        if (hasReachedCounter || isLeaving)
            return;

        if (agent == null || counterPoint == null)
            return;

        if (agent.pathPending)
            return;

        float distanceToCounter = Vector3.Distance(transform.position, counterPoint.position);
        if (!agent.hasPath && distanceToCounter > agent.stoppingDistance + 0.35f)
            return;

        if ((!agent.pathPending && agent.hasPath && agent.remainingDistance <= agent.stoppingDistance + 0.2f) ||
            distanceToCounter <= agent.stoppingDistance + 0.35f)
        {
            hasReachedCounter = true;
            agent.isStopped = true;

            Debug.Log("NPC aguardando interacao do jogador.");
        }
    }

    // Chamado pelo Player quando apertar E
    public void Interact()
    {
        if (hasReceivedDrink || orderTaken)
            return;

        InteragirPlayer();
    }

    // Registra o pedido somente ao interagir
    public bool InteragirPlayer()
    {
        DrinkPreparation playerPreparation =
            PlayerCafeInteraction.SharedPreparation;

        if (playerPreparation == null)
        {
            Debug.LogError("NPC: DrinkPreparation nao encontrado!");
            return false;
        }

        return InteragirPlayer(playerPreparation);
    }

    public bool InteragirPlayer(DrinkPreparation playerPreparation)
    {
        if (hasReceivedDrink || orderTaken)
            return false;

        if (!hasReachedCounter || isLeaving)
        {
            Debug.Log("NPC: cliente ainda nao chegou ao balcao.");
            return false;
        }

        if (requestedRecipe == null)
        {
            Debug.LogError("NPC: Nenhuma receita atribuida!");
            return false;
        }

        if (playerPreparation == null)
        {
            Debug.LogError("NPC: DrinkPreparation nao encontrado!");
            return false;
        }

        if (!playerPreparation.SetRecipe(requestedRecipe))
        {
            Debug.LogError("NPC: Nao foi possivel registrar a receita!");
            return false;
        }

        preparation = playerPreparation;
        orderTaken = true;
        orderDeadline = Time.time + 25f;

        ShowOrder();

        Debug.Log("Pedido iniciado: " + requestedRecipe.drinkName);
        Debug.Log("[CLIENTES] Pedido aceito: " + requestedRecipe.drinkName);

        return true;
    }

    // Abre o dialogo e mostra o pedido
    void ShowOrder()
    {
        if (requestedRecipe == null)
            return;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(true);

        if (dialogueText != null)
        {
            dialogueText.text =
                "Ola! Quero um " +
                requestedRecipe.drinkName + "!";
        }
        else
        {
            Debug.LogError("NPC: Dialogue Text nao configurado!");
        }
    }

    // Recebe e avalia a bebida
    public bool ReceiveDrink(DrinkPreparation deliveredDrink)
    {
        if (hasReceivedDrink || !orderTaken)
            return false;

        if (deliveredDrink == null || !deliveredDrink.IsReady)
            return false;

        bool correctRecipe =
            deliveredDrink.currentRecipe == requestedRecipe;

        bool correctIngredients =
            IngredientsMatchRecipe(deliveredDrink);

        bool correctActions = true;

        foreach (DrinkStep step in requestedRecipe.steps)
        {
            if (step.action == DrinkAction.Mix &&
                !deliveredDrink.isMixed)
            {
                correctActions = false;
            }

            if (step.action == DrinkAction.PutLid &&
                !deliveredDrink.hasLid)
            {
                correctActions = false;
            }
        }

        lastDrinkWasCorrect =
            correctRecipe &&
            correctIngredients &&
            correctActions;

        if (lastDrinkWasCorrect)
        {
            if (dialogueText != null)
                dialogueText.text = "Muito obrigado!";
        }
        else
        {
            if (dialogueText != null)
                dialogueText.text = "Esse nao era meu pedido!";
        }

        hasReceivedDrink = true;
        StressMeterController stressMeter = FindFirstObjectByType<StressMeterController>();
        if (stressMeter != null)
            stressMeter.AddStress(lastDrinkWasCorrect ? -10f : 15f);
        RegistrarCicloDoCliente();
        Debug.Log("[CLIENTES] Entrega concluida. Correta=" + lastDrinkWasCorrect);

        if (leaveAfterDelivery)
            StartLeaving();

        return true;
    }

    void RegistrarCicloDoCliente()
    {
        if (countedForCleaning)
            return;

        countedForCleaning = true;
        SistemaLimpezaCafeteria limpeza = FindFirstObjectByType<SistemaLimpezaCafeteria>();
        if (limpeza != null)
            limpeza.RegistrarClienteAtendido();
    }

    // Confere ingredientes e ordem
    bool IngredientsMatchRecipe(DrinkPreparation drink)
    {
        List<string> expectedIngredients = new List<string>();

        foreach (DrinkStep step in requestedRecipe.steps)
        {
            if (step.action == DrinkAction.Add)
                expectedIngredients.Add(step.ingredientName);
        }

        if (expectedIngredients.Count != drink.AddedIngredients.Count)
            return false;

        for (int i = 0; i < expectedIngredients.Count; i++)
        {
            if (!string.Equals(
                expectedIngredients[i],
                drink.AddedIngredients[i],
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    // Vai embora
    void StartLeaving()
    {
        if (agent == null || exitPoint == null)
        {
            Debug.LogWarning("NPC: Configure Agent e Exit Point!");
            return;
        }

        if (!agent.isOnNavMesh)
            return;

        isLeaving = true;
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
        agent.isStopped = false;
        agent.SetDestination(exitPoint.position);
    }

    // Verifica se chegou na saida
    void CheckExit()
    {
        if (!isLeaving || agent == null)
            return;

        if (agent.pathPending || !agent.hasPath)
            return;

        if (agent.remainingDistance <= agent.stoppingDistance + 0.15f)
        {
            Debug.Log("[CLIENTES] Cliente saiu da fila.");
            Destroy(gameObject);
        }
    }
}