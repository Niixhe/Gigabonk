namespace TMPro;
public enum TextOverflowModes { Ellipsis = 1 }
public enum TextAlignmentOptions { Left = 513, Center = 514, Right = 516 }
public class TMP_FontAsset : UnityEngine.Object {}
public class TMP_Text : UnityEngine.UI.Graphic
{
    public bool enableWordWrapping { get; set; }
    public TextOverflowModes overflowMode { get; set; }
    public string text { get; set; }
    public TMP_FontAsset font { get; set; }
    public float fontSize { get; set; }
    public float fontSizeMin { get; set; }
    public float fontSizeMax { get; set; }
    public bool enableAutoSizing { get; set; }
    public TextAlignmentOptions alignment { get; set; }
}
public class TextMeshProUGUI : TMP_Text {}
