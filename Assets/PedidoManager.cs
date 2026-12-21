using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[System.Serializable]
public class ColorPedido
{
    public string nombre;   // Debe coincidir con "Nombre Color" del prefab
    public Color color;     // Color que se muestra en la interfaz
}

public class PedidoManager : MonoBehaviour
{
    [Header("Sockets")]
    public XRSocketInteractor[] sockets;

    [Header("Colores posibles")]
    public ColorPedido[] colores;

    [Header("Interfaz")]
    public TMP_Text textoPedido;
    public TMP_Text textoContador;
    public Image muestraColor;

    [Header("Rechazo de cubos")]
    [Tooltip("Objeto vacío hacia el que se disparan los cubos rechazados")]
    public Transform destinoExpulsion;
    [Tooltip("Solo se usa si no hay Destino Expulsion. Relativa a cada socket")]
    public Vector3 direccionExpulsion = new Vector3(0f, 0.3f, -1f);
    public float fuerzaExpulsion = 4f;
    [Tooltip("Segundos que el socket queda desactivado tras expulsar, para que no reagarre el cubo")]
    public float tiempoReactivacionSocket = 1.5f;
    [Tooltip("Si está activo, solo se expulsan los cubos del color equivocado")]
    public bool soloExpulsarIncorrectos = false;

    [Header("Absorción de cubos correctos")]
    [Tooltip("Objeto vacío en la pared hacia el que se absorben los cubos")]
    public Transform destinoAbsorcion;
    [Tooltip("Segundos que tardan los cubos en llegar a la pared")]
    public float duracionAbsorcion = 0.8f;
    [Tooltip("Los cubos se encogen mientras son absorbidos")]
    public bool encogerAlAbsorber = true;

    private int contador;
    private ColorPedido pedidoActual;
    private bool ocupado;

    void Start()
    {
        ActualizarContador();
        NuevoPedido();
    }

    // Llamar a esta función desde la palanca
    public void ConfirmarPedido()
    {
        Debug.Log("ConfirmarPedido llamado");

        if (ocupado) return;

        if (pedidoActual == null)
        {
            Debug.LogWarning("No hay pedido actual (revisa la lista Colores).");
            return;
        }

        // Los 3 sockets deben estar ocupados
        foreach (XRSocketInteractor socket in sockets)
        {
            if (!socket.hasSelection)
            {
                Debug.Log(socket.name + " está vacío");
                return;
            }
        }

        // Guardamos los datos antes de soltar nada
        List<XRSocketInteractor> listaSockets = new List<XRSocketInteractor>();
        List<IXRSelectInteractable> listaInteractables = new List<IXRSelectInteractable>();
        List<bool> correctos = new List<bool>();
        bool todosCorrectos = true;

        foreach (XRSocketInteractor socket in sockets)
        {
            IXRSelectInteractable interactable = socket.interactablesSelected[0];
            PegColor peg = interactable.transform.GetComponentInParent<PegColor>();

            bool correcto = peg != null &&
                peg.nombreColor.Trim().ToLower() == pedidoActual.nombre.Trim().ToLower();

            if (!correcto) todosCorrectos = false;

            listaSockets.Add(socket);
            listaInteractables.Add(interactable);
            correctos.Add(correcto);
        }

        if (todosCorrectos)
        {
            StartCoroutine(AbsorberCubos(listaSockets, listaInteractables));
        }
        else
        {
            for (int i = 0; i < listaSockets.Count; i++)
            {
                if (soloExpulsarIncorrectos && correctos[i]) continue;
                Rechazar(listaSockets[i], listaInteractables[i]);
            }
        }
    }

