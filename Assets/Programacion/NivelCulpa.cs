using UnityEngine;

public class NivelCulpa : MonoBehaviour
{
    public static NivelCulpa instancia;

    public int nivelCulpa = 0;

    public CriaturaIA criatura;
    public AudioSource sonidoTormento;

    public float aumentoVelocidadPorNivel = 0.6f;
    public float reduccionDistanciaPorNivel = 1.5f;
    public float reduccionTiempoPorNivel = 3.0f;

    void Awake()
    {
        if (instancia == null)
        {
            instancia = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SubirCulpa()
    {
        nivelCulpa = nivelCulpa + 1;
        ActualizarAgresividad();
    }

    void ActualizarAgresividad()
    {
        if (criatura != null)
        {
            criatura.velocidad = criatura.velocidad + aumentoVelocidadPorNivel;
            criatura.distanciaMinima = Mathf.Max(2.5f, criatura.distanciaMinima - reduccionDistanciaPorNivel);
            criatura.tiempoEntreApariciones = Mathf.Max(5.0f, criatura.tiempoEntreApariciones - reduccionTiempoPorNivel);
        }

        if (sonidoTormento != null)
        {
            sonidoTormento.volume = Mathf.Min(1.0f, sonidoTormento.volume + 0.25f);
            sonidoTormento.pitch = Mathf.Min(1.3f, sonidoTormento.pitch + 0.08f);
        }
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }
}
