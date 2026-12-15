using System.Collections.Generic;
using System.Linq;
using ChalkLess.Core.Assistant;
using NUnit.Framework;

namespace ChalkLess.Core.Tests
{
    public class AssistantMessagesTests
    {
        private static readonly string[] Names = { "Neck", "Chest", "Top length" };
        private static readonly int[] Minimums = { 28, 70, 45 };
        private static readonly int[] Maximums = { 60, 150, 76 };

        private static SuggestedMeasurement[] Parse(string json) =>
            AssistantMessages.ParseMeasurementReply(json, Names, Minimums, Maximums);

        [Test]
        public void MeasurementRequestIsValidJsonWithEveryField()
        {
            string json = AssistantMessages.MeasurementRequest("Buba", Names, Minimums, Maximums, "neck \"forty\"\nchest 100");
            Assert.IsTrue(MiniJson.TryParse(json, out object parsed));
            var request = (Dictionary<string, object>)parsed;
            Assert.AreEqual("Buba", request["garment"]);
            Assert.AreEqual("cm", request["unit"]);
            Assert.AreEqual("neck \"forty\"\nchest 100", request["text"]);
            var fields = (List<object>)request["fields"];
            Assert.AreEqual(3, fields.Count);
            var last = (Dictionary<string, object>)fields[2];
            Assert.AreEqual("Top length", last["name"]);
            Assert.AreEqual(45.0, last["min"]);
            Assert.AreEqual(76.0, last["max"]);
        }

        [Test]
        public void WholeValuesInRangeAreSuggestedWithoutNotes()
        {
            var result = Parse("{\"values\":{\"Neck\":40,\"Chest\":100,\"Top length\":70},\"unsure\":[],\"outOfRange\":[],\"unit\":\"cm\"}");
            CollectionAssert.AreEqual(new int?[] { 40, 100, 70 }, result.Select(s => s.ValueCm).ToArray());
            Assert.IsTrue(result.All(s => s.Note == null));
        }

        [Test]
        public void OutOfRangeValuesAreKeptAndFlagged()
        {
            var result = Parse("{\"values\":{\"Neck\":40,\"Chest\":200,\"Top length\":70},\"unsure\":[]}");
            Assert.AreEqual(200, result[1].ValueCm);
            StringAssert.Contains("70–150", result[1].Note);
        }

        [Test]
        public void DecimalsMissingAndUnsureValuesAreNotFilled()
        {
            var result = Parse("{\"values\":{\"Neck\":40.5,\"Chest\":null,\"Top length\":70},\"unsure\":[\"Top length\"]}");
            Assert.IsNull(result[0].ValueCm);
            StringAssert.Contains("40.5", result[0].Note);
            Assert.IsNull(result[1].ValueCm);
            Assert.AreEqual("Not heard", result[1].Note);
            Assert.IsNull(result[2].ValueCm);
            StringAssert.Contains("not sure", result[2].Note);
        }

        [Test]
        public void UnusableRepliesReturnNull()
        {
            Assert.IsNull(Parse("not json"));
            Assert.IsNull(Parse("{\"unsure\":[]}"));
            Assert.IsNull(Parse("{\"values\":{},\"unit\":\"in\"}"));
            Assert.IsNull(Parse("{\"values\":{\"Neck\":40}"));
        }

        [Test]
        public void StepHelpRoundTrip()
        {
            string request = AssistantMessages.StepHelpRequest("Step 1: Fold", "Which side \\ goes in?");
            Assert.IsTrue(MiniJson.TryParse(request, out object parsed));
            Assert.AreEqual("Which side \\ goes in?", ((Dictionary<string, object>)parsed)["question"]);
            Assert.AreEqual("Right side in.", AssistantMessages.ParseStepHelpReply("{\"answer\":\" Right side in. \"}"));
            Assert.IsNull(AssistantMessages.ParseStepHelpReply("{\"answer\":\"\"}"));
            Assert.AreEqual("unauthorised", AssistantMessages.ParseError("{\"error\":\"unauthorised\"}"));
        }

        [Test]
        public void PlanTextCarriesTheStepPiecesAndLineKey()
        {
            string plan = AssistantMessages.PlanText("Buba", 3, 7, "Neckline", "Cut the neck curve.", "Cut line",
                "Verify the folds.", "Front and back", new[] { "Shoulders", "Sleeves" }, Names, new[] { "40", "100", "70" });
            StringAssert.Contains("Current step: 3 of 7, Neckline", plan);
            StringAssert.Contains("Instruction: Cut the neck curve.", plan);
            StringAssert.Contains("Sewing order: Shoulders; Sleeves", plan);
            StringAssert.Contains("Neck 40, Chest 100, Top length 70", plan);
            StringAssert.Contains(AssistantMessages.LineKey, plan);
        }

        [Test]
        public void MiniJsonHandlesEscapesNumbersAndRejectsTrailingText()
        {
            Assert.IsTrue(MiniJson.TryParse("{\"a\":[1,-2.5e1,true,false,null,\"\\u00e9\"]}", out object parsed));
            var list = (List<object>)((Dictionary<string, object>)parsed)["a"];
            Assert.AreEqual(-25.0, list[1]);
            Assert.AreEqual("é", list[5]);
            Assert.IsFalse(MiniJson.TryParse("{} extra", out _));
            Assert.IsFalse(MiniJson.TryParse("[1,]", out _));
            Assert.AreEqual("\"a\\\"b\\u0001\"", MiniJson.Quote("a\"b\u0001"));
        }
    }
}
