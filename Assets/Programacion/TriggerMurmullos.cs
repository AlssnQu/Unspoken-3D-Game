using UnityEngine;

public class TriggerMurmullos : MonoBehaviour
{
    public AudioSource emisorSonido;
    public AudioClip[] sonidosMurmullos;

    public bool soloUnaVez = false;
    public float tiempoEspera = 15.0f;
    public float multiplicadorVolumen = 2.5f;

    private bool yaActivado = false;
    private float tiempoSiguienteActivacion = 0f;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (soloUnaVez && yaActivado) return;
        if (Time.time < tiempoSiguienteActivacion) return;
        if (emisorSonido != null && emisorSonido.isPlaying) return;

        yaActivado = true;
        tiempoSiguienteActivacion = Time.time + tiempoEspera;
        ReproducirSonidoAleatorio();
    }

    void ReproducirSonidoAleatorio()
    {
        if (emisorSonido == null || sonidosMurmullos.Length == 0) return;

        int indice = Random.Range(0, sonidosMurmullos.Length);
        emisorSonido.PlayOneShot(sonidosMurmullos[indice], multiplicadorVolumen);
    }
}
