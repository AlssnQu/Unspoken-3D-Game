using UnityEngine;

public class TriggerMurmullos : MonoBehaviour
{
    public AudioSource emisorSonido;
    public AudioClip[] sonidosMurmullos;

    public bool soloUnaVez = true;
    private bool yaActivado = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (soloUnaVez && yaActivado) return;

        ReproducirSonidoAleatorio();
        yaActivado = true;
    }

    void ReproducirSonidoAleatorio()
    {
        if (emisorSonido == null || sonidosMurmullos.Length == 0) return;

        int indice = Random.Range(0, sonidosMurmullos.Length);
        emisorSonido.PlayOneShot(sonidosMurmullos[indice]);
    }
}
