using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace ChalkLess.UI
{
    // Front-view sewing flats. Coordinates use a 100 x 80 drawing area with the neck at the top.
    internal sealed class GarmentFlat : Image
    {
        private static readonly Dictionary<string, Sprite> drawings = new Dictionary<string, Sprite>();

        public void Show(string name)
        {
            raycastTarget = false;
            preserveAspect = true;
            color = new Color32(229, 202, 152, 255);
            if (!drawings.TryGetValue(name, out var drawing) || !drawing)
                drawings[name] = drawing = Draw(name);
            sprite = drawing;
        }

        private static Sprite Draw(string garment)
        {
            const int width = 200, height = 160;
            var pixels = new Color32[width * height];
            Vector2 At(float x, float y) => new Vector2(2 * x, height - 2 * y);
            void Stroke(params float[] points)
            {
                for (int i = 2; i < points.Length; i += 2)
                {
                    var a = At(points[i-2], points[i-1]);
                    var b = At(points[i], points[i+1]);
                    var delta = b - a;
                    if (delta.sqrMagnitude == 0) continue;
                    var low = Vector2Int.Max(Vector2Int.zero, Vector2Int.FloorToInt(Vector2.Min(a,b) - Vector2.one * 3));
                    var high = Vector2Int.Min(new Vector2Int(width-1,height-1), Vector2Int.CeilToInt(Vector2.Max(a,b) + Vector2.one * 3));
                    for (int y = low.y; y <= high.y; y++)
                    for (int x = low.x; x <= high.x; x++)
                    {
                        var point = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(point-a, delta) / delta.sqrMagnitude);
                        float coverage = Mathf.Clamp01(3 - Vector2.Distance(point, a + t * delta));
                        int index = y * width + x;
                        byte alpha = (byte)Mathf.RoundToInt(255 * coverage);
                        if (alpha > pixels[index].a) pixels[index] = new Color32(255,255,255,alpha);
                    }
                }
            }
            void Symmetric(params float[] half)
            {
                Stroke(half);
                var right = (float[])half.Clone();
                for (int i = 0; i < right.Length; i += 2) right[i] = 100-right[i];
                Stroke(right);
            }

            switch (garment)
            {
                case "Palazzo trousers":
                case "Joggers":
                    float hem = garment == "Joggers" ? 32 : 15;
                    Symmetric(50,8,34,8,30,22,hem,71,44,71,50,34);
                    Stroke(33,14,67,14);
                    if (garment == "Joggers") Symmetric(32,66,44,66);
                    break;
                case "Wrap skirt":
                    Symmetric(50,10,35,10,19,68,50,68);
                    Stroke(35,15,65,15,36,68);
                    break;
                case "Ladies' corset":
                    Symmetric(50,22,39,15,26,17,32,42,25,61,50,68);
                    Symmetric(39,19,42,42,37,64);
                    break;
                case "Blazer":
                case "Suit":
                    float jacketHem = garment == "Suit" ? 48 : 68;
                    Symmetric(50,9,41,8,30,12,20,48,27,51,34,27,31,jacketHem,46,jacketHem,50,jacketHem-5);
                    Symmetric(41,9,38,20,44,23,41,26,50,37);
                    if (garment == "Suit") Symmetric(35,49,32,74,45,74,50,53);
                    break;
                default:
                    bool top = garment == "Buba" || garment == "Dashiki";
                    bool wide = garment == "Agbada" || garment == "Bubu gown";
                    bool sleeveless = garment == "A-line dress" || garment == "Sheath dress" || garment == "Maxi gown";
                    float bottom = top ? 53 : 73;
                    float hemX = garment == "Sheath dress" ? 34 : garment == "Maxi gown" ? 12 : wide ? 18 : 28;
                    float wrist = garment == "Long-sleeve kaftan" ? 48 : 25;
                    if (sleeveless) Symmetric(50,14,42,8,36,10,36,18,32,26,36,36,hemX,bottom,50,bottom);
                    else Symmetric(50,14,42,8,34,10,wide ? 5 : 16,wrist,wide ? 9 : 23,wrist+5,
                        wide ? 20 : 33,26,hemX,bottom,50,bottom);
                    if (garment.Contains("kaftan")) Stroke(50,14,50,29);
                    if (garment == "Wrap dress") Stroke(41,9,61,35,34,73);
                    if (garment == "Dashiki" || garment == "Agbada") Symmetric(40,10,39,28,50,34);
                    if (garment == "Maxi gown") Stroke(36,36,64,36);
                    break;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var result = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f,.5f), 100, 0, SpriteMeshType.FullRect);
            result.hideFlags = HideFlags.DontSave;
            return result;
        }
    }
}
