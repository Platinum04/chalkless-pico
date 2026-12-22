using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Checks the Cloud Crystal tokens stay readable. Panels are see-through glass, so text is measured against the
    /// glass laid over a bright room and over a dark room. 4.5:1 is the WCAG AA ratio for body text.
    /// </summary>
    public class ChalkLessThemeTests
    {
        private const float Readable = 4.5f;

        // The theme lives in Assembly-CSharp, which a test asmdef cannot reference.
        private static readonly Type Theme = Type.GetType("ChalkLess.UI.ChalkLessTheme, Assembly-CSharp", true);

        private static Color Token(string name) => (Color)Theme.GetField(name, BindingFlags.Public | BindingFlags.Static).GetValue(null);

        private static float Contrast(Color a, Color b) =>
            (float)Theme.GetMethod("Contrast").Invoke(null, new object[] { a, b });

        private static Color Over(Color top, Color background) =>
            (Color)Theme.GetMethod("Over").Invoke(null, new object[] { top, background });

        private static readonly Color BrightRoom = Color.white;
        private static readonly Color DarkRoom = Color.black;

        [TestCase("MaterialRegular", "TextPrimary")]
        [TestCase("MaterialRegular", "TextSecondary")]
        [TestCase("MaterialThick", "TextPrimary")]
        [TestCase("MaterialThick", "TextSecondary")]
        [TestCase("MaterialThickest", "TextPrimary")]
        [TestCase("Inset", "TextPrimary")]
        [TestCase("Inset", "TextSecondary")]
        [TestCase("WarningSurface", "Warning")]
        public void TextOnGlassIsReadableInBrightAndDarkRooms(string material, string text)
        {
            foreach (var room in new[] { BrightRoom, DarkRoom })
            {
                var seen = Over(Token(material), room);
                Assert.GreaterOrEqual(Contrast(Token(text), seen), Readable, $"{text} on {material} over {room}");
            }
        }

        [TestCase("Accent")]
        [TestCase("AccentHover")]
        [TestCase("AccentPressed")]
        public void LabelOnAccentIsReadable(string fill) =>
            Assert.GreaterOrEqual(Contrast(Token("OnAccent"), Token(fill)), Readable, fill);

        [TestCase("Control")]
        [TestCase("ControlHover")]
        [TestCase("ControlPressed")]
        public void LabelOnControlIsReadable(string fill) =>
            Assert.GreaterOrEqual(Contrast(Token("TextPrimary"), Token(fill)), Readable, fill);

        // 3:1 is the WCAG ratio for a focus indicator against what it sits next to.
        [TestCase("MaterialRegular")]
        [TestCase("Inset")]
        [TestCase("Control")]
        [TestCase("ControlHover")]
        [TestCase("Accent")]
        [TestCase("AccentHover")]
        public void FocusRingStandsOut(string beside)
        {
            foreach (var room in new[] { BrightRoom, DarkRoom })
                Assert.GreaterOrEqual(Contrast(Token("Focus"), Over(Token(beside), room)), 3f, $"{beside} over {room}");
        }

        [Test]
        public void FocusRingsOnNeighboursDoNotTouchTheNextButton() =>
            Assert.Less(Size("FocusRingWidth") + Size("FocusRingGap"), Size("Gap"));

        [Test]
        public void DisabledButtonDoesNotLookLikeTheAccent() =>
            Assert.Less(Contrast(Token("ControlDisabled"), Token("Control")), Contrast(Token("ControlDisabled"), Token("Accent")));

        [Test]
        public void GlassLetsTheRoomShowThroughButOnlyALittle()
        {
            float regular = Token("MaterialRegular").a, thick = Token("MaterialThick").a, thickest = Token("MaterialThickest").a;
            Assert.Less(regular, thick);
            Assert.Less(thick, thickest);
            Assert.Less(thickest, 1f);
            Assert.GreaterOrEqual(regular, 0.8f, "Below this, a patterned fabric behind the panel fights the text.");
        }

        [Test]
        public void ContrastMatchesKnownValues()
        {
            Assert.AreEqual(21f, Contrast(Color.white, Color.black), 0.01f);
            Assert.AreEqual(1f, Contrast(Color.white, Color.white), 0.001f);
        }

        private static float Size(string name) => (float)Theme.GetField(name, BindingFlags.Public | BindingFlags.Static).GetValue(null);

        // PICO's Large/Small scale in sp, which ChalkLess keeps as ratios to its body size.
        [TestCase("Headline", 24)]
        [TestCase("TitleSize", 20)]
        [TestCase("Body", 16)]
        [TestCase("Label", 14)]
        [TestCase("Small", 12)]
        public void TypeFollowsPicoHierarchy(string role, float sp) =>
            Assert.AreEqual(sp * Size("TypeScale"), Size(role), 0.75f, role);

        [Test]
        public void NoTextRoleIsBelowTheMinimum()
        {
            foreach (var role in new[] { "Headline", "TitleSize", "Body", "Label", "Small" })
                Assert.GreaterOrEqual(Size(role), Size("MinText"), role);
        }

        [Test]
        public void SizesStepDownFromHeadlineToSmall()
        {
            Assert.Greater(Size("Headline"), Size("TitleSize"));
            Assert.Greater(Size("TitleSize"), Size("Body"));
            Assert.Greater(Size("Body"), Size("Label"));
            Assert.Greater(Size("Label"), Size("Small"));
        }
        [Test]
        public void PanelCornersMatchPicoWindows() =>
            Assert.AreEqual(32 * Size("TypeScale"), Size("PanelRadius"), 0.01f);

        [Test]
        public void PanelShapeStaysInProportion()
        {
            Assert.Greater(Size("PanelRadius"), Size("CardRadius"), "cards sit inside panels");
            Assert.LessOrEqual(Size("PanelRadius"), Size("ButtonHeight"), "corners stay smaller than a row");
            Assert.Greater(Size("ShadowOffset"), 0f);
            Assert.Less(Size("ShadowOffset"), Size("Gap"), "the shadow is a hint, not a second panel");
        }
    }
}
