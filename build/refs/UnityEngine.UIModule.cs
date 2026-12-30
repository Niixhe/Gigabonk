namespace UnityEngine;
public enum RenderMode { ScreenSpaceOverlay }
public class Canvas : Behaviour
{
    public RenderMode renderMode { get; set; }
    public int sortingOrder { get; set; }
    public float scaleFactor { get; set; }
}
public class CanvasGroup : Behaviour
{
    public float alpha { get; set; }
}
