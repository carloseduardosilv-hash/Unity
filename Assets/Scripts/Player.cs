using System.Net.Sockets;
using UnityEngine;
using UnityEngine.InputSystem.Interactions;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    private CharacterController controller;
    private Camera mainCamera;

    [Header("Movimentacao")]
    public float forwardSpeed = 5f;
    public float strafeSpeed = 5f;

    [Header("Pulo e Gravidade")]
    public float maxJumpHeigth = 2f;
    public float timeToMaxHeight = 0.5f;

    [Header("Controle da Introducao")]
    public bool bloquearControles = false;

    [Header("Interacao (Raycast)")]
    public float interactDistance = 3f;
    public KeyCode interactKey = KeyCode.E;

    private float gravity;
    private float jumpSpeed;
    private float verticalSpeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        mainCamera = Camera.main;

        gravity = (-2f * maxJumpHeigth) /
                  (timeToMaxHeight * timeToMaxHeight);

        jumpSpeed = (2f * maxJumpHeigth) /
                    timeToMaxHeight;
    }

    void Update()
    {
        // Interacao
        if (!bloquearControles && Input.GetKeyDown(interactKey))
        {
            TryInteract();
        }

        // Movimentacao
        float forwardInput = bloquearControles
            ? 0f
            : Input.GetAxisRaw("Vertical");

        float strafeInput = bloquearControles
            ? 0f
            : Input.GetAxisRaw("Horizontal");

        Vector3 forward = forwardInput * forwardSpeed * transform.forward;
        Vector3 strafe = strafeInput * strafeSpeed * transform.right;

        // Gravidade
        if (controller.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }

        // Pulo
        if (!bloquearControles &&
            Input.GetKeyDown(KeyCode.Space) &&
            controller.isGrounded)
        {
            verticalSpeed = jumpSpeed;
        }

        verticalSpeed += gravity * Time.deltaTime;

        Vector3 vertical = Vector3.up * verticalSpeed;

        // Movimento combinado
        Vector3 finalVelocity = forward + strafe + vertical;

        CollisionFlags flags = controller.Move(finalVelocity * Time.deltaTime);

        // Impede subir ao bater a cabeca
        if (verticalSpeed > 0f &&
            (flags & CollisionFlags.Above) != 0)
        {
            verticalSpeed = 0f;
        }

        // Ajuste ao tocar o chao
        if ((flags & CollisionFlags.Below) != 0 &&
            verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }
    }

    // Interacao por Raycast
    void TryInteract()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Ray ray = new Ray(
            mainCamera.transform.position,
            mainCamera.transform.forward
        );

        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, interactDistance))
        {
            Debug.Log("Raycast atingiu: " + hit.collider.name);

            // Interacao com o gato
            CatInteraction cat =
                hit.collider.GetComponentInParent<CatInteraction>();

            if (cat != null)
            {
                cat.Interact();
                return;
            }

            // Interacao com NPC
            NPCClient npc =
                hit.collider.GetComponentInParent<NPCClient>();

            if (npc != null)
            {
                Debug.Log("NPC encontrado! Interagindo...");
                npc.Interact();
                return;
            }

            Debug.Log("Objeto atingido, mas sem script de interacao.");
        }
        else
        {
            Debug.Log("Raycast nao atingiu nenhum objeto.");
        }
    }
}