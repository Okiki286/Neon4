using UnityEngine;

public class WheelRotator : MonoBehaviour
{
    [SerializeField] private Transform wheelLeft;
    [SerializeField] private Transform wheelRight;

    [SerializeField] private float rotationSpeed = 700f;

    void Update()
    {
        // ruota sull’asse X locale delle ruote
        if (wheelLeft != null)
            wheelLeft.Rotate(Vector3.right * rotationSpeed * Time.deltaTime, Space.Self);

        if (wheelRight != null)
            wheelRight.Rotate(Vector3.left * -rotationSpeed * Time.deltaTime, Space.Self);
    }
}
