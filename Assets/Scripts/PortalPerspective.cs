using UnityEngine;

public class PortalPerspective : MonoBehaviour
{
    [Header("Referencias Clave")]
    public Transform playerCamera;   // Tu Main Camera
    public Transform portalEntrada;   // Puerta de entrada
    public Transform portalSalida;   // Puerta de salida
    public Camera portalCamera;      // LA CÁMARA DEL PORTAL (Arrastra el componente aquí)

    [Header("Ajustes de Posición")]
    public float offsetAltura = 1.5f; 

    [Header("Ajustes de Perspectiva (Profundidad)")]
    [Tooltip("FOV normal de tu cámara cuando estás pegado al portal")]
    public float fovBase = 60f;      
    [Tooltip("FOV más estrecho (zoom) cuando estás muy lejos")]
    public float fovMinimo = 20f;    
    [Tooltip("Qué tan drástico es el cambio de zoom al alejarte")]
    public float multiplicadorDistancia = 3f; 
    [Tooltip("Keep the destination visible without zoom distortion for a clear portal.")]
    public bool clearDestinationView;
    [Tooltip("Surface used to display the destination. Its centre defines the portal plane.")]
    public Renderer portalSurface;
    [Tooltip("Optional upright arrival view for tilted terrain portals. Teleport connections are unchanged.")]
    public Transform destinationViewAnchor;
    [Header("Presupuesto de render")]
    [Min(8f)] public float distanciaMaximaRender = 65f;
    [Range(5f,60f)] public float cuadrosPorSegundoCerca = 30f;
    public int RenderCount {get;private set;}
    float nextRender,nextCameraSearch;
    bool originalEnabled;
    Transform hiddenDestination;
    Renderer[] destinationRenderers;
    bool[] destinationRenderingStates;
    static readonly Plane[] planes=new Plane[6];
    static Camera frustumCamera;static int frustumFrame=-1;
    void Awake(){if(portalCamera==null)portalCamera=GetComponent<Camera>();if(portalCamera!=null){originalEnabled=portalCamera.enabled;portalCamera.enabled=false;}}
    void OnEnable(){if(portalCamera!=null)portalCamera.enabled=false;}
    void OnDisable(){if(portalCamera!=null)portalCamera.enabled=originalEnabled;}

    void LateUpdate() 
    {
        Camera cachedView=playerCamera!=null?playerCamera.GetComponent<Camera>():null;
        if((cachedView==null||!cachedView.enabled||!cachedView.gameObject.activeInHierarchy)&&Time.unscaledTime>=nextCameraSearch)
        {
            nextCameraSearch=Time.unscaledTime+.5f;
            Camera actual=PlayerInventory2.Instance!=null?PlayerInventory2.Instance.GetComponentInChildren<Camera>():Camera.main;
            if(actual!=null&&actual!=portalCamera){playerCamera=actual.transform;cachedView=actual;}
        }
        if (playerCamera == null || !playerCamera.gameObject.activeInHierarchy || portalEntrada == null || portalSalida == null || portalCamera == null) return;
        portalCamera.enabled=false;
        Vector3 planeCenter=portalSurface!=null?portalSurface.bounds.center:portalEntrada.position;
        if(clearDestinationView&&Vector3.Dot(playerCamera.position-planeCenter,portalEntrada.forward)<=0f)return;
        float distanciaJugador=Vector3.Distance(playerCamera.position,portalEntrada.position);
        if(distanciaJugador>distanciaMaximaRender||Time.unscaledTime<nextRender||portalCamera.targetTexture==null)return;
        Camera viewing=playerCamera.GetComponent<Camera>();if(viewing==null||!viewing.enabled)return;
        if(frustumFrame!=Time.frameCount||frustumCamera!=viewing)
        {GeometryUtility.CalculateFrustumPlanes(viewing,planes);frustumCamera=viewing;frustumFrame=Time.frameCount;}
        var opening=portalSurface!=null?portalSurface.bounds:new Bounds(portalEntrada.position+Vector3.up*1.4f,new Vector3(4f,4f,2f));
        opening.Expand(.15f);
        if(!GeometryUtility.TestPlanesAABB(planes,opening))return;

        if(!clearDestinationView)
        {
            // Preserve legacy surfaces used by the tutorial and menu scenes.
            portalCamera.ResetProjectionMatrix();
            portalCamera.transform.position=portalSalida.position+portalSalida.up*offsetAltura+portalSalida.forward*.2f;
            portalCamera.transform.rotation=portalSalida.rotation*Quaternion.Euler(0f,180f,0f)*Quaternion.Inverse(portalEntrada.rotation)*playerCamera.rotation;
            portalCamera.fieldOfView=Mathf.Clamp(fovBase-distanciaJugador*multiplicadorDistancia,fovMinimo,fovBase);
            nextRender=Time.unscaledTime+1f/(distanciaJugador<16f?cuadrosPorSegundoCerca:12f);
            RenderDestination();return;
        }
        Transform arrival=destinationViewAnchor!=null?destinationViewAnchor:portalSalida;
        Quaternion through=arrival.rotation*Quaternion.Euler(0f,180f,0f)*Quaternion.Inverse(portalEntrada.rotation);
        portalCamera.transform.SetPositionAndRotation(arrival.position+through*(playerCamera.position-portalEntrada.position),through*playerCamera.rotation);
        portalCamera.fieldOfView=viewing.fieldOfView;
        portalCamera.aspect=viewing.aspect;
        // Match the player's projection. Clip everything behind the destination's opening:
        // otherwise the virtual camera sees the back of the wall containing the portal.
        float far=WorldRegionEnvironment.Instance?.RegionAt(portalSalida.position)?.farClip??viewing.farClipPlane;
        portalCamera.projectionMatrix=Matrix4x4.Perspective(viewing.fieldOfView,viewing.aspect,.03f,far);
        Vector3 normal=arrival.forward;
        Matrix4x4 view=portalCamera.worldToCameraMatrix;
        Vector3 planePoint=view.MultiplyPoint(arrival.position+normal*.04f);
        Vector3 planeNormal=view.MultiplyVector(normal).normalized;
        if(Mathf.Abs(Vector3.Dot(normal,portalCamera.transform.position-arrival.position))>.08f)
            portalCamera.projectionMatrix=portalCamera.CalculateObliqueMatrix(new Vector4(planeNormal.x,planeNormal.y,planeNormal.z,-Vector3.Dot(planePoint,planeNormal)));
        nextRender=Time.unscaledTime+1f/(distanciaJugador<16f?cuadrosPorSegundoCerca:12f);
        RenderDestination();
    }

    void RenderDestination()
    {
        if(hiddenDestination!=portalSalida||destinationRenderers==null)
        {
            hiddenDestination=portalSalida;
            destinationRenderers=portalSalida.GetComponentsInChildren<Renderer>(true);
            destinationRenderingStates=new bool[destinationRenderers.Length];
        }
        // The exit frame, leaf, portal surface and particles belong to the real doorway,
        // but must not appear as a second doorway inside this camera's destination image.
        for(int i=0;i<destinationRenderers.Length;i++)
        {
            var renderer=destinationRenderers[i];if(renderer==null)continue;
            destinationRenderingStates[i]=renderer.forceRenderingOff;
            renderer.forceRenderingOff=true;
        }
        try{portalCamera.Render();RenderCount++;}
        finally
        {
            // Restore immediately so the player's camera and the other portals see the real door.
            for(int i=0;i<destinationRenderers.Length;i++)
                if(destinationRenderers[i]!=null)destinationRenderers[i].forceRenderingOff=destinationRenderingStates[i];
        }
    }
}
