#if UNITY_ANDROID
using System.Xml;
using UnityEditor.Android;

namespace ChalkLess.Editor
{
    // PICO's AndroidManifest guide lists pvr.display.orientation=180 as required metadata
    // ("otherwise it will cause display exceptions"); the PICO SDK only writes pvr.app.type.
    // Same post-Gradle hook the SDK uses, so the rest of the manifest stays Unity-generated.
    internal sealed class PicoManifestMetadata : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 100; // after the PICO SDK's own manifest step

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = path + "/src/main/AndroidManifest.xml";
            var doc = new XmlDocument();
            doc.Load(manifestPath);
            var application = doc.SelectSingleNode("/manifest/application");
            if (application == null) return;
            SetMetaData(doc, application, "pvr.display.orientation", "180");
            doc.Save(manifestPath);
        }

        private static void SetMetaData(XmlDocument doc, XmlNode application, string name, string value)
        {
            XmlElement entry = null;
            foreach (XmlNode node in application.ChildNodes)
                if (node is XmlElement element && element.Name == "meta-data"
                    && element.GetAttribute("name", AndroidNs) == name)
                    entry = element;
            if (entry == null)
            {
                entry = doc.CreateElement("meta-data");
                entry.SetAttribute("name", AndroidNs, name);
                application.AppendChild(entry);
            }
            entry.SetAttribute("value", AndroidNs, value);
        }
    }
}
#endif
