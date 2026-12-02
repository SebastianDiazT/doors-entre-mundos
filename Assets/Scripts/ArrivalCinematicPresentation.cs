using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Short thoughts from the current player, kept separate from the normal HUD.</summary>
public sealed class ArrivalCinematicPresentation : MonoBehaviour
{
    Canvas canvas;
    RectTransform safe;
    GameObject captions;
    TextMeshProUGUI title,thought;
    Image fade;
    public string Thought=>thought!=null?thought.text:"";
    public void Begin(string name,Camera camera)
    {
        if(canvas==null)Build();
        canvas.worldCamera=camera;canvas.gameObject.SetActive(true);captions.SetActive(true);title.text=name;thought.text="";SetFade(0f);ApplySafeArea();
    }
    void LateUpdate(){if(canvas!=null&&canvas.gameObject.activeSelf)ApplySafeArea();}
    void ApplySafeArea(){Rect area=Screen.safeArea;safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);}
    public void SetThought(string value){if(thought!=null&&thought.text!=value)thought.text=value;}
    public void SetFade(float value){if(fade!=null)fade.color=new Color(0f,0f,0f,value);}
    public void HideCaptions(){if(captions!=null)captions.SetActive(false);}
    public void Close(){if(canvas!=null)canvas.gameObject.SetActive(false);}
    void Build()
    {
        var root=new GameObject("Presentacion_Nivel_UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(transform,false);
        canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.planeDistance=.3f;canvas.sortingOrder=1200;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var content=new GameObject("Contenido",typeof(RectTransform));content.transform.SetParent(root.transform,false);captions=content;Stretch((RectTransform)content.transform,Vector2.zero,Vector2.one);
        Panel(content.transform,"Banda_Superior",new Vector2(0f,.91f),Vector2.one,new Color(0f,0f,0f,.88f));
        Panel(content.transform,"Banda_Inferior",Vector2.zero,new Vector2(1f,.23f),new Color(0f,0f,0f,.9f));
        var safeObject=new GameObject("Area_Segura",typeof(RectTransform));safeObject.transform.SetParent(content.transform,false);safe=(RectTransform)safeObject.transform;Stretch(safe,Vector2.zero,Vector2.one);
        title=Text(safe,"Zona",new Vector2(.06f,.92f),new Vector2(.94f,.98f),32,TextAlignmentOptions.Left);title.fontStyle=FontStyles.Bold;
        var speaker=Text(safe,"Personaje",new Vector2(.08f,.17f),new Vector2(.92f,.205f),17,TextAlignmentOptions.Center);speaker.text="PENSAMIENTO";speaker.color=new Color(.4f,.86f,.9f);
        thought=Text(safe,"Comentario",new Vector2(.1f,.055f),new Vector2(.9f,.16f),29,TextAlignmentOptions.Center);thought.enableAutoSizing=true;thought.fontSizeMin=23;thought.fontSizeMax=29;
        var skip=Text(safe,"Omitir",new Vector2(.74f,.008f),new Vector2(.96f,.045f),16,TextAlignmentOptions.Right);skip.text="[ESPACIO] OMITIR";skip.color=new Color(.8f,.84f,.85f);
        fade=Panel(root.transform,"Fundido",Vector2.zero,Vector2.one,Color.clear);
    }
    static void Stretch(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static Image Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color)
    {var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);Stretch((RectTransform)go.transform,min,max);var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
    static TextMeshProUGUI Text(Transform parent,string name,Vector2 min,Vector2 max,float size,TextAlignmentOptions alignment)
    {var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);Stretch((RectTransform)go.transform,min,max);var text=go.GetComponent<TextMeshProUGUI>();text.font=TMP_Settings.defaultFontAsset;text.fontSize=size;text.color=Color.white;text.alignment=alignment;text.raycastTarget=false;return text;}
}
