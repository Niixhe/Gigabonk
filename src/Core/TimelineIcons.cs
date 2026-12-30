using UnityEngine;

namespace GigaBonk;

// Original 12px sprites. One texture per encounter type, shared by all visible rows.
internal static class TimelineIcons
{
    static readonly string[][] Pixels =
    {
        new[] {
            "...######...", "..#++++++#..", ".#+ooooooo#.", "#+ooooooooo#",
            "#oo##oo##oo#", "#o#######oo#", "#oo##oo##oo#", ".#ooo##ooo#.",
            ".##oooooo##.", "..#o#oo#o#..", "..#x#xx#x#..", "...######..."
        },
        new[] {
            "...##..##...", "...#o##o#...", "#..######..#", "####+oo#####",
            "#o#oooooo#o#", "#+oo#oo#oo+#", ".#xo#oo#ox#.", "..##oooo##..",
            "...#xxxx#...", "..##o##o##..", "..#x#..#x#..", "...#....#..."
        },
        new[] {
            "....####....", "..##++++##..", ".#+ooooooo#.", ".#oooooooo#.",
            ".#o##oo##o#.", ".#o##oo##o#.", ".#oooooooo#.", ".#ooo##ooo#.",
            ".#xoooooox#.", ".#xxo##oxx#.", ".#x##..##x#.", "..#......#.."
        }
    };

    internal static readonly Color[] Tint =
    {
        new(1f,.49f,.31f,1), new(1f,.83f,.16f,1), new(.70f,.84f,1f,1)
    };

    public static Texture2D Make(int index)
    {
        var texture = new Texture2D(12,12);
        texture.filterMode = FilterMode.Point;
        for (int y = 0; y < 12; y++)
        for (int x = 0; x < 12; x++)
        {
            Color color = Pixels[index][y][x] switch
            {
                '#' => new Color(.07f,.045f,.11f,1),
                '+' => new Color(1,1,.88f,1),
                'o' => Tint[index],
                'x' => index == 2 ? new Color(.39f,.50f,.93f,1) : new Color(.92f,.33f,.08f,1),
                _ => new Color(0,0,0,0)
            };
            texture.SetPixel(x,11-y,color);
        }
        texture.Apply(false,true);
        return texture;
    }
}
