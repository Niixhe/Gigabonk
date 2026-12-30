namespace UnityEngine.UI;
public class Graphic : Behaviour
{
    public virtual Color color { get; set; }
    public virtual bool raycastTarget { get; set; }
}
public class Image : Graphic {}
public class GraphicRaycaster : Behaviour {}
public class RawImage : Graphic { public Texture texture { get; set; } }
public class Selectable : Behaviour
{
    public bool interactable { get; set; } = true;
    public bool IsInteractable() => interactable;
}
public class Button : Selectable {}