    IEnumerator AbsorberCubos(List<XRSocketInteractor> listaSockets, List<IXRSelectInteractable> listaInteractables)
    {
        ocupado = true;

        // Sumamos el punto y preparamos el siguiente pedido ya
        contador++;
        ActualizarContador();
        NuevoPedido();

        List<Transform> cubos = new List<Transform>();
        List<Vector3> posIniciales = new List<Vector3>();
        List<Vector3> escalasIniciales = new List<Vector3>();

        for (int i = 0; i < listaSockets.Count; i++)
        {
            XRSocketInteractor socket = listaSockets[i];
            IXRSelectInteractable interactable = listaInteractables[i];
            Transform cubo = interactable.transform;

            // Evitar que el socket reagarre y que el jugador los coja
            socket.socketActive = false;
            socket.interactionManager.SelectExit(socket, interactable);
            StartCoroutine(ReactivarSocket(socket, duracionAbsorcion + 0.5f));

            XRGrabInteractable grab = cubo.GetComponent<XRGrabInteractable>();
            if (grab != null) grab.enabled = false;

            Rigidbody rb = cubo.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
            }

            foreach (Collider c in cubo.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }

            cubos.Add(cubo);
            posIniciales.Add(cubo.position);
            escalasIniciales.Add(cubo.localScale);
        }

        // Un frame para que XRI termine de soltar los cubos
        yield return null;

        // Si no hay destino, usamos un punto delante del socket como respaldo
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracionAbsorcion);
            float k = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < cubos.Count; i++)
            {
                if (cubos[i] == null) continue;

                Vector3 destino = destinoAbsorcion != null
                    ? destinoAbsorcion.position
                    : listaSockets[i].transform.position + listaSockets[i].transform.forward * 1f;

                cubos[i].position = Vector3.Lerp(posIniciales[i], destino, k);

                if (encogerAlAbsorber)
                {
                    cubos[i].localScale = Vector3.Lerp(escalasIniciales[i], Vector3.zero, k);
                }
            }

            yield return null;
        }

        foreach (Transform cubo in cubos)
        {
            if (cubo != null) Destroy(cubo.gameObject);
        }

        ocupado = false;
    }

    void Rechazar(XRSocketInteractor socket, IXRSelectInteractable interactable)
    {
        GameObject cubo = interactable.transform.gameObject;
        Rigidbody rb = cubo.GetComponent<Rigidbody>();

        // Dirección: hacia el destino si existe, si no relativa al socket
        Vector3 direccion;
        if (destinoExpulsion != null)
        {
            direccion = (destinoExpulsion.position - cubo.transform.position).normalized;
        }
        else
        {
            direccion = socket.transform.TransformDirection(direccionExpulsion).normalized;
        }

        // Desactivar el socket para que no reagarre el cubo
        socket.socketActive = false;

        // Soltar el cubo del socket
        socket.interactionManager.SelectExit(socket, interactable);

        StartCoroutine(ReactivarSocket(socket, tiempoReactivacionSocket));

        if (rb != null)
        {
            StartCoroutine(Lanzar(rb, direccion));
        }
    }

    IEnumerator Lanzar(Rigidbody rb, Vector3 direccion)
    {
        // Esperamos un instante para que XRI termine de soltar el cubo
        yield return new WaitForSeconds(0.1f);

        if (rb == null) yield break;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.AddForce(direccion * fuerzaExpulsion, ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
    }

    IEnumerator ReactivarSocket(XRSocketInteractor socket, float espera)
    {
        yield return new WaitForSeconds(espera);

        if (socket != null)
        {
            socket.socketActive = true;
        }
    }

    void NuevoPedido()
    {
        if (colores.Length == 0) return;

        // Evita repetir el mismo color dos veces seguidas
        ColorPedido nuevo;
        do
        {
            nuevo = colores[Random.Range(0, colores.Length)];
        }
        while (colores.Length > 1 && nuevo == pedidoActual);

        pedidoActual = nuevo;
        textoPedido.text = "Collect 3 toys: " + pedidoActual.nombre;
        muestraColor.color = pedidoActual.color;
    }

    void ActualizarContador()
    {
        textoContador.text = "Orders completed: " + contador;
    }
}