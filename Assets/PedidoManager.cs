using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
// Si usas XR Interaction Toolkit 3.x y da error, añade también:
// using UnityEngine.XR.Interaction.Toolkit.Interactors;
// using UnityEngine.XR.Interaction.Toolkit.Interactables;

[System.Serializable]
public class ColorPedido
{
    public string nombre;   // Debe coincidir con "Nombre Color" del prefab
    public Color color;     // Color que se muestra en la interfaz
}

public class PedidoManager : MonoBehaviour
{
    [Header("Sockets")]
    public UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor[] sockets;

    [Header("Colores posibles")]
    public ColorPedido[] colores;

    [Header("Interfaz")]
    public TMP_Text textoPedido;
    public TMP_Text textoContador;
    public Image muestraColor;

    private int contador;
    private ColorPedido pedidoActual;
    private bool procesando;

    void Start()
    {
        Debug.Log("PedidoManager iniciado: " + sockets.Length + " sockets, " + colores.Length + " colores");

        foreach (UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socket in sockets)
        {
            socket.selectEntered.AddListener(OnEntrar);
        }

        ActualizarContador();
        NuevoPedido();
    }

    void OnDestroy()
    {
        foreach (UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socket in sockets)
        {
            if (socket == null) continue;
            socket.selectEntered.RemoveListener(OnEntrar);
        }
    }

    void OnEntrar(SelectEnterEventArgs args)
    {
        Comprobar();
    }

    void Comprobar()
    {
        if (procesando) return;

        if (pedidoActual == null)
        {
            Debug.LogWarning("No hay pedido actual (revisa la lista Colores).");
            return;
        }

        Debug.Log("Pedido actual: '" + pedidoActual.nombre + "'");

        foreach (UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socket in sockets)
        {
            if (!socket.hasSelection)
            {
                Debug.Log(socket.name + " está vacío");
                return;
            }

            GameObject obj = socket.interactablesSelected[0].transform.gameObject;
            PegColor peg = obj.GetComponentInParent<PegColor>();

            if (peg == null)
            {
                Debug.LogWarning(obj.name + " no tiene PegColor");
                return;
            }

            Debug.Log(socket.name + " tiene: '" + peg.nombreColor + "'");

            if (peg.nombreColor.Trim().ToLower() != pedidoActual.nombre.Trim().ToLower())
            {
                Debug.Log("No coincide con el pedido");
                return;
            }
        }

        procesando = true;

        List<GameObject> aDestruir = new List<GameObject>();
        foreach (UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socket in sockets)
        {
            aDestruir.Add(socket.interactablesSelected[0].transform.gameObject);
        }

        foreach (GameObject cubo in aDestruir)
        {
            Destroy(cubo);
        }

        contador++;
        ActualizarContador();
        NuevoPedido();

        procesando = false;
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
        textoPedido.text = "Pon 3 cubos: " + pedidoActual.nombre;
        muestraColor.color = pedidoActual.color;
    }

    void ActualizarContador()
    {
        textoContador.text = "Completados: " + contador;
    }
}