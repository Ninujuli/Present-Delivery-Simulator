using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject[] prefabs;
    public int cantidadPorPrefab = 3;

    [Header("Área de aparición")]
    public float rangoX = 10f;
    public float rangoZ = 10f;
    public float alturaMin = 5f;
    public float alturaMax = 10f;

    void Start()
    {
        // Una ronda completa de todos los prefabs, repetida N veces
        for (int i = 0; i < cantidadPorPrefab; i++)
        {
            foreach (GameObject prefab in prefabs)
            {
                SpawnObjeto(prefab);
            }
        }
    }

    public void SpawnObjeto(GameObject prefab)
    {
        Vector3 escala = transform.localScale;

        float x = Random.Range(-rangoX, rangoX) * escala.x;
        float y = Random.Range(alturaMin, alturaMax) * escala.y;
        float z = Random.Range(-rangoZ, rangoZ) * escala.z;

        // Relativo a la posición del Spawner
        Vector3 spawnPosition = transform.position + new Vector3(x, y, z);

        Instantiate(prefab, spawnPosition, Quaternion.identity);
    }

    // Dibuja el área de aparición en la vista Scene
    void OnDrawGizmosSelected()
    {
        Vector3 escala = transform.localScale;

        float alturaCentro = (alturaMin + alturaMax) / 2f;
        float alturaTotal = alturaMax - alturaMin;

        Vector3 centro = transform.position + new Vector3(0, alturaCentro * escala.y, 0);
        Vector3 tamano = new Vector3(
            rangoX * 2f * escala.x,
            alturaTotal * escala.y,
            rangoZ * 2f * escala.z
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(centro, tamano);
    }
}