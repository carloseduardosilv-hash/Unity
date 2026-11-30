
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerCafeInteraction : MonoBehaviour
{
    // Referência compartilhada para os NPCs acessarem
    // o sistema de preparo do jogador.
    public static DrinkPreparation SharedPreparation { get; private set; }

    [Header("Câmera")]
    public Camera playerCamera;

    [Header("Interface")]
    public Image progressCircle;

    [Header("Entrega")]
    public DrinkDelivery drinkDelivery;

    [Header("Sistema de preparo")]
    public DrinkPreparation drinkPreparation;

    [Header("Configuração")]
    public float interactionDistance = 3f;
    public float interactionDuration = 2f;

    [Header("Progresso")]
    [Range(0f, 1f)]
    public float interactionProgress = 0f;

    private CafeInteractable currentInteractable;
    private NPC currentNpc;
    private NPCClient currentClient;
    private Coroutine interactionCoroutine;

    private bool InputHeld => Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);

    // Executado antes do Start.
    void Awake()
    {
        if (SceneManager.GetActiveScene().name != "Cafeteria_Working_20261126")
        {
            enabled = false;
            SharedPreparation = null;
            return;
        }

        // Encontra o sistema de preparo no próprio Player.
        if (drinkPreparation == null)
            drinkPreparation = GetComponent<DrinkPreparation>();

        // Encontra o sistema de entrega no próprio Player.
        if (drinkDelivery == null)
            drinkDelivery = GetComponent<DrinkDelivery>();

        // Disponibiliza o preparo para os NPCs.
        SharedPreparation = drinkPreparation;

        // Evita que o fluxo legado do copo concorra com o atendimento atual.
        InteracaoJogador legado = GetComponent<InteracaoJogador>();
        if (legado != null)
            legado.enabled = false;
    }

    void Start()
    {
        // Conecta a preparação ao sistema de entrega.
        if (drinkDelivery != null && drinkPreparation != null)
        {
            drinkDelivery.preparation = drinkPreparation;
        }

        if (drinkPreparation == null)
            Debug.LogError("DrinkPreparation não encontrado no Player!");

        if (drinkDelivery == null)
            Debug.LogError("DrinkDelivery não encontrado no Player!");

        // Configura o círculo de progresso.
        if (progressCircle != null)
        {
            progressCircle.type = Image.Type.Filled;
            progressCircle.fillMethod = Image.FillMethod.Radial360;
            progressCircle.fillAmount = 0f;
            progressCircle.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (ExpedienteState.Bloqueado)
        {
            CancelInteraction();
            return;
        }

        // E é a interação principal: pedido, preparo e entrega.
        if (Input.GetKeyDown(KeyCode.E))
            StartInteraction();

        // Botão esquerdo inicia a interação.
        if (Input.GetMouseButtonDown(0) &&
            interactionCoroutine == null)
        {
            StartInteraction();
        }

        if (Input.GetMouseButtonUp(0))
            CancelInteraction();
    }

    void InteractWithTarget()
    {
        if (playerCamera == null || interactionCoroutine != null)
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            return;

        NPC npc = hit.collider.GetComponentInParent<NPC>();
        if (npc != null)
        {
            npc.InteragirPlayer(drinkPreparation);
            return;
        }

        NPCClient client = hit.collider.GetComponentInParent<NPCClient>();
        if (client != null)
        {
            client.InteragirPlayer(drinkPreparation);
            return;
        }

        CafeInteractable interactable = hit.collider.GetComponentInParent<CafeInteractable>();
        if (interactable != null)
        {
            interactable.preparation = drinkPreparation;
            interactable.Interact();
        }
    }

    // Inicia a interação com NPC ou objeto.
    void StartInteraction()
    {
        if (playerCamera == null)
        {
            Debug.LogError("Câmera não configurada!");
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            Debug.Log("Não encontrou nenhum objeto");
            return;
        }

        Debug.Log("Objeto encontrado: " + hit.collider.name);

        NPC npc = hit.collider.GetComponentInParent<NPC>();

        if (npc != null)
        {
            currentNpc = npc;
            interactionCoroutine = StartCoroutine(HoldInteraction());
            return;
        }

        NPCClient client = hit.collider.GetComponentInParent<NPCClient>();
        if (client != null)
        {
            if (!client.orderTaken)
            {
                client.InteragirPlayer(drinkPreparation);
                return;
            }

            currentClient = client;
            interactionCoroutine = StartCoroutine(HoldInteraction());
            return;
        }

        CafeInteractable interactable =
            hit.collider.GetComponentInParent<CafeInteractable>();

        if (interactable == null)
            return;

        currentInteractable = interactable;
        interactionCoroutine = StartCoroutine(HoldInteraction());
    }

    // Mantém a interação enquanto o botão estiver pressionado.
    IEnumerator HoldInteraction()
    {
        float elapsedTime = 0f;
        interactionProgress = 0f;

        if (progressCircle != null)
        {
            progressCircle.gameObject.SetActive(true);
            progressCircle.fillAmount = 0f;
        }

        while (elapsedTime < interactionDuration)
        {
            if (!InputHeld || !IsStillLookingAtTarget())
            {
                interactionCoroutine = null;
                currentInteractable = null;
                currentNpc = null;
                currentClient = null;

                HideProgress();

                Debug.Log("Interação cancelada!");
                yield break;
            }

            elapsedTime += Time.deltaTime;

            interactionProgress = Mathf.Clamp01(
                elapsedTime / interactionDuration
            );

            if (progressCircle != null)
                progressCircle.fillAmount = interactionProgress;

            yield return null;
        }

        CafeInteractable interactable = currentInteractable;
        NPC npc = currentNpc;
        NPCClient client = currentClient;

        interactionCoroutine = null;
        currentInteractable = null;
        currentNpc = null;
        currentClient = null;

        HideProgress();

        // Entrega a bebida ao NPC.
        if (npc != null)
        {
            if (drinkDelivery != null)
                drinkDelivery.DeliverTo(npc);
            else
                Debug.LogWarning("DrinkDelivery não configurado!");
        }
        else if (client != null)
        {
            if (drinkDelivery != null)
                drinkDelivery.DeliverTo(client);
            else
                Debug.LogWarning("DrinkDelivery não configurado!");
        }
        // Interage com objetos de preparo.
        else if (interactable != null)
        {
            if (drinkPreparation == null)
            {
                Debug.LogError("DrinkPreparation não encontrado!");
                yield break;
            }

            interactable.preparation = drinkPreparation;
            interactable.Interact();
        }
    }

    void OnGUI()
    {
        if (ExpedienteState.Bloqueado || playerCamera == null)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(16, Screen.height / 45),
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;

        if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
            out RaycastHit hit, interactionDistance))
        {
            if (hit.collider.GetComponentInParent<NPCClient>() != null ||
                hit.collider.GetComponentInParent<CafeInteractable>() != null)
            {
                GUI.Label(new Rect(Screen.width * 0.3f, Screen.height * 0.82f,
                    Screen.width * 0.4f, 36f), "Aperte E para interagir", style);
            }
        }

        if (drinkPreparation != null && drinkPreparation.currentRecipe != null)
        {
            GUIStyle recipeStyle = new GUIStyle(style)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = Mathf.Max(13, Screen.height / 65)
            };
            string receita = "RECEITA: " + drinkPreparation.currentRecipe.drinkName + "\n";
            for (int i = 0; i < drinkPreparation.currentRecipe.steps.Length; i++)
            {
                DrinkStep step = drinkPreparation.currentRecipe.steps[i];
                string marcador = i < drinkPreparation.currentStep ? "✓" : i == drinkPreparation.currentStep ? ">" : "-";
                receita += marcador + " " + step.action;
                if (step.action == DrinkAction.Add)
                    receita += ": " + step.ingredientName;
                receita += "\n";
            }
            GUI.Label(new Rect(24f, Screen.height - 190f, 360f, 170f), receita, recipeStyle);
        }
    }

    // Verifica se continua olhando para o alvo.
    bool IsStillLookingAtTarget()
    {
        if (playerCamera == null)
            return false;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            return false;

        if (currentNpc != null)
        {
            NPC target = hit.collider.GetComponentInParent<NPC>();
            return target == currentNpc;
        }

        if (currentClient != null)
        {
            NPCClient target = hit.collider.GetComponentInParent<NPCClient>();
            return target == currentClient;
        }

        CafeInteractable targetInteractable =
            hit.collider.GetComponentInParent<CafeInteractable>();

        return targetInteractable == currentInteractable;
    }

    // Cancela a interação.
    void CancelInteraction()
    {
        if (interactionCoroutine == null)
            return;

        StopCoroutine(interactionCoroutine);
        interactionCoroutine = null;

        currentInteractable = null;
        currentNpc = null;
        currentClient = null;

        HideProgress();

        Debug.Log("Interação cancelada!");
    }

    // Esconde o círculo de progresso.
    void HideProgress()
    {
        interactionProgress = 0f;

        if (progressCircle != null)
        {
            progressCircle.fillAmount = 0f;
            progressCircle.gameObject.SetActive(false);
        }
    }

    // Solicita o pedido do NPC usando E.
    void RequestOrderFromNPC()
    {
        if (playerCamera == null)
            return;

        if (drinkPreparation == null)
        {
            Debug.LogError("DrinkPreparation não configurado!");
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            return;

        NPC npc = hit.collider.GetComponentInParent<NPC>();

        if (npc == null)
            return;

        npc.InteragirPlayer(drinkPreparation);
    }

    // Limpa a referência quando o Player é destruído.
    void OnDestroy()
    {
        if (SharedPreparation == drinkPreparation)
            SharedPreparation = null;
    }
}
