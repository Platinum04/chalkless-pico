using System;
using UnityEngine;

namespace ChalkLess
{
    [Serializable]
    internal sealed class ReferenceStylePreview
    {
        public string name;
        public string measurements;
        public PreviewStep[] steps;

        [Serializable]
        internal sealed class PreviewStep
        {
            public string title;
            public string label;
            public int group;
            public PreviewLine[] lines;
        }

        [Serializable]
        internal sealed class PreviewLine
        {
            public Vector2[] points;
        }

        [Serializable]
        private sealed class Catalog
        {
            public ReferenceStylePreview[] styles;
        }

        public static ReferenceStylePreview[] Load()
        {
            var asset = Resources.Load<TextAsset>("StylePreviews");
            return asset ? JsonUtility.FromJson<Catalog>(asset.text).styles : Array.Empty<ReferenceStylePreview>();
        }
    }
}
