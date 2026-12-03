using UnityEngine;

public class NivelCulpa : MonoBehaviour
{
    public static NivelCulpa instancia;

    public int nivelCulpa = 0;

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
        Debug.Log("Nivel de Culpa actual: " + nivelCulpa);
    }
}
