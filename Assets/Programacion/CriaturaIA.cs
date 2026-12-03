using UnityEngine;

public class CriaturaIA : MonoBehaviour
{
    public Transform jugador;
    public Transform[] puntosRecorrido;

    public float velocidad = 2.0f;
    public float distanciaMinima = 8.0f;

    public float tiempoEntreApariciones = 12.0f;
    public float distanciaDetras = 6.0f;

    private int puntoActual = 0;
    private float tiempoRestante;

    void Start()
    {
        tiempoRestante = tiempoEntreApariciones;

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

        CaminarEntrePuntos();
        ControlarAparicion();
    }

    void CaminarEntrePuntos()
    {
        if (puntosRecorrido.Length == 0) return;

        Transform destino = puntosRecorrido[puntoActual];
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
            if (puntoActual >= puntosRecorrido.Length)
            {
                puntoActual = 0;
            }
        }
    }

    void ControlarAparicion()
    {
        tiempoRestante -= Time.deltaTime;

        if (tiempoRestante <= 0f)
        {
            AparecerDetrasDelJugador();
            tiempoRestante = tiempoEntreApariciones;
        }
    }

    void AparecerDetrasDelJugador()
    {
        Vector3 direccionHaciaCriatura = transform.position - jugador.position;
        float angulo = Vector3.Angle(jugador.forward, direccionHaciaCriatura);

        if (angulo > 90f)
        {
            Vector3 nuevaPosicion = jugador.position - (jugador.forward * distanciaDetras);
            nuevaPosicion.y = transform.position.y;

            transform.position = nuevaPosicion;
            transform.LookAt(new Vector3(jugador.position.x, transform.position.y, jugador.position.z));
        }
    }
}
