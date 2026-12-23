using UnityEngine;
using Nodo.Core;

// Script TEMPORAL del sprint 1. Se borra en el sprint 2, cuando entra el GameController.
// Ratón: arrastrar una bocina. Teclas 1 a 4: tono de la bocina seleccionada. Q y E: desfase.
public class Sprint1Sandbox : MonoBehaviour
{
    [SerializeField] FieldRenderer fieldRenderer;
    [SerializeField] PlayerController player;
    [SerializeField] Transform[] emitterPoints; // 2 o 3 objetos en la escena
    [SerializeField] Camera cam;

    int[] harmonic = { 2, 2, 2 };
    int[] phase = new int[3];
    int selected = -1;

    void Start()
    {
        Application.targetFrameRate = 60;
        player.Place(new Vector2(-7f, 0f));
        player.Died += () => player.ResetState();
    }

    void Update()
    {
        double t = Time.timeAsDouble;
        HandleDrag();

        WaveField f = fieldRenderer.Field;
        for (int i = 0; i < emitterPoints.Length; i++)
        {
            Vector3 p = emitterPoints[i].position;
            f.SetEmitter(i, new EmitterState(p.x, p.y, harmonic[i], phase[i]));
        }

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        player.Tick(input, f, t, Time.deltaTime);
        fieldRenderer.Redraw(t);
    }

    void HandleDrag()
    {
        Vector2 m = cam.ScreenToWorldPoint(Input.mousePosition);
        if (Input.GetMouseButtonDown(0))
        {
            selected = -1;
            float best = 1.2f;
            for (int i = 0; i < emitterPoints.Length; i++)
            {
                float d = Vector2.Distance(m, emitterPoints[i].position);
                if (d < best) { best = d; selected = i; }
            }
        }
        if (selected < 0) return;

        if (Input.GetMouseButton(0)) emitterPoints[selected].position = m;
        if (Input.GetKeyDown(KeyCode.Alpha1)) harmonic[selected] = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) harmonic[selected] = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) harmonic[selected] = 3;
        if (Input.GetKeyDown(KeyCode.Alpha4)) harmonic[selected] = 4;
        if (Input.GetKeyDown(KeyCode.Q)) phase[selected] = (phase[selected] + 7) % 8;
        if (Input.GetKeyDown(KeyCode.E)) phase[selected] = (phase[selected] + 1) % 8;
    }
}
