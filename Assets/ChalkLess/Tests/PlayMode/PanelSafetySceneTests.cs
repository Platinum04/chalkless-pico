using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Opens the real scene and checks that Delete asks before it removes a saved client, and that the assistant's
    /// messages are readable to the last word and its answers keep the keyboard focus on its panel.
    /// </summary>
    public class PanelSafetySceneTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        // UnityEngine.UI and Assembly-CSharp cannot be referenced from this test asmdef.
        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);
        private static readonly Type Profiles = Type.GetType("ChalkLess.ClientProfiles, Assembly-CSharp", true);
        private static readonly Type Assistant = Type.GetType("ChalkLess.UI.AssistantPanel, Assembly-CSharp", true);
        private static readonly Type UiButton = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);
        private static readonly Type Events = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI", true);

        private Component workspace;

        [UnityTest]
        public IEnumerator DeleteAsksFirst()
        {
            // A temporary list, so the clients saved on this computer are never touched.
            string file = Path.Combine(Application.temporaryCachePath, "delete-asks-first.json");
            File.Delete(file);
            try
            {
                yield return OpenScene();
                object clients = Activator.CreateInstance(Profiles, file);
                foreach (string name in new[] { "Test A", "Test B" })
                    Profiles.GetMethod("Save").Invoke(clients, new object[] { name, "Buba", new[] { 40, 46, 100, 70, 25, 36, 104 } });
                Workspace.GetField("clients", Private).SetValue(workspace, clients);
                Workspace.GetMethod("ShowClients").Invoke(workspace, null);
                yield return Frames();
                Assert.That(Count, Is.EqualTo(2));

                Press("Delete");
                yield return Frames();
                Assert.That(Count, Is.EqualTo(2), "the first press only asks");
                Assert.That(Selected().name, Is.EqualTo("Keep"), "a second Enter keeps the client");
                Press("Keep");
                yield return Frames();
                Assert.That(Count, Is.EqualTo(2), "Keep keeps the client");
                Assert.That(Find("Confirm delete"), Is.Null, "the question is gone");

                Press("Delete");
                yield return Frames();
                Workspace.GetMethod("EditMeasurements").Invoke(workspace, null);
                yield return Frames();
                Workspace.GetMethod("ShowClients").Invoke(workspace, null);
                yield return Frames();
                Assert.That(Find("Confirm delete"), Is.Null, "leaving the list cancels the question");

                Press("Delete");
                yield return Frames();
                Press("Confirm delete");
                yield return Frames();
                Assert.That(Count, Is.EqualTo(1));
                Assert.That(Workspace.GetMethod("ClientName").Invoke(workspace, new object[] { 0 }), Is.EqualTo("Test A"),
                    "only the chosen client was removed");
                Assert.That(Find("Confirm delete"), Is.Null, "the next client is not asked about");
            }
            finally
            {
                File.Delete(file);
            }
        }

        [UnityTest]
        public IEnumerator AssistantMessagesAreNotCutOff()
        {
            yield return OpenScene();
            var panel = (Component)UnityEngine.Object.FindAnyObjectByType(Assistant);
            var status = (Component)Assistant.GetField("status", Private).GetValue(panel);
            Workspace.GetMethod("ChooseGarment", new[] { typeof(int) }).Invoke(workspace, new object[] { 0 });
            yield return Frames();
            foreach (string message in new[]
                     {
                         "No connection to the assistant. Try again, or carry on without it.",
                         "The assistant refused this app. Check the assistant setup.",
                         "The assistant's reply was not usable. Try again or enter values by hand.",
                         "Filled. Check each value, then Preview pattern."
                     })
            {
                var type = status.GetType();
                type.GetProperty("text").SetValue(status, message);
                type.GetMethod("ForceMeshUpdate").Invoke(status, new object[] { true, true });
                Assert.That(type.GetProperty("isTextTruncated").GetValue(status), Is.False, message);
            }
        }

        [UnityTest]
        public IEnumerator FocusReturnsWhenTheAssistantAnswers()
        {
            yield return OpenScene();
            var panel = (MonoBehaviour)UnityEngine.Object.FindAnyObjectByType(Assistant);
            // Nothing listens at this address, so the test never uses the real assistant.
            var client = Type.GetType("ChalkLess.AssistantClient, Assembly-CSharp", true);
            Assistant.GetField("client", Private).SetValue(panel, Activator.CreateInstance(client, Private, null,
                new object[] { "https://127.0.0.1:1", "test-token-test-token" }, null));
            Workspace.GetMethod("ChooseGarment", new[] { typeof(int) }).Invoke(workspace, new object[] { 0 });
            yield return Frames();
            var read = Control("sendButton");
            var fill = Control("fillButton");
            string first = (string)Workspace.GetMethod("MeasurementName").Invoke(workspace, new object[] { 0 });
            string heard = "{\"unit\":\"cm\",\"values\":{\"" + first + "\":41}}";
            var keyboardActive = Type.GetType("ChalkLess.UI.FocusRing, Assembly-CSharp", true).GetProperty("KeyboardActive");
            try
            {
                keyboardActive.SetValue(null, true);
                yield return Ask();
                Assert.That(Selected(), Is.Null, "Read is off while the assistant answers");
                Answer(heard);
                yield return Frames();
                Assert.That(Selected(), Is.EqualTo(fill), "the next Enter fills the form");

                yield return Ask();
                Answer("{\"unit\":\"cm\",\"values\":{}}");
                yield return Frames();
                Assert.That(Selected(), Is.EqualTo(read), "nothing to fill");

                yield return Ask();
                Answer(null);
                yield return Frames();
                Assert.That(Selected(), Is.EqualTo(read), "a failed request can be tried again");

                yield return Ask();
                var elsewhere = Find("Preview pattern");
                Assert.That(elsewhere, Is.Not.Null);
                Select(elsewhere);
                Answer(heard);
                yield return Frames();
                Assert.That(Selected(), Is.EqualTo(elsewhere), "the tailor has moved on");

                keyboardActive.SetValue(null, false);
                yield return Ask();
                Answer(heard);
                yield return Frames();
                Assert.That(Selected(), Is.Null, "after a pinch, no button waits for Enter");
            }
            finally
            {
                keyboardActive.SetValue(null, false);
            }

            GameObject Control(string field) => ((Component)Assistant.GetField(field, Private).GetValue(panel)).gameObject;

            // Presses Read and holds the reply back, so the test decides when and what the assistant answers.
            IEnumerator Ask()
            {
                Assistant.GetField("text", Private).SetValue(panel, "test");
                yield return Frames();
                Select(read);
                Assistant.GetMethod("Send", Private).Invoke(panel, null);
                panel.StopAllCoroutines();
                yield return Frames();
            }

            void Answer(string body)
            {
                object fields = Assistant.GetMethod("MeasurementFields", Private).Invoke(panel, null);
                object Item(string name) => fields.GetType().GetField(name).GetValue(fields);
                Assistant.GetMethod("OnMeasurements", Private).Invoke(panel, new[]
                {
                    Assistant.GetField("mode", Private).GetValue(panel), Workspace.GetProperty("Garment").GetValue(workspace),
                    body != null, body ?? "No connection", Item("Item1"), Item("Item2"), Item("Item3")
                });
            }
        }

        private int Count => (int)Workspace.GetProperty("ClientCount").GetValue(workspace);

        /// <summary>The highest button with this name, so a list always gives its first row.</summary>
        private static GameObject Find(string name) => UnityEngine.Object.FindObjectsByType(UiButton)
            .Select(found => ((Component)found).gameObject).Where(found => found.name == name && found.activeInHierarchy)
            .OrderByDescending(found => found.transform.position.y).FirstOrDefault();

        private static void Press(string name)
        {
            var target = Find(name);
            Assert.That(target, Is.Not.Null, $"{name} is on screen");
            object click = UiButton.GetProperty("onClick").GetValue(target.GetComponent(UiButton));
            click.GetType().GetMethod("Invoke", Type.EmptyTypes).Invoke(click, null);
        }

        private static GameObject Selected() => (GameObject)Events.GetProperty("currentSelectedGameObject")
            .GetValue(Events.GetProperty("current").GetValue(null));

        private static void Select(GameObject target) =>
            Events.GetMethod("SetSelectedGameObject", new[] { typeof(GameObject) })
                .Invoke(Events.GetProperty("current").GetValue(null), new object[] { target });

        private IEnumerator OpenScene()
        {
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return Frames();
            workspace = (Component)UnityEngine.Object.FindAnyObjectByType(Workspace);
        }

        private static IEnumerator Frames()
        {
            for (int frame = 0; frame < 8; frame++) yield return null;
        }
    }
}
