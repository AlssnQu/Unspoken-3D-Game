using UnityEngine;

public class CriaturaIA : MonoBehaviour
{
    public Transform jugador;
    public Transform[] puntosPatrulla;

    public float velocidad = 2.0f;
    public float distanciaMinima = 8.0f;

    private int puntoActual = 0;

    void Start()
    {
        if (jugador == null)
        {
            GameObject objetoJugador = GameObject.FindGameObjectWithTag("Player");
            if (objetoJugador != null)
            {
                jugador = objetoJugador.transform;
            }
        }
    }

    void Update()
    {
        if (jugador == null) return;

        Patrullar();
    }

    void Patrullar()
    {
        if (puntosPatrulla.Length == 0) return;

        Transform destino = puntosPatrulla[puntoActual];
        Vector3 posicionDestino = new Vector3(destino.position.x, transform.position.y, destino.position.z);

        float distanciaAlJugador = Vector3.Distance(transform.position, jugador.position);

        if (distanciaAlJugador > distanciaMinima)
        {
            transform.position = Vector3.MoveTowards(transform.position, posicionDestino, velocidad * Time.deltaTime);
            transform.LookAt(posicionDestino);
        }

        if (Vector3.Distance(transform.position, posicionDestino) < 0.5f)
        {
            puntoActual = puntoActual + 1;
            if (puntoActual >= puntosPatrulla.Length)
            {
                puntoActual = 0;
            }
        }
    }
}
