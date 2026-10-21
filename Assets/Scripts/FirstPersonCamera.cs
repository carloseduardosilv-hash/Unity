using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    public Transform characterBody;
    public Transform characterHead;

    float sensitivityX = 2f;
    float sensitivityY = 2f;

    float rotationX = 0;
    float rotationY = 0;

    float angleYmin = -90;
    float angleYMax = 90;

    
    void Start()
    {
       
    }

    private void LateUpdate()
    {
        transform.position = characterHead.position;
    }
    // Movimento do mouse 
    void Update()
    {
        float verticalDelta = Input.GetAxisRaw("Mouse Y") * sensitivityY;
        float horizontalDelta = Input.GetAxisRaw("Mouse X") * sensitivityX;

        

        rotationX += horizontalDelta;
        rotationY += verticalDelta;

        rotationY = Mathf.Clamp(rotationY, angleYmin, angleYMax);

        characterBody.localEulerAngles = new Vector3(0, rotationX, 0);  

        transform.localEulerAngles = new Vector3 (-rotationY, rotationX, 0); 
    }
}
