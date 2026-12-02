using UnityEngine;

/// <summary>
/// Las personas en las fotos del dormitorio desaparecen según fragmentos recogidos.
/// </summary>
public class PhotoDisappearEffect : MonoBehaviour
{
    [SerializeField] private GameObject[] peopleInPhotos;

    private void Awake()
    {
        if (peopleInPhotos == null || peopleInPhotos.Length == 0)
        {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Person"))
                {
                    list.Add(child.gameObject);
                }
            }

            peopleInPhotos = list.ToArray();
        }
    }

    private void Update()
    {
        if (peopleInPhotos == null || peopleInPhotos.Length == 0)
        {
            return;
        }

        int fragments = VossNoteProgress.CountFragments();
        for (int i = 0; i < peopleInPhotos.Length; i++)
        {
            if (peopleInPhotos[i] == null)
            {
                continue;
            }

            // Conforme avanzan los fragmentos, desaparecen personas.
            peopleInPhotos[i].SetActive(i >= fragments);
        }
    }
}
