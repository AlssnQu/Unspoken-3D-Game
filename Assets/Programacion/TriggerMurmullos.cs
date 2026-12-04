using UnityEngine;

public class TriggerMurmullos : MonoBehaviour
{
    public AudioSource emisorSonido;
    public AudioClip[] sonidosMurmullos;

    public bool soloUnaVez = false;
    public float tiempoEspera = 10.0f;

    private bool yaActivado = false;
    private float tiempoSiguienteActivacion = 0f;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (soloUnaVez && yaActivado) return;
        if (Time.time < tiempoSiguienteActivacion) return;

        ReproducirSonidoAleatorio();
        yaActivado = true;
        tiempoSiguienteActivacion = Time.time + tiempoEspera;
    }

    void ReproducirSonidoAleatorio()
    {
        if (emisorSonido == null || sonidosMurmullos.Length == 0) return;

        int indice = Random.Range(0, sonidosMurmullos.Length);
        emisorSonido.PlayOneShot(sonidosMurmullos[indice]);
    }
}
