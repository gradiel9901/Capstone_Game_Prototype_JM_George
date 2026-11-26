using UnityEngine;
using UnityEngine.InputSystem;

public class MouseFollow : MonoBehaviour
{
    private void Update()
    {
        FaceMouse();
    }

    private void FaceMouse()
    {
        if (Mouse.current == null || Camera.main == null) return;
        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 mousePosition = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));

        Vector2 direction = transform.position - mousePosition;

        transform.right = -direction;
    }
}
