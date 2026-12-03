using UnityEngine;
using UnityEngine.Playables;

public class FlashbackTelefono : MonoBehaviour
{
    public PlayableDirector directorRecuerdo;
    public TelefonoTrigger telefono;

    void Start()
    {
        if (directorRecuerdo != null)
        {
            directorRecuerdo.stopped += AlTerminarRecuerdo;
        }
    }

    public void IniciarFlashback()
    {
        if (directorRecuerdo != null)
        {
            directorRecuerdo.Play();
        }
    }

    void AlTerminarRecuerdo(PlayableDirector director)
    {
        if (NivelCulpa.instancia != null)
        {
            NivelCulpa.instancia.SubirCulpa();
        }

        if (telefono != null)
        {
            telefono.DevolverControl();
            Destroy(telefono.gameObject);
        }
    }
}