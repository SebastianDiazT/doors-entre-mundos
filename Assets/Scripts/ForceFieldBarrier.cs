using UnityEngine;

[RequireComponent(typeof(Collider), typeof(Renderer))]
public class ForceFieldBarrier : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Arrastra aquí a tu jugador (Stick Man)")]
    public Transform player;

    public float distanciaActivacion = 10f;
    
    public float transparenciaMaxima = 0.3f;
    
    public Color colorCampo = new Color(0.2f, 0.6f, 1f); // Azul holográfico por defecto

    private Renderer _renderer;
    private MaterialPropertyBlock _properties;
    private float _lastAlpha=-1f,nextPlayerSearch;
    private Collider _collider;

    void Start()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();
        
        _properties=new MaterialPropertyBlock();
        
        // Lo forzamos a invisible al iniciar
        ActualizarTransparencia(0f);
    }

    void Update()
    {
        if((player==null||!player.gameObject.activeInHierarchy)&&Time.time>=nextPlayerSearch)
        {nextPlayerSearch=Time.time+1f;if(PlayerInventory2.Instance!=null)player=PlayerInventory2.Instance.transform;}
        if (player == null) return;

        // 1. Encontrar el punto de la pared más cercano al jugador
        Vector3 puntoMasCercano = _collider.ClosestPoint(player.position);
        
        // 2. Calcular la distancia real hacia ese punto
        float distancia = Vector3.Distance(player.position, puntoMasCercano);

        // 3. Modificar la transparencia según la cercanía
        if (distancia < distanciaActivacion)
        {
            // Matemática inversa: si estoy a 1m de una activación de 5m, la cercanía es alta.
            float factorCercania = 1f - (distancia / distanciaActivacion);
            
            // Limitamos la visibilidad al máximo que configuraste
            float alphaFinal = factorCercania * transparenciaMaxima;
            ActualizarTransparencia(alphaFinal);
        }
        else
        {
            // Si estoy lejos, permanece invisible
            ActualizarTransparencia(0f);
        }
    }

    private void ActualizarTransparencia(float alpha)
    {
        if(Mathf.Abs(alpha-_lastAlpha)<.003f)return;_lastAlpha=alpha;
        Color nuevoColor = colorCampo;
        nuevoColor.a = alpha;
        _properties.SetColor("_Color",nuevoColor);_properties.SetColor("_BaseColor",nuevoColor);_renderer.SetPropertyBlock(_properties);
    }
}
