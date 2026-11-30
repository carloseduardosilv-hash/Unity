
using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    public Transform characterBody;
    public Transform characterHead;

    float sensitivityX = 2f;
    float sensitivityY = 2f;

    float rotationX;
    float rotationY;

    float angleYmin = -90f;
    float angleYMax = 90f;

    void Start()
    {
        // Mantem a orientacao inicial da cena
        rotationX = characterBody.localEulerAngles.y;

        rotationY = -Mathf.DeltaAngle(
            0f, transform.localEulerAngles.x
        );

        rotationY = Mathf.Clamp(
            rotationY, angleYmin, angleYMax
        );

        Cursor.lockState = CursorLockMode.Locked;
        
    }

    void Update()
    {
        float verticalDelta =
            Input.GetAxisRaw("Mouse Y") * sensitivityY;

        float horizontalDelta =
            Input.GetAxisRaw("Mouse X") * sensitivityX;

        rotationX += horizontalDelta;
        rotationY += verticalDelta;

        rotationY = Mathf.Clamp(
            rotationY, angleYmin, angleYMax
        );

        // Rotacao horizontal apenas no personagem
        characterBody.localEulerAngles =
            new Vector3(0f, rotationX, 0f);

        // Rotacao vertical apenas na camera
        transform.localEulerAngles =
            new Vector3(-rotationY, 0f, 0f);
    }

    void LateUpdate()
    {
        transform.position = characterHead.position;
    }
}
