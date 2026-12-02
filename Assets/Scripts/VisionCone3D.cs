using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionCone3D : MonoBehaviour
{
    [Header("Referencias")]
    public Transform ojos; // Objeto desde donde sale la vista

    [Header("Parámetros del Cono")]
    public float rangoVision = 12f;
    [Range(10, 360)] public float anguloHorizontal = 90f;
    [Range(5, 90)] public float anguloInclinacionAbajo = 30f; // Inclinación natural hacia el suelo
    public int resolucionHorizontal = 50; // Calidad del abanico

    [Header("Capas")]
    public LayerMask capaSueloYObstaculos; // Suelo desértico, rocas y paredes

    [Header("Color y Estilo")]
    public Color colorCono = new Color(1f, 0f, 0f, 0.35f);

    private Mesh mesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    void Start()
    {
        if (ojos == null) ojos = transform;

        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        mesh = new Mesh { name = "VisionCone3D_Mesh" };
        meshFilter.mesh = mesh;

        // Material semitransparente unlit para que brille sutilmente sin importar la luz ambiental
        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = colorCono;
        meshRenderer.material = mat;
    }

    void LateUpdate()
    {
        GenerarCono3D();
    }

    private void GenerarCono3D()
    {
        int totalRayos = resolucionHorizontal;
        float pasoAngulo = anguloHorizontal / totalRayos;
        float anguloInicio = -anguloHorizontal / 2f;

        Vector3[] vertices = new Vector3[totalRayos + 2];
        int[] triangulos = new int[totalRayos * 3];

        // Vértice 0: El punto exacto de los ojos (Origen en espacio local)
        vertices[0] = transform.InverseTransformPoint(ojos.position);

        int verticeIndex = 1;
        int trianguloIndex = 0;

        for (int i = 0; i <= totalRayos; i++)
        {
            float anguloActual = anguloInicio + (pasoAngulo * i);

            // Calcular dirección tridimensional (Horizontal + ligera inclinación hacia el suelo)
            Quaternion rotacionLocal = Quaternion.Euler(anguloInclinacionAbajo, anguloActual, 0);
            Vector3 direccionRay = ojos.rotation * rotacionLocal * Vector3.forward;

            Vector3 puntoImpacto;

            // Trazado de rayo 3D contra terreno desnivelado o paredes
            if (Physics.Raycast(ojos.position, direccionRay, out RaycastHit hit, rangoVision, capaSueloYObstaculos))
            {
                puntoImpacto = hit.point;
            }
            else
            {
                // Si el rayo no toca nada en el aire, lanzamos un rayo hacia el suelo desde ese punto
                Vector3 puntoExtremo = ojos.position + direccionRay * rangoVision;
                if (Physics.Raycast(puntoExtremo, Vector3.down, out RaycastHit hitSuelo, 10f, capaSueloYObstaculos))
                {
                    puntoImpacto = hitSuelo.point;
                }
                else
                {
                    puntoImpacto = puntoExtremo;
                }
            }

            // Convertir la posición global del impacto a espacio local del mesh
            vertices[verticeIndex] = transform.InverseTransformPoint(puntoImpacto);

            if (i > 0)
            {
                triangulos[trianguloIndex] = 0;
                triangulos[trianguloIndex + 1] = verticeIndex - 1;
                triangulos[trianguloIndex + 2] = verticeIndex;
                trianguloIndex += 3;
            }

            verticeIndex++;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangulos;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}