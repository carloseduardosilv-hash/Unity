using UnityEngine;

public class CafeCustomerSpawner : MonoBehaviour
{
    public int maximoDeClientes = 2;
    public float atrasoEntreClientes = 1f;
    public Transform pontoSpawn;
    public Transform pontoBalcao;
    public Transform pontoSaida;

    private NPCClient modelo;
    private float proximoSpawn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void GarantirSpawner()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Cafeteria_Working_20261126")
            return;

        if (ExpedienteState.Bloqueado || FindAnyObjectByType<CafeCustomerSpawner>() != null)
            return;

        GameObject objeto = new GameObject("CafeCustomerSpawner");
        objeto.AddComponent<CafeCustomerSpawner>();
    }

    void Start()
    {
        if (pontoSpawn == null)
            pontoSpawn = EncontrarPonto("Spawn");
        if (pontoBalcao == null)
            pontoBalcao = EncontrarPonto("PontoBalcao");
        if (pontoSaida == null)
            pontoSaida = EncontrarPonto("PontoSaida");

        NPCClient[] clientes = FindObjectsByType<NPCClient>(FindObjectsSortMode.None);
        if (clientes.Length > 0)
            modelo = clientes[0];

        proximoSpawn = Time.time + atrasoEntreClientes;
        Debug.Log("[CLIENTES] Spawner ativo. Modelo=" + (modelo != null ? modelo.name : "nenhum") + ", limite=" + maximoDeClientes);
    }

    void Update()
    {
        DiaManager dia = FindFirstObjectByType<DiaManager>();
        if (ExpedienteState.Bloqueado || dia == null || !dia.ExpedienteIniciado || modelo == null || Time.time < proximoSpawn)
            return;

        NPCClient[] clientes = FindObjectsByType<NPCClient>(FindObjectsSortMode.None);
        if (clientes.Length < maximoDeClientes)
        {
            CriarCliente();
            proximoSpawn = Time.time + atrasoEntreClientes;
        }
    }

    void CriarCliente()
    {
        Vector3 posicao = pontoSpawn != null ? pontoSpawn.position : modelo.transform.position;
        Quaternion rotacao = pontoSpawn != null ? pontoSpawn.rotation : modelo.transform.rotation;
        NPCClient cliente = Instantiate(modelo, posicao, rotacao);
        cliente.name = "NPC_Cliente_Runtime";
        cliente.orderTaken = false;
        cliente.hasReceivedDrink = false;
        cliente.lastDrinkWasCorrect = false;
        cliente.counterPoint = pontoBalcao;
        cliente.exitPoint = pontoSaida;
        cliente.goToCounterOnStart = true;

        Debug.Log("[CLIENTES] Cliente chegou e foi encaminhado ao balcao.");

        if (cliente.agent != null && cliente.agent.isOnNavMesh)
            cliente.agent.Warp(posicao);
    }

    Transform EncontrarPonto(string nome)
    {
        GameObject objeto = GameObject.Find(nome);
        return objeto != null ? objeto.transform : null;
    }
}
