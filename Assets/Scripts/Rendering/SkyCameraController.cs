using UnityEngine;
using UnityEngine.InputSystem;

public class SkyCameraController : MonoBehaviour
{
    float yaw;
    float pitch;
    public float minFov = 10f;
    public float maxFov = 90f;
    public float zoomStep = 5f;
    public float keyboardSpeed = 45f;
    Camera cam;
    private GaleriaWidokow galeriaWidokow;

    void Start()
    {
        cam = GetComponent<Camera>();
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
        galeriaWidokow = FindAnyObjectByType<GaleriaWidokow>();
    }

    void ObrocKamere(float zmianaYaw, float zmianaPitch)
    {
        yaw += zmianaYaw; // obrot poziomy
        pitch += zmianaPitch; // nachylenie pionowe

        pitch = Mathf.Clamp(pitch, -90f, 90f);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    float ObliczPredkoscObrotu(float fov)
    {
        return keyboardSpeed * (fov / maxFov);
    }

    void ObsluzKlawiature()
    {
        var keyboard = Keyboard.current;

        if(keyboard == null)
        {
            return;
        }

        float poziom = 0f;
        float pion = 0f;

        if (keyboard.leftArrowKey.isPressed)
            poziom -= 1f;

        if (keyboard.rightArrowKey.isPressed)
            poziom += 1f;

        if (keyboard.upArrowKey.isPressed)
            pion -= 1f;

        if (keyboard.downArrowKey.isPressed)
            pion += 1f;

        if (poziom == 0f && pion == 0f)
            return;

        float krok = ObliczPredkoscObrotu(cam.fieldOfView) * Time.deltaTime;

        ObrocKamere(poziom * krok, pion * krok);
    }

    void Update()
    {
        if (ZamykanieAplikacji.CzyOtwarte || (galeriaWidokow != null && galeriaWidokow.CzyOtwarta))
            return;

        ObsluzKlawiature();

        var mouse = Mouse.current;
        if (mouse == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - Mathf.Sign(scroll) * zoomStep, minFov, maxFov);

        if (mouse.leftButton.isPressed || mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            float degPerPixel = cam.fieldOfView / Screen.height;
            ObrocKamere(-delta.x * degPerPixel, delta.y * degPerPixel);
        }
    }
}
