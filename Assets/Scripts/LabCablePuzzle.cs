using System.Collections;
using UnityEngine;

/// <summary>
/// Laboratorio: cables en orden → luz UV → frasco correcto con fragmento 2.
/// Al entrar, monitores muestran estática y una figura.
/// </summary>
public class LabCablePuzzle : MonoBehaviour
{
    [SerializeField] private int[] correctOrder = { 1, 2, 3 };
    [SerializeField] private CableSocket[] sockets;
    [SerializeField] private Light uvLight;
    [SerializeField] private CollectibleItem fragment;
    [SerializeField] private Renderer[] flaskRenderers;
    [SerializeField] private int correctFlaskIndex;
    [SerializeField] private Color uvRevealColor = new Color(0.55f, 0.2f, 1f, 1f);
    [SerializeField] private MonitorStaticScare monitorScare;

    private readonly System.Collections.Generic.List<int> pressed = new System.Collections.Generic.List<int>();
    private bool solved;

    private void Awake()
    {
        if (sockets == null || sockets.Length == 0)
        {
            sockets = GetComponentsInChildren<CableSocket>(true);
        }

        if (fragment == null)
        {
            Transform frag = transform.Find("Fragment") ?? GameObject.Find("Lab_Fragment")?.transform;
            if (frag != null)
            {
                fragment = frag.GetComponent<CollectibleItem>();
            }
        }

        if (uvLight != null)
        {
            uvLight.enabled = false;
        }

        if (flaskRenderers == null || flaskRenderers.Length == 0)
        {
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Flask"))
                {
                    Renderer r = child.GetComponent<Renderer>();
                    if (r != null)
                    {
                        list.Add(r);
                    }
                }
            }

            if (list.Count == 0)
            {
                GameObject[] all = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name.StartsWith("Flask_"))
                    {
                        Renderer r = all[i].GetComponent<Renderer>();
                        if (r != null)
                        {
                            list.Add(r);
                        }
                    }
                }
            }

            flaskRenderers = list.ToArray();
        }

        if (fragment != null)
        {
            fragment.SetCollectionEnabled(false);
            fragment.gameObject.SetActive(false);
        }

        if (monitorScare == null)
        {
            monitorScare = GetComponentInChildren<MonitorStaticScare>(true);
        }

        for (int i = 0; i < sockets.Length; i++)
        {
            if (sockets[i] != null)
            {
                sockets[i].Configure(this, i + 1);
            }
        }
    }

    public void NotifyCablePressed(int cableId)
    {
        if (solved)
        {
            return;
        }

        pressed.Add(cableId);
        InventoryPrompt.Show($"Cable {cableId}");

        if (pressed.Count < correctOrder.Length)
        {
            return;
        }

        bool ok = true;
        for (int i = 0; i < correctOrder.Length; i++)
        {
            if (pressed[i] != correctOrder[i])
            {
                ok = false;
                break;
            }
        }

        pressed.Clear();

        if (!ok)
        {
            InventoryPrompt.Show("Orden incorrecto...");
            return;
        }

        StartCoroutine(SolveRoutine());
    }

    private IEnumerator SolveRoutine()
    {
        solved = true;
        if (uvLight != null)
        {
            uvLight.enabled = true;
            uvLight.color = uvRevealColor;
        }

        if (flaskRenderers != null)
        {
            for (int i = 0; i < flaskRenderers.Length; i++)
            {
                if (flaskRenderers[i] == null)
                {
                    continue;
                }

                if (i == correctFlaskIndex)
                {
                    flaskRenderers[i].material.color = uvRevealColor;
                }
                else
                {
                    flaskRenderers[i].material.color = new Color(0.2f, 0.2f, 0.2f, 1f);
                }
            }
        }

        InventoryPrompt.Show("Luz UV: el frasco correcto brilla");
        yield return new WaitForSeconds(0.4f);

        if (fragment != null)
        {
            fragment.gameObject.SetActive(true);
            fragment.SetCollectionEnabled(true);
        }
    }
}
